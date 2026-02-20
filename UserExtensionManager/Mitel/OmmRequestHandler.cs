using System.Collections.Concurrent;
using System.Xml;
using UserExtensionManager.Core;
using UserExtensionManager.Handlers;
using UserExtensionManager.Mitel.Events;
using UserExtensionManager.Model;
using UserExtensionManager.Model.OmmAxi;
using UserExtensionManager.Model.OmmAxi.Events;
using UserExtensionManager.Utilities;

namespace UserExtensionManager.Mitel;

public class OmmRequestHandler
{
    private ConnectionChannelHandler _ommResponseTcpChannel;
    private Config _globalConfig;
    private Logger _logger;
    private int _currentRequestSeq = 0;
    private CancellationTokenSource _ommResponseListenerCancellationSource;
    private Task _ommResponseListenerTask;
    private readonly ConcurrentDictionary<int, ResponseEntry> _responses = new();
    private readonly ConcurrentDictionary<int, TaskCompletionSource<object>> _responseWaiters = new();
    private readonly ConcurrentDictionary<int, Type> _responseTypes = new();

    public OmmRequestHandler(Config config, Logger logger, ConnectionChannelHandler connectionChannelHandler)
    {
        _globalConfig = config;
        _logger = logger;
        _ommResponseTcpChannel = connectionChannelHandler;
        InitOmmConnection();
        _logger.Log(Logger.LogLevelInfo, "OMM request handler setup completed");
    }

    private async void InitOmmConnection()
    {
        Open openRequestObject = new Open(_globalConfig.OmmUsername, _globalConfig.OmmPassword);
        _currentRequestSeq++;
        openRequestObject.Seq = _currentRequestSeq;
        string requestXml;

        //_ommEventTcpChannel = new ConnectionChannelHandler();
        _logger.Log(Logger.LogLevelInfo, "Connecting to OMM");
        await _ommResponseTcpChannel.ConnectAsync(_globalConfig.OmmIp, _globalConfig.OmmPort, _globalConfig.OmmUseSsl);

        requestXml = XmlHelper.SerializeToXml(openRequestObject);
        _logger.Log(Logger.LogLevelDebug, "Sending OPEN request to OMM");
        _ommResponseTcpChannel.EnqueueOutgoing(requestXml);

        AwaitOpenResponse();
    }

    private void AwaitOpenResponse()
    {
        bool responseReceived = false;
        string xml;
        OpenResponse? openResponse;

        while (!responseReceived)
        {
            // TODO: add failsafe, timeout waiting for response and exit with failure (exception?) when timeout occurred

            if (_ommResponseTcpChannel.TryDequeueIncoming(out xml))
            {
                openResponse = XmlHelper.DeserializeFromXml<OpenResponse>(xml);
                if (openResponse != null)
                {
                    if ((openResponse.Seq > 0) && (openResponse.ProtocolVersion > 1))
                    {
                        _logger.Log(Logger.LogLevelInfo, "Connected to OMM: " + openResponse.OmmVersion + ", protocol v" + openResponse.ProtocolVersion + ", OMM uptime " + openResponse.Uptime);
                        responseReceived = true;

                        _ommResponseListenerCancellationSource = new CancellationTokenSource();
                        _ommResponseListenerTask = Task.Run(() => OmmResponseListener(_ommResponseListenerCancellationSource.Token));
                    }
                }
            }
        }
    }

    private async Task OmmResponseListener(CancellationToken token)
    {
        string xml;
        int? seq;

        _logger.Log(Logger.LogLevelInfo, "Now listening to OMM responses");
        while (!token.IsCancellationRequested)
        {
            await Task.Delay(250, token);
            if (_ommResponseTcpChannel.TryDequeueIncoming(out xml))
            {
//Console.WriteLine(xml);
                seq = GetSeqFromXml(xml);

                if (seq != null)
                {
                    _logger.Log(Logger.LogLevelDebug, "Got OMM response for SEQ #" + seq);
                    ResponseEntry responseEntry = new ResponseEntry()
                    {
                        Seq = (int)seq,
                        Timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                        Data = xml
                    };
                    AddResponse((int)seq, responseEntry);
                }
            }
        }

        _logger.Log(Logger.LogLevelInfo, "OMM response listener ENDED");
    }

    private int? GetSeqFromXml(string xmlString)
    {
        using (var stringReader = new StringReader(xmlString))
        {
            using (var xmlReader = XmlReader.Create(stringReader))
            {
                while (xmlReader.Read())
                {
                    if (xmlReader.NodeType == XmlNodeType.Element)
                    {
                        string? seqValue = xmlReader.GetAttribute("seq");

                        if (!string.IsNullOrEmpty(seqValue) && int.TryParse(seqValue, out int seq))
                        {
                            return seq;
                        }

                        return null;
                    }
                }

                return null;
            }
        }
    }

    public int SendRequest(RequestBase request)
    {
        int seq = Interlocked.Increment(ref _currentRequestSeq);
        string requestXml;

        request.Seq = seq;
        requestXml = XmlHelper.SerializeToXml(request);
        _ommResponseTcpChannel.EnqueueOutgoing(requestXml);

        return seq;
    }

    // TODO: vvv-- null handling and error logging if s/t didn't work (like result is null, etc.) --vvv

    private void AddResponse(int seq, ResponseEntry response)
    {
        // This is the bit that actually does the magic for this,
        // if anyone is waiting for this key, complete their task by setting (and hence returning it to the (a)waiting call) the awaited result data
        if (_responseWaiters.TryRemove(seq, out TaskCompletionSource<object>? tcs))
        {
            object responseData = null;

            Type? responseType;
            if (_responseTypes.TryGetValue(seq, out responseType))
            {
                responseData = XmlHelper.DeserializeFromXml(response.Data, responseType);
            }

            tcs.SetResult(responseData);
        }
        else
        {
            _responses[seq] = response;
        }
    }

    public async Task<T> WaitForResponseAsync<T>(int seq, CancellationToken cancellationToken = default)
    {
        ResponseEntry response;

        TaskCompletionSource<object> tcs = new TaskCompletionSource<object>(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource<object> addedTcs = _responseWaiters.GetOrAdd(seq, tcs);
        _responseTypes.GetOrAdd(seq, typeof(T));

        // if the response already exists, when this wait call is called, just return it
        if (_responses.TryGetValue(seq, out response))
        {
            _responseWaiters.TryRemove(seq, out _);
            _responseTypes.TryRemove(seq, out _);

            // the question: why remove it, directly after adding it, here, why not just add the things after this IF block.
            // the answer: timing. this runns in a multithread/concurrency situation, it's done like this for when things happen too simultaniously.

            return XmlHelper.DeserializeFromXml<T>(response.Data);
        }

        using (cancellationToken.Register(() =>
               {
                   _responseWaiters.TryRemove(seq, out _);
                   tcs.TrySetCanceled(cancellationToken);
               }))
        {
            return (T)await addedTcs.Task;
        }
    }

    // TODO: cleanup task, that periodically removes old responses from the dictionary
}

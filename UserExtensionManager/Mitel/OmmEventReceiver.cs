using UserExtensionManager.Core;
using UserExtensionManager.Handlers;
using UserExtensionManager.Mitel.Events;
using UserExtensionManager.Model.OmmAxi;
using UserExtensionManager.Model.OmmAxi.Events;
using UserExtensionManager.Utilities;

namespace UserExtensionManager.Mitel;

public class OmmEventReceiver
{
    private ConnectionChannelHandler _ommEventTcpChannel;
    private Config _globalConfig;
    private Logger _logger;
    private int _currentRequestSeq = 0;
    private CancellationTokenSource _ommEventListenerCancellationSource;
    private Task _ommEventListenerTask;

    public event EventHandler<EventPpStateArgs> EventPpState;
    public event EventHandler<EventDectSubscriptionModeArgs> EventDectSubscriptionMode;

    public OmmEventReceiver(Config config, Logger logger, ConnectionChannelHandler connectionChannelHandler)
    {
        _globalConfig = config;
        _logger = logger;
        _ommEventTcpChannel = connectionChannelHandler;
        InitOmmConnection();
        _logger.Log(Logger.LogLevelInfo, "OMM event listener setup completed");
    }

    private async void InitOmmConnection()
    {
        Open openRequestObject = new Open(_globalConfig.OmmUsername, _globalConfig.OmmPassword);
        _currentRequestSeq++;
        openRequestObject.Seq = _currentRequestSeq;
        string requestXml;

        //_ommEventTcpChannel = new ConnectionChannelHandler();
        _logger.Log(Logger.LogLevelInfo, "Connecting to OMM");
        await _ommEventTcpChannel.ConnectAsync(_globalConfig.OmmIp, _globalConfig.OmmPort, _globalConfig.OmmUseSsl);

        requestXml = XmlHelper.SerializeToXml(openRequestObject);
        _logger.Log(Logger.LogLevelDebug, "Sending OPEN request to OMM");
        _ommEventTcpChannel.EnqueueOutgoing( requestXml );

        AwaitOpenResponse();
    }

    private void AwaitOpenResponse()
    {
        bool responseReceived = false;
        string xml;
        OpenResponse? openResponse;
        SubscribeRequest subscribeRequest;

        while(!responseReceived)
        {
            // TODO: add failsafe, timeout waiting for response and exit with failure (exception?) when timeout occurred

            if (_ommEventTcpChannel.TryDequeueIncoming(out xml))
            {
                openResponse = XmlHelper.DeserializeFromXml<OpenResponse>(xml);
                if( openResponse != null )
                {
                    if((openResponse.Seq > 0) && (openResponse.ProtocolVersion > 1) )
                    {
                        _logger.Log(Logger.LogLevelInfo, "Connected to OMM: " + openResponse.OmmVersion + ", protocol v" + openResponse.ProtocolVersion + ", OMM uptime " + openResponse.Uptime);
                        responseReceived = true;

                        _currentRequestSeq++;
                        subscribeRequest = new SubscribeRequest();
                        subscribeRequest.Seq = _currentRequestSeq;
                        subscribeRequest.Events = new[]
                        {
                            new SubscribeRequestEvent()
                            {
                                EventType = "PPState"
                            },
                            new SubscribeRequestEvent()
                            {
                                EventType = "DECTSubscriptionMode"
                            },
                            new SubscribeRequestEvent()
                            {
                                EventType = "PPDevCnf"
                            },
                            new SubscribeRequestEvent()
                            {
                                EventType = "SystemState"
                            }
                        };
                        xml = XmlHelper.SerializeToXml(subscribeRequest);
                        _logger.Log(Logger.LogLevelDebug, "Sending events subscription request");
                        _ommEventTcpChannel.EnqueueOutgoing( xml );
                        AwaitSubscribeResponse();
                    }
                }
            }
        }
    }

    private void AwaitSubscribeResponse()
    {
        bool responseReceived = false;
        string xml;
        SubscribeResponse? subscribeResponse;

        while(!responseReceived)
        {
            // TODO: add failsafe, timeout waiting for response and exit with failure (exception?) when timeout accoured

            if (_ommEventTcpChannel.TryDequeueIncoming(out xml))
            {
                subscribeResponse = XmlHelper.DeserializeFromXml<SubscribeResponse>(xml);
                if( subscribeResponse != null )
                {
                    if((subscribeResponse.Seq > 1) )
                    {
                        responseReceived = true;

                        _ommEventListenerCancellationSource = new CancellationTokenSource();
                        _ommEventListenerTask = Task.Run(() => OmmEventListener(_ommEventListenerCancellationSource.Token));
                    }
                }
            }
        }
    }

    private async Task OmmEventListener(CancellationToken token)
    {
        string xml;
        string eventName;
        Type? eventType;
        object? eventData;

        xml = "<SetUserMonitoring monitoring=\"true\" />";
        //_ommEventTcpChannel.EnqueueOutgoing( xml );
        xml = "<SetUserMonitoring monitoring=\"1\" />";
        //_ommEventTcpChannel.EnqueueOutgoing( xml );
        xml = "<GetPPState ppn=\"16\" />";
        //_ommEventTcpChannel.EnqueueOutgoing( xml );

        _logger.Log(Logger.LogLevelInfo, "Now listening to OMM events");
        while (!token.IsCancellationRequested)
        {
            await Task.Delay(250, token);
            if (_ommEventTcpChannel.TryDequeueIncoming(out xml))
            {
                eventName = XmlHelper.GetRootElementName(xml);
                if (XmlHelper.IsEvent(eventName))
                {
                    _logger.Log(Logger.LogLevelInfo, "OMM event received, event name = " + eventName);

                    eventType = EventTypeFactory.GetEventType(eventName);
                    _logger.Log(Logger.LogLevelDebug, "OMM event class = " + eventType);
                    //_logger.Log(Logger.LogLevelDebug, "OMM event xml = " + xml);
                    if( eventType != null )
                    {
                        eventData = XmlHelper.DeserializeFromXml(xml, eventType);

                        if (eventData != null)
                        {
                            switch (eventData)
                            {
                                case EventPpState evt:
                                {
                                    _logger.Log(Logger.LogLevelDebug, "Invoking event: PPState");
                                    EventPpStateArgs eventArgs = new EventPpStateArgs
                                    {
                                        Ppn = evt.Ppn
                                    };
                                    EventPpState?.Invoke(this, eventArgs);
                                    break;
                                }
                                case EventDectSubscriptionMode evt:
                                {
                                    _logger.Log(Logger.LogLevelDebug, "Invoking event: EventDECTSubscriptionMode");
                                    EventDectSubscriptionModeArgs eventArgs = new EventDectSubscriptionModeArgs
                                    {
                                        Mode = evt.Mode
                                    };
                                    EventDectSubscriptionMode?.Invoke(this, eventArgs);
                                    break;
                                }
                                default:
                                {
                                    //Console.WriteLine($"Unhandled type: {obj.GetType().Name}");
                                    break;
                                }
                            }
                        }
                    }
                }
            }
        }

        _logger.Log(Logger.LogLevelInfo, "OMM event listener ENDED");
    }
}

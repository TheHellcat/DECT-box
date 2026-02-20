using System.Collections.Concurrent;
using System.Net.Security;
using System.Net.Sockets;
using System.Text;

namespace UserExtensionManager.Handlers
{
    public class ConnectionChannelHandler : IDisposable
    {
        private readonly TcpClient _client;
        private Stream _stream;
        private readonly ConcurrentQueue<byte[]> _incomingQueue;
        private readonly ConcurrentQueue<byte[]> _outgoingQueue;
        private CancellationTokenSource _cts;
        private Task _receiveTask;
        private Task _sendTask;
        private bool _isConnected;

        public bool IsConnected => _isConnected && _client?.Connected == true;

        public ConnectionChannelHandler()
        {
            _client = new TcpClient();
            _incomingQueue = new ConcurrentQueue<byte[]>();
            _outgoingQueue = new ConcurrentQueue<byte[]>();
        }

        /// <summary>
        /// Connects to the specified host and port without SSL/TLS.
        /// </summary>
        public async Task ConnectAsync(string host, int port)
        {
            await ConnectAsync(host, port, false, null);
        }

        /// <summary>
        /// Connects to the specified host and port, then starts listening for incoming data.
        /// </summary>
        /// <param name="host">The host to connect to</param>
        /// <param name="port">The port to connect to</param>
        /// <param name="useSsl">Whether to use SSL/TLS encryption</param>
        /// <param name="certificateValidationCallback">Optional callback for custom certificate validation</param>
        public async Task ConnectAsync(string host, int port, bool useSsl, RemoteCertificateValidationCallback certificateValidationCallback = null)
        {
            if (_isConnected)
            {
                throw new InvalidOperationException("Already connected");
            }

            await _client.ConnectAsync(host, port);

            if (useSsl)
            {
                var sslStream = new SslStream(
                    _client.GetStream(),
                    false,
                    certificateValidationCallback ?? ((sender, certificate, chain, errors) => true));

                await sslStream.AuthenticateAsClientAsync(host);
                _stream = sslStream;
            }
            else
            {
                _stream = _client.GetStream();
            }

            _isConnected = true;
            _cts = new CancellationTokenSource();

            // Start background tasks for receiving and sending
            _receiveTask = Task.Run(() => ReceiveLoop(_cts.Token));
            _sendTask = Task.Run(() => SendLoop(_cts.Token));
        }

        public void EnqueueOutgoing(string data)
        {
            EnqueueOutgoing(Encoding.UTF8.GetBytes(data));
        }

        /// <summary>
        /// Enqueues data to be sent over the TCP connection.
        /// </summary>
        public void EnqueueOutgoing(byte[] data)
        {
            if (!_isConnected)
            {
                throw new InvalidOperationException("Not connected");
            }

            if (data == null || data.Length == 0)
            {
                throw new ArgumentException("Data cannot be null or empty");
            }

            _outgoingQueue.Enqueue(data);
        }

        public bool TryDequeueIncoming(out string message)
        {
            message = "";

            bool success = TryDequeueIncoming(out byte[] outMessage);
            if(success)
            {
                message = Encoding.UTF8.GetString(outMessage);
            }
            return success;
        }

        /// <summary>
        /// Attempts to dequeue a complete message from the incoming queue.
        /// Returns true if a message was available, false otherwise.
        /// </summary>
        public bool TryDequeueIncoming(out byte[] message)
        {
            return _incomingQueue.TryDequeue(out message);
        }

        /// <summary>
        /// Gets the count of messages waiting in the incoming queue.
        /// </summary>
        public int IncomingMessageCount => _incomingQueue.Count;

        /// <summary>
        /// Gets the count of messages waiting to be sent.
        /// </summary>
        public int OutgoingMessageCount => _outgoingQueue.Count;

        private async Task ReceiveLoop(CancellationToken token)
        {
            var buffer = new byte[8192];
            var messageBuffer = new System.Collections.Generic.List<byte>();

            try
            {
                while (!token.IsCancellationRequested && _isConnected)
                {
                    int bytesRead = await _stream.ReadAsync(buffer, 0, buffer.Length, token);

                    if (bytesRead == 0)
                    {
                        // Connection closed
                        _isConnected = false;
                        break;
                    }

                    // Process received bytes
                    for (int i = 0; i < bytesRead; i++)
                    {
                        if (buffer[i] == 0) // Zero-byte delimiter found
                        {
                            if (messageBuffer.Count > 0)
                            {
                                // Enqueue the complete message
                                _incomingQueue.Enqueue(messageBuffer.ToArray());
                                messageBuffer.Clear();
                            }
                        }
                        else
                        {
                            messageBuffer.Add(buffer[i]);
                        }
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // Normal cancellation
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Receive error: {ex.Message}");
                _isConnected = false;
            }
        }

        private async Task SendLoop(CancellationToken token)
        {
            try
            {
                while (!token.IsCancellationRequested && _isConnected)
                {
                    if (_outgoingQueue.TryDequeue(out byte[] data))
                    {
                        // Send data followed by zero-byte delimiter
                        await _stream.WriteAsync(data, 0, data.Length, token);
                        await _stream.WriteAsync(new byte[] { 0 }, 0, 1, token);
                        await _stream.FlushAsync(token);
                    }
                    else
                    {
                        // No data to send, wait a bit
                        await Task.Delay(10, token);
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // Normal cancellation
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Send error: {ex.Message}");
                _isConnected = false;
            }
        }

        public void Dispose()
        {
            _cts?.Cancel();

            try
            {
                Task.WaitAll(new[] { _receiveTask, _sendTask }, TimeSpan.FromSeconds(5));
            }
            catch { }

            _stream?.Dispose();
            _client?.Dispose();
            _cts?.Dispose();
            _isConnected = false;
        }
    }
}

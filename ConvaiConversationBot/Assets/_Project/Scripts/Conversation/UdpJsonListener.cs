using System;
using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace EmotionAI.Conversation
{
    /// <summary>
    /// Receives UDP packets on a background thread and queues them as strings.
    /// Read the queue from Update() (main thread) — never touch Unity APIs from the listener thread.
    /// </summary>
    public sealed class UdpJsonListener : IDisposable
    {
        public ConcurrentQueue<string> Messages { get; } = new ConcurrentQueue<string>();
        public int Port { get; }

        private readonly UdpClient _client;
        private readonly Thread _thread;
        private volatile bool _running = true;

        /// <exception cref="SocketException">If the port is already in use (e.g. udp_monitor.py is running).</exception>
        public UdpJsonListener(int port)
        {
            Port = port;
            _client = new UdpClient(new IPEndPoint(IPAddress.Loopback, port));
            _thread = new Thread(Run) { IsBackground = true, Name = $"UDP listener {port}" };
            _thread.Start();
        }

        private void Run()
        {
            var remote = new IPEndPoint(IPAddress.Any, 0);
            while (_running)
            {
                try
                {
                    byte[] bytes = _client.Receive(ref remote);
                    Messages.Enqueue(Encoding.UTF8.GetString(bytes));
                }
                catch (SocketException)
                {
                    if (!_running) break;
                }
                catch (ObjectDisposedException)
                {
                    break;
                }
            }
        }

        public void Dispose()
        {
            _running = false;
            _client.Close();   // unblocks Receive(); the thread then exits
        }
    }
}

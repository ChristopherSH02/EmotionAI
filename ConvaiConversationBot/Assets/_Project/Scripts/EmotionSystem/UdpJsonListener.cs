using System;
using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

/// <summary>
/// Receives UDP packets on a background thread and queues them as strings.
/// Read the queue from Update() (main thread) — never touch Unity APIs from the listener thread.
/// </summary>
public sealed class UdpJsonListener : IDisposable
{
    public readonly ConcurrentQueue<string> Messages = new ConcurrentQueue<string>();
    public int Port { get; }

    readonly UdpClient client;
    readonly Thread thread;
    volatile bool running = true;

    /// <exception cref="SocketException">If the port is already in use (e.g. udp_monitor.py is running).</exception>
    public UdpJsonListener(int port)
    {
        Port = port;
        client = new UdpClient(new IPEndPoint(IPAddress.Loopback, port));
        thread = new Thread(Run) { IsBackground = true, Name = $"UDP listener {port}" };
        thread.Start();
    }

    void Run()
    {
        var remote = new IPEndPoint(IPAddress.Any, 0);
        while (running)
        {
            try
            {
                byte[] bytes = client.Receive(ref remote);
                Messages.Enqueue(Encoding.UTF8.GetString(bytes));
            }
            catch (SocketException)
            {
                if (!running) break;
            }
            catch (ObjectDisposedException)
            {
                break;
            }
        }
    }

    public void Dispose()
    {
        running = false;
        client.Close();
    }
}

using System;
using System.Net.Sockets;
using UnityEngine;

[Serializable]
public class SpeechPacket
{
    public string type;          // speech_start | speech_end | speech_emotion | keepalive
    public bool speaking;        // keepalive only
    public float arousal, valence, dominance;   // speech_emotion only, roughly 0..1
    public float duration, latency_ms;          // speech_emotion only
    public double t;
}

/// <summary>Receives speech-emotion packets from SpeechEmotionServer.py (default port 5556).</summary>
public class SERReceiver : MonoBehaviour
{
    public int port = 5556;
    public float timeoutSeconds = 2.5f;

    /// <summary>Raised on the main thread for every packet, in arrival order.</summary>
    public event Action<SpeechPacket> PacketReceived;

    public SpeechPacket LastEmotion { get; private set; }
    public float LastPacketTime { get; private set; } = -999f;
    public bool Connected => Time.time - LastPacketTime < timeoutSeconds;

    UdpJsonListener listener;

    void OnEnable()
    {
        try
        {
            listener = new UdpJsonListener(port);
        }
        catch (SocketException e)
        {
            Debug.LogError($"[SER] Cannot listen on port {port} ({e.Message}). " +
                           "Is udp_monitor.py or another Unity instance running?");
        }
    }

    void Update()
    {
        if (listener == null) return;
        // Process every packet — start/end/result can arrive in the same frame.
        while (listener.Messages.TryDequeue(out string json))
        {
            SpeechPacket p;
            try
            {
                p = JsonUtility.FromJson<SpeechPacket>(json);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SER] Bad packet: {e.Message}\n{json}");
                continue;
            }

            LastPacketTime = Time.time;
            if (p.type == "speech_emotion") LastEmotion = p;
            PacketReceived?.Invoke(p);
        }
    }

    void OnDisable()
    {
        listener?.Dispose();
        listener = null;
    }
}

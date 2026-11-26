using System;
using System.Net.Sockets;
using UnityEngine;

[Serializable]
public class FerEmotions
{
    public float angry, disgust, fear, happy, sad, surprise, neutral;

    public float Get(string name) => name switch
    {
        "angry" => angry, "disgust" => disgust, "fear" => fear, "happy" => happy,
        "sad" => sad, "surprise" => surprise, "neutral" => neutral, _ => 0f
    };

    public float Total => angry + disgust + fear + happy + sad + surprise + neutral;
}

[Serializable]
public class FerPacket
{
    public bool face;
    public string dominant_emotion;
    public FerEmotions emotions;
    public double timestamp;
}

/// <summary>Receives facial-emotion packets from EmotionServer.py (default port 5555).</summary>
public class FERReceiver : MonoBehaviour
{
    public int port = 5555;
    [Tooltip("No packet for this long = server considered disconnected. Server keep-alive is 1 s.")]
    public float timeoutSeconds = 2.5f;

    public FerPacket Latest { get; private set; }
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
            Debug.LogError($"[FER] Cannot listen on port {port} ({e.Message}). " +
                           "Is udp_monitor.py or another Unity instance running?");
        }
    }

    void Update()
    {
        if (listener == null) return;
        while (listener.Messages.TryDequeue(out string json))
        {
            try
            {
                Latest = JsonUtility.FromJson<FerPacket>(json);
                LastPacketTime = Time.time;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[FER] Bad packet: {e.Message}\n{json}");
            }
        }
    }

    void OnDisable()
    {
        listener?.Dispose();
        listener = null;
    }
}

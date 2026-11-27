using System;
using System.Net.Sockets;
using System.Text;
using EmotionAI.Core;
using UnityEngine;

namespace EmotionAI.Conversation
{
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
    public class FERReceiver : MonoBehaviour, IStatusSource, IDebugTextSource
    {
        private const string DetailOk = "Receiving face data from the webcam.";
        private const string DetailNoFace = "Server running, but no face visible. Look at the camera.";
        private const string DetailMissing =
            "Not running. Start: python\\fer\\.venv\\Scripts\\python.exe python\\fer\\EmotionServer.py";
        private const string DetailPortBusy = "Cannot listen on port 5555. Close udp_monitor.py or another Unity instance.";

        [SerializeField] private int _port = 5555;
        [Tooltip("No packet for this long = server considered disconnected. Server keep-alive is 1 s.")]
        [SerializeField] private float _timeoutSeconds = 2.5f;

        public FerPacket Latest { get; private set; }
        public float LastPacketTime { get; private set; } = -999f;
        public bool Connected => Time.time - LastPacketTime < _timeoutSeconds;

        public string StatusLabel => "FER server (face)";

        public void AppendDebugText(StringBuilder sb)
        {
            sb.AppendLine($"FER server:   {(Connected ? "CONNECTED" : "NO DATA")}");
            FerPacket p = Latest;
            if (p != null && p.face && p.emotions != null)
                sb.AppendLine($"  raw dominant: {p.dominant_emotion} ({p.emotions.Get(p.dominant_emotion):F0})");
        }
        public StatusLevel Level => _listener == null ? StatusLevel.Error
            : !Connected ? StatusLevel.Error
            : Latest != null && Latest.face ? StatusLevel.Ok : StatusLevel.Warning;
        public string Detail => _listener == null ? DetailPortBusy
            : !Connected ? DetailMissing
            : Latest != null && Latest.face ? DetailOk : DetailNoFace;

        private UdpJsonListener _listener;

        private void OnEnable()
        {
            try
            {
                _listener = new UdpJsonListener(_port);
            }
            catch (SocketException e)
            {
                Debug.LogError($"[FER] Cannot listen on port {_port} ({e.Message}). " +
                               "Is udp_monitor.py or another Unity instance running?");
            }
        }

        private void Update()
        {
            if (_listener == null) return;
            while (_listener.Messages.TryDequeue(out string json))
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

        private void OnDisable()
        {
            _listener?.Dispose();
            _listener = null;
        }
    }
}

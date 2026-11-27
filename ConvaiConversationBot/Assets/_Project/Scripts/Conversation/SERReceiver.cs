using System;
using System.Net.Sockets;
using System.Text;
using EmotionAI.Core;
using UnityEngine;

namespace EmotionAI.Conversation
{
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
    public class SERReceiver : MonoBehaviour, IStatusSource, IDebugTextSource
    {
        private const string DetailOk = "Receiving voice data. Microphone is chosen in the SER picker window.";
        private const string DetailMissing =
            "Not running. Start: python\\ser\\.venv\\Scripts\\python.exe python\\ser\\SpeechEmotionServer.py";
        private const string DetailPortBusy = "Cannot listen on port 5556. Close udp_monitor.py or another Unity instance.";

        [SerializeField] private int _port = 5556;
        [Tooltip("No packet for this long = server considered disconnected. Server keep-alive is 1 s.")]
        [SerializeField] private float _timeoutSeconds = 2.5f;

        /// <summary>Raised on the main thread for every packet, in arrival order.</summary>
        public event Action<SpeechPacket> PacketReceived;

        public SpeechPacket LastEmotion { get; private set; }
        public float LastPacketTime { get; private set; } = -999f;
        public bool Connected => Time.time - LastPacketTime < _timeoutSeconds;

        public string StatusLabel => "SER server (voice)";

        public void AppendDebugText(StringBuilder sb)
        {
            sb.AppendLine($"SER server:   {(Connected ? "CONNECTED" : "NO DATA")}");
            SpeechPacket e = LastEmotion;
            if (e != null)
                sb.AppendLine($"  raw:          arousal {e.arousal:F2}  valence {e.valence:F2}  " +
                              $"({e.duration:F1}s, {e.latency_ms:F0} ms)");
        }
        public StatusLevel Level => _listener != null && Connected ? StatusLevel.Ok : StatusLevel.Error;
        public string Detail => _listener == null ? DetailPortBusy : Connected ? DetailOk : DetailMissing;

        private UdpJsonListener _listener;

        private void OnEnable()
        {
            try
            {
                _listener = new UdpJsonListener(_port);
            }
            catch (SocketException e)
            {
                Debug.LogError($"[SER] Cannot listen on port {_port} ({e.Message}). " +
                               "Is udp_monitor.py or another Unity instance running?");
            }
        }

        private void Update()
        {
            if (_listener == null) return;
            // Process every packet — start/end/result can arrive in the same frame.
            while (_listener.Messages.TryDequeue(out string json))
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

        private void OnDisable()
        {
            _listener?.Dispose();
            _listener = null;
        }
    }
}

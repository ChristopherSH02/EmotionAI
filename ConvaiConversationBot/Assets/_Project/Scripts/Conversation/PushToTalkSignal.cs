using System.Net;
using System.Net.Sockets;
using System.Text;
using Convai.Runtime.Components;
using Convai.Runtime.Room;
using UnityEngine;

namespace EmotionAI.Conversation
{
    /// <summary>
    /// Tells SpeechEmotionServer.py when push-to-talk is held, so SER analyses only the player's own
    /// push-to-talk speech (not the character's voice or room noise) and sends its result the moment
    /// the key is released instead of waiting for silence.
    /// Sends {"type":"ptt","down":true|false} over UDP on every change and as a heartbeat.
    /// In hands-free mode it sends nothing, and SER falls back to its own voice detection.
    /// </summary>
    public class PushToTalkSignal : MonoBehaviour
    {
        private static readonly byte[] DownPacket = Encoding.UTF8.GetBytes("{\"type\":\"ptt\",\"down\":true}");
        private static readonly byte[] UpPacket = Encoding.UTF8.GetBytes("{\"type\":\"ptt\",\"down\":false}");

        [SerializeField] private ConvaiRoomManager _roomManager;
        [Tooltip("Source of the microphone mute events (ConvaiManager.Audio, public since SDK 5.0.0).")]
        [SerializeField] private ConvaiManager _convaiManager;
        [Tooltip("SER control port (CONTROL_PORT in SpeechEmotionServer.py).")]
        [SerializeField] private int _port = 5557;
        [Tooltip("Resend the current state this often, so SER knows Unity is still driving push-to-talk.")]
        [SerializeField] private float _heartbeatSeconds = 1f;

        private Socket _socket;
        private IPEndPoint _target;
        private volatile bool _down;   // MicMuteChanged may arrive off the main thread
        private float _nextHeartbeat;
        private bool _warned;
        private bool _subscribed;

        private bool IsPushToTalk =>
            _roomManager != null && _roomManager.ActiveConversationInputMode == ConversationInputMode.PushToTalk;

        private void OnEnable()
        {
            if (_roomManager == null || _convaiManager == null)
            {
                Debug.LogWarning("[PushToTalkSignal] ConvaiRoomManager or ConvaiManager not assigned; SER will use its own voice detection.");
                return;
            }
            _socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
            _target = new IPEndPoint(IPAddress.Loopback, _port);
            _down = false;
            TrySubscribe();
        }

        // ConvaiManager.Audio throws until the SDK has started, so subscribe on the first frame it is ready.
        private void TrySubscribe()
        {
            if (_subscribed || _convaiManager == null || !_convaiManager.IsInitialized) return;
            _convaiManager.Audio.OnMicMuteChanged += OnMicMuteChanged;
            _subscribed = true;
        }

        private void OnDisable()
        {
            if (_subscribed && _convaiManager != null && _convaiManager.IsInitialized)
                _convaiManager.Audio.OnMicMuteChanged -= OnMicMuteChanged;
            _subscribed = false;
            if (_socket == null) return;
            if (_down)
            {
                _down = false;
                Send();   // never leave SER recording
            }
            _socket.Close();
            _socket = null;
        }

        private void OnMicMuteChanged(bool muted)
        {
            if (!IsPushToTalk) return;
            _down = !muted;   // in push-to-talk mode the mic is unmuted exactly while the key is held
            Send();
        }

        private void Update()
        {
            if (_socket == null) return;
            TrySubscribe();
            if (Time.unscaledTime < _nextHeartbeat || !IsPushToTalk) return;
            _nextHeartbeat = Time.unscaledTime + _heartbeatSeconds;
            Send();
        }

        private void Send()
        {
            byte[] packet = _down ? DownPacket : UpPacket;
            try
            {
                _socket?.SendTo(packet, _target);
            }
            catch (SocketException e)
            {
                if (_warned) return;
                _warned = true;
                Debug.LogWarning($"[PushToTalkSignal] Cannot send to SER on port {_port}: {e.Message}");
            }
        }
    }
}

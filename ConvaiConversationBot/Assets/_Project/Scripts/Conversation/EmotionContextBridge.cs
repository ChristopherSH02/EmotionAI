using System.Text;
using UnityEngine;
using Convai.Runtime;
using Convai.Runtime.Components;
using EmotionAI.Core;

namespace EmotionAI.Conversation
{
    /// <summary>
    /// Combines face (FER) and voice (SER) and pushes them into the ConvAI character's Dynamic Context.
    ///  - While the player listens: face label -> state "PlayerFacialExpression" (silent).
    ///  - While the player speaks: face is frozen (talking corrupts FER).
    ///  - After each utterance: voice tone -> state "PlayerVoiceTone" (silent), flushed immediately.
    ///    It usually arrives after ConvAI has started the current reply, so it shapes the next one (option A).
    /// Leave "Character" empty to test everything without ConvAI (watch the debug panel).
    /// </summary>
    public class EmotionContextBridge : MonoBehaviour, IDebugTextSource
    {
        [Header("Inputs")]
        [SerializeField] private FERReceiver _fer;
        [SerializeField] private SERReceiver _ser;

        [Header("ConvAI (leave empty to test without ConvAI)")]
        [SerializeField] private ConvaiCharacter _character;
        [SerializeField] private string _faceStateName = "PlayerFacialExpression";
        [Tooltip("State that always holds the latest voice-tone description. A state (not an event) because the " +
                 "SER result usually arrives after ConvAI has started the current reply, so it shapes the next one.")]
        [SerializeField] private string _voiceStateName = "PlayerVoiceTone";

        [Tooltip("Settings menu switch 'Send emotions to Dolfus'. Empty = always send when Character is set.")]
        [SerializeField] private AppSettingsSO _settings;

        [Tooltip("Hold times and thresholds (Assets/_Project/Data/EmotionTuning.asset).")]
        [SerializeField] private EmotionTuningSO _tuning;

        [Header("Debug")]
        [SerializeField] private bool _logToConsole = true;
        [Tooltip("Also log every new face candidate with its neutral/sad/happy shares (for tuning).")]
        [SerializeField] private bool _logFaceCandidates;

        // --- Current state (shown on the debug panel through AppendDebugText) ---
        /// <summary>True when face/voice notes are actually sent (character assigned and not switched off in settings).</summary>
        public bool SendsToCharacter => _character != null && (_settings == null || _settings.SendEmotionsToCharacter);
        public string FaceCandidate => _faceHold.Candidate;
        public string FaceSent => _faceHold.Sent;
        public bool PlayerSpeaking { get; private set; }
        public string LastVoiceDescription { get; private set; } = "-";

        private readonly LabelHold _faceHold = new LabelHold();
        private VoiceBaseline _baseline;

        // Face label cache: only rebuilt when a new FER packet arrives or the connection changes,
        // so Update() does not allocate a new string every frame.
        private FerPacket _labelPacket;
        private bool _labelConnected;
        private string _label;

        private void Awake()
        {
            if (_tuning != null)
            {
                _baseline = new VoiceBaseline(_tuning.CalibrationUtterances);
                return;
            }
            Debug.LogError($"{nameof(EmotionContextBridge)}: no {nameof(EmotionTuningSO)} assigned; disabled.", this);
            enabled = false;
        }

        private void OnEnable()
        {
            if (_ser != null) _ser.PacketReceived += OnSpeechPacket;
        }

        private void OnDisable()
        {
            if (_ser != null) _ser.PacketReceived -= OnSpeechPacket;
        }

        public void AppendDebugText(StringBuilder sb)
        {
            sb.AppendLine($"Face now:     {FaceCandidate}");
            sb.AppendLine($"Face sent:    {FaceSent}{(PlayerSpeaking ? "   [FROZEN - player speaking]" : "")}");
            sb.AppendLine($"Player:       {(PlayerSpeaking ? ">> SPEAKING <<" : "listening")}");
            sb.AppendLine($"Last voice:   {LastVoiceDescription}");
            sb.AppendLine(_baseline == null ? "Baseline:     -"
                : _baseline.Calibrated
                    ? $"Baseline:     arousal {_baseline.Arousal:F2}  valence {_baseline.Valence:F2}"
                    : $"Baseline:     calibrating {_baseline.Count}/{_baseline.RequiredUtterances} utterances");
            sb.Append("ConvAI:       ");
            sb.AppendLine(_character == null
                ? "NOT ASSIGNED (test mode, nothing sent)"
                : SendsToCharacter
                    ? $"sending to '{_character.name}'"
                    : "OFF in Settings (test mode, nothing sent)");
        }

        public void ResetCalibration()
        {
            _baseline?.Reset();
            Log("voice calibration reset");
        }

        // ---------------- Face ----------------

        private void Update()
        {
            if (_fer == null || PlayerSpeaking) return;   // freeze face while the player talks

            string label = CurrentFaceLabel();
            if (_logFaceCandidates && label != _faceHold.Candidate)
                Log($"face candidate \"{label}\" {DescribeShares(_fer.Latest)}");

            float hold = FaceLabels.HoldSeconds(label, _tuning.FaceHoldSeconds, _tuning.LookAwayHoldSeconds);
            if (!_faceHold.Update(label, Time.time, hold)) return;

            Log($"face -> \"{label}\"");
            if (SendsToCharacter)
                _character.DynamicContext.SetState(_faceStateName, label);   // Silent by default
        }

        private string CurrentFaceLabel()
        {
            FerPacket p = _fer.Latest;
            bool connected = _fer.Connected;
            if (_label != null && ReferenceEquals(p, _labelPacket) && connected == _labelConnected)
                return _label;

            _labelPacket = p;
            _labelConnected = connected;
            _label = BuildFaceLabel(p, connected);
            return _label;
        }

        private static string DescribeShares(FerPacket p)
        {
            if (p == null || !p.face || p.emotions == null || p.emotions.Total <= 0f) return "";
            FerEmotions e = p.emotions;
            float total = e.Total;
            return $"(neutral {e.neutral / total:P0}, sad {e.sad / total:P0}, happy {e.happy / total:P0}, " +
                   $"angry {e.angry / total:P0}, other {(e.fear + e.disgust + e.surprise) / total:P0})";
        }

        private string BuildFaceLabel(FerPacket p, bool connected)
        {
            FerEmotions e = p?.emotions;
            string dom = p?.dominant_emotion;
            return FaceLabels.Build(p != null && connected, p != null && p.face, dom,
                                    e != null && dom != null ? e.Get(dom) : 0f, e != null ? e.Total : 0f,
                                    _tuning.ClearFaceShare, _tuning.StrongFaceShare);
        }

        // ---------------- Voice ----------------

        private void OnSpeechPacket(SpeechPacket p)
        {
            switch (p.type)
            {
                case "speech_start":
                    PlayerSpeaking = true;
                    Log("player started speaking (face frozen)");
                    break;

                case "speech_end":
                    PlayerSpeaking = false;
                    _faceHold.Restart(Time.time);   // face must be stable again before sending
                    Log("player stopped speaking");
                    break;

                case "keepalive":
                    PlayerSpeaking = p.speaking;  // recover if a start/end packet was lost
                    break;

                case "speech_emotion":
                    HandleVoiceEmotion(p);
                    break;
            }
        }

        private void HandleVoiceEmotion(SpeechPacket p)
        {
            string description = DescribeVoice(p);
            LastVoiceDescription = description;
            Log($"voice -> \"{description}\"  (a={p.arousal:F2} v={p.valence:F2}, " +
                $"{p.duration:F1}s, analysis {p.latency_ms:F0} ms)");

            if (!SendsToCharacter) return;
            // Option A (docs/M4_TIMING.md): accept that this usually reaches the NEXT reply. A state is
            // replaced each time instead of piling up as events, so Dolfus always sees only the latest tone.
            _character.DynamicContext.SetState(_voiceStateName,
                $"in their most recent sentence they sounded {description}");   // Silent by default
            _character.DynamicContext.Flush();   // don't wait for the batch window
        }

        private string DescribeVoice(SpeechPacket p)
        {
            if (!_baseline.Calibrated)
            {
                if (_baseline.Add(p.arousal, p.valence))
                    Log($"voice baseline set: arousal {_baseline.Arousal:F2}, valence {_baseline.Valence:F2}");
                return VoiceDescriptions.Absolute(p.arousal, p.valence,
                    _tuning.LowArousal, _tuning.HighArousal, _tuning.LowValence, _tuning.HighValence);
            }

            return VoiceDescriptions.Relative(p.arousal - _baseline.Arousal, p.valence - _baseline.Valence,
                                              _tuning.SlightDelta, _tuning.ClearDelta);
        }

        private void Log(string msg)
        {
            if (_logToConsole) Debug.Log($"[Emotion {Time.realtimeSinceStartup:F2}s] {msg}");
        }
    }
}

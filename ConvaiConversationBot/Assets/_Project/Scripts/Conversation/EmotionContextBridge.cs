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
    public class EmotionContextBridge : MonoBehaviour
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

        [Header("Face")]
        [Tooltip("A new face label must be stable this long before it is sent.")]
        [SerializeField] private float _faceHoldSeconds = 1.5f;
        [Tooltip("'Not visible' must last this long before it is sent, so brief glances away are ignored.")]
        [SerializeField] private float _lookAwayHoldSeconds = 3f;

        [Header("Voice")]
        [Tooltip("First N utterances set the player's personal baseline.")]
        [SerializeField] private int _calibrationUtterances = 3;
        [Tooltip("Difference from baseline counted as 'a bit' different.")]
        [SerializeField] private float _slightDelta = 0.07f;
        [Tooltip("Difference from baseline counted as 'much' different.")]
        [SerializeField] private float _clearDelta = 0.15f;

        [Header("Debug")]
        [SerializeField] private bool _logToConsole = true;
        [Tooltip("Also log every new face candidate with its neutral/sad/happy shares (for tuning).")]
        [SerializeField] private bool _logFaceCandidates;

        // --- Read by the debug panel ---
        public ConvaiCharacter Character => _character;
        /// <summary>True when face/voice notes are actually sent (character assigned and not switched off in settings).</summary>
        public bool SendsToCharacter => _character != null && (_settings == null || _settings.SendEmotionsToCharacter);
        public int CalibrationUtterances => _calibrationUtterances;
        public string FaceCandidate { get; private set; } = "-";
        public string FaceSent { get; private set; } = "-";
        public bool PlayerSpeaking { get; private set; }
        public string LastVoiceDescription { get; private set; } = "-";
        public int CalibrationCount { get; private set; }
        public bool Calibrated => CalibrationCount >= _calibrationUtterances;
        public float BaselineArousal { get; private set; }
        public float BaselineValence { get; private set; }

        private const string NotVisibleLabel = "not visible (looking away)";

        private float _candidateSince;
        private float _sumArousal, _sumValence;

        // Face label cache: only rebuilt when a new FER packet arrives or the connection changes,
        // so Update() does not allocate a new string every frame.
        private FerPacket _labelPacket;
        private bool _labelConnected;
        private string _label;

        private void OnEnable()
        {
            if (_ser != null) _ser.PacketReceived += OnSpeechPacket;
        }

        private void OnDisable()
        {
            if (_ser != null) _ser.PacketReceived -= OnSpeechPacket;
        }

        public void ResetCalibration()
        {
            CalibrationCount = 0;
            _sumArousal = _sumValence = 0f;
            BaselineArousal = BaselineValence = 0f;
            Log("voice calibration reset");
        }

        // ---------------- Face ----------------

        private void Update()
        {
            if (_fer == null || PlayerSpeaking) return;   // freeze face while the player talks

            string label = CurrentFaceLabel();
            if (label != FaceCandidate)
            {
                FaceCandidate = label;
                _candidateSince = Time.time;
                if (_logFaceCandidates) Log($"face candidate \"{label}\" {DescribeShares(_fer.Latest)}");
                return;
            }
            float hold = label == NotVisibleLabel ? _lookAwayHoldSeconds : _faceHoldSeconds;
            if (label == FaceSent || Time.time - _candidateSince < hold) return;

            FaceSent = label;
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

        private static string BuildFaceLabel(FerPacket p, bool connected)
        {
            if (p == null || !connected) return "unknown (camera not available)";
            if (!p.face) return NotVisibleLabel;
            if (p.emotions == null) return "unknown";

            float total = p.emotions.Total;
            if (total <= 0f) return "unknown";

            string dom = p.dominant_emotion;
            if (dom == "neutral") return "neutral, calm";

            // The FER server amplifies values (can exceed 100), so use the share of the total.
            float share = p.emotions.Get(dom) / total;
            string intensity = share > 0.6f ? "strongly" : share > 0.35f ? "clearly" : "slightly";
            return $"{intensity} {dom}";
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
                    _candidateSince = Time.time;   // face must be stable again before sending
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
            if (!Calibrated)
            {
                _sumArousal += p.arousal;
                _sumValence += p.valence;
                CalibrationCount++;
                if (Calibrated)
                {
                    BaselineArousal = _sumArousal / CalibrationCount;
                    BaselineValence = _sumValence / CalibrationCount;
                    Log($"voice baseline set: arousal {BaselineArousal:F2}, valence {BaselineValence:F2}");
                }
                return DescribeAbsolute(p);
            }

            float da = p.arousal - BaselineArousal;
            float dv = p.valence - BaselineValence;

            string energy =
                da >  _clearDelta  ? "much more energetic than usual" :
                da >  _slightDelta ? "a bit more energetic than usual" :
                da < -_clearDelta  ? "much flatter and quieter than usual" :
                da < -_slightDelta ? "a bit flatter than usual" :
                                     "about as energetic as usual";

            string tone =
                dv >  _clearDelta  ? "much warmer and more positive than usual" :
                dv >  _slightDelta ? "a bit more positive than usual" :
                dv < -_clearDelta  ? "much more negative than usual" :
                dv < -_slightDelta ? "a bit more negative than usual" :
                                     "with their usual tone";

            return $"{energy}, {tone}";
        }

        private static string DescribeAbsolute(SpeechPacket p)
        {
            string energy = p.arousal > 0.65f ? "energetic" : p.arousal < 0.35f ? "low-energy and subdued" : "even";
            string tone = p.valence > 0.6f ? "positive" : p.valence < 0.4f ? "negative" : "neutral";
            return $"{energy} and {tone}";
        }

        private void Log(string msg)
        {
            if (_logToConsole) Debug.Log($"[Emotion {Time.realtimeSinceStartup:F2}s] {msg}");
        }
    }
}

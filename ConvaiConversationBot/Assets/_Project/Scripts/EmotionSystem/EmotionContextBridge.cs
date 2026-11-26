using UnityEngine;
using Convai.Runtime;
using Convai.Runtime.Components;

/// <summary>
/// Combines face (FER) and voice (SER) and pushes them into the ConvAI character's Dynamic Context.
///  - While the player listens: face label -> state "PlayerFacialExpression" (silent).
///  - While the player speaks: face is frozen (talking corrupts FER).
///  - After each utterance: voice tone -> event, flushed immediately so it reaches the current turn.
/// Leave "Character" empty to test everything without ConvAI (watch the debug panel).
/// </summary>
public class EmotionContextBridge : MonoBehaviour
{
    [Header("Inputs")]
    public FERReceiver fer;
    public SERReceiver ser;

    [Header("ConvAI (leave empty to test without ConvAI)")]
    public ConvaiCharacter character;
    public string faceStateName = "PlayerFacialExpression";

    [Header("Face")]
    [Tooltip("A new face label must be stable this long before it is sent.")]
    public float faceHoldSeconds = 1.5f;

    [Header("Voice")]
    [Tooltip("First N utterances set the player's personal baseline.")]
    public int calibrationUtterances = 3;
    [Tooltip("Difference from baseline counted as 'a bit' different.")]
    public float slightDelta = 0.07f;
    [Tooltip("Difference from baseline counted as 'much' different.")]
    public float clearDelta = 0.15f;

    [Header("Debug")]
    public bool logToConsole = true;

    // --- Read by the debug panel ---
    public string FaceCandidate { get; private set; } = "-";
    public string FaceSent { get; private set; } = "-";
    public bool PlayerSpeaking { get; private set; }
    public string LastVoiceDescription { get; private set; } = "-";
    public int CalibrationCount { get; private set; }
    public bool Calibrated => CalibrationCount >= calibrationUtterances;
    public float BaselineArousal { get; private set; }
    public float BaselineValence { get; private set; }

    float candidateSince;
    float sumArousal, sumValence;

    void OnEnable()
    {
        if (ser != null) ser.PacketReceived += OnSpeechPacket;
    }

    void OnDisable()
    {
        if (ser != null) ser.PacketReceived -= OnSpeechPacket;
    }

    public void ResetCalibration()
    {
        CalibrationCount = 0;
        sumArousal = sumValence = 0f;
        BaselineArousal = BaselineValence = 0f;
        Log("voice calibration reset");
    }

    // ---------------- Face ----------------

    void Update()
    {
        if (fer == null || PlayerSpeaking) return;   // freeze face while the player talks

        string label = CurrentFaceLabel();
        if (label != FaceCandidate)
        {
            FaceCandidate = label;
            candidateSince = Time.time;
            return;
        }
        if (label == FaceSent || Time.time - candidateSince < faceHoldSeconds) return;

        FaceSent = label;
        Log($"face -> \"{label}\"");
        if (character != null)
            character.DynamicContext.SetState(faceStateName, label);   // Silent by default
    }

    string CurrentFaceLabel()
    {
        FerPacket p = fer.Latest;
        if (p == null || !fer.Connected) return "unknown (camera not available)";
        if (!p.face) return "not visible (looking away)";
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

    void OnSpeechPacket(SpeechPacket p)
    {
        switch (p.type)
        {
            case "speech_start":
                PlayerSpeaking = true;
                Log("player started speaking (face frozen)");
                break;

            case "speech_end":
                PlayerSpeaking = false;
                candidateSince = Time.time;   // face must be stable again before sending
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

    void HandleVoiceEmotion(SpeechPacket p)
    {
        string description = DescribeVoice(p);
        LastVoiceDescription = description;
        Log($"voice -> \"{description}\"  (a={p.arousal:F2} v={p.valence:F2}, " +
            $"{p.duration:F1}s, analysis {p.latency_ms:F0} ms)");

        if (character == null) return;
        character.DynamicContext.AddEvent(
            $"The player's voice in what they just said sounded {description}.",
            ConvaiRespondMode.Silent);
        character.DynamicContext.Flush();   // don't wait for the batch window
    }

    string DescribeVoice(SpeechPacket p)
    {
        if (!Calibrated)
        {
            sumArousal += p.arousal;
            sumValence += p.valence;
            CalibrationCount++;
            if (Calibrated)
            {
                BaselineArousal = sumArousal / CalibrationCount;
                BaselineValence = sumValence / CalibrationCount;
                Log($"voice baseline set: arousal {BaselineArousal:F2}, valence {BaselineValence:F2}");
            }
            return DescribeAbsolute(p);
        }

        float da = p.arousal - BaselineArousal;
        float dv = p.valence - BaselineValence;

        string energy =
            da >  clearDelta  ? "much more energetic than usual" :
            da >  slightDelta ? "a bit more energetic than usual" :
            da < -clearDelta  ? "much flatter and quieter than usual" :
            da < -slightDelta ? "a bit flatter than usual" :
                                "about as energetic as usual";

        string tone =
            dv >  clearDelta  ? "much warmer and more positive than usual" :
            dv >  slightDelta ? "a bit more positive than usual" :
            dv < -clearDelta  ? "much more negative than usual" :
            dv < -slightDelta ? "a bit more negative than usual" :
                                "with their usual tone";

        return $"{energy}, {tone}";
    }

    static string DescribeAbsolute(SpeechPacket p)
    {
        string energy = p.arousal > 0.65f ? "energetic" : p.arousal < 0.35f ? "low-energy and subdued" : "even";
        string tone = p.valence > 0.6f ? "positive" : p.valence < 0.4f ? "negative" : "neutral";
        return $"{energy} and {tone}";
    }

    void Log(string msg)
    {
        if (logToConsole) Debug.Log($"[Emotion {Time.realtimeSinceStartup:F2}s] {msg}");
    }
}

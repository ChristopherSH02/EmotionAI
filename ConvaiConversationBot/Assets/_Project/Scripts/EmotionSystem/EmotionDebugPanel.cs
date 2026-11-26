using System.Text;
using UnityEngine;

/// <summary>
/// On-screen text panel showing what the emotion system sees and sends.
/// Text-only status (no colour coding). Untick "Show" to hide it.
/// </summary>
public class EmotionDebugPanel : MonoBehaviour
{
    public FERReceiver fer;
    public SERReceiver ser;
    public EmotionContextBridge bridge;
    public bool show = true;
    public int fontSize = 16;

    readonly StringBuilder sb = new StringBuilder();
    GUIStyle style;

    void OnGUI()
    {
        if (!show) return;
        style ??= new GUIStyle(GUI.skin.box)
        {
            alignment = TextAnchor.UpperLeft,
            fontSize = fontSize,
            wordWrap = true,
            padding = new RectOffset(12, 12, 10, 10)
        };

        sb.Clear();
        sb.AppendLine("EMOTION DEBUG");
        sb.AppendLine();

        // Face
        sb.AppendLine($"FER server:   {(fer != null && fer.Connected ? "CONNECTED" : "NO DATA")}");
        if (fer != null && fer.Latest != null && fer.Latest.face && fer.Latest.emotions != null)
        {
            string dom = fer.Latest.dominant_emotion;
            sb.AppendLine($"  raw dominant: {dom} ({fer.Latest.emotions.Get(dom):F0})");
        }
        if (bridge != null)
        {
            sb.AppendLine($"  face now:     {bridge.FaceCandidate}");
            sb.AppendLine($"  face sent:    {bridge.FaceSent}{(bridge.PlayerSpeaking ? "   [FROZEN - player speaking]" : "")}");
        }
        sb.AppendLine();

        // Voice
        sb.AppendLine($"SER server:   {(ser != null && ser.Connected ? "CONNECTED" : "NO DATA")}");
        if (bridge != null)
        {
            sb.AppendLine($"  player:       {(bridge.PlayerSpeaking ? ">> SPEAKING <<" : "listening")}");
            sb.AppendLine($"  last voice:   {bridge.LastVoiceDescription}");
        }
        if (ser != null && ser.LastEmotion != null)
        {
            var e = ser.LastEmotion;
            sb.AppendLine($"  raw:          arousal {e.arousal:F2}  valence {e.valence:F2}  " +
                          $"({e.duration:F1}s, {e.latency_ms:F0} ms)");
        }
        if (bridge != null)
        {
            sb.AppendLine(bridge.Calibrated
                ? $"  baseline:     arousal {bridge.BaselineArousal:F2}  valence {bridge.BaselineValence:F2}"
                : $"  baseline:     calibrating {bridge.CalibrationCount}/{bridge.calibrationUtterances} utterances");
        }
        sb.AppendLine();

        // ConvAI
        sb.Append("ConvAI:       ");
        sb.Append(bridge != null && bridge.character != null
            ? $"sending to '{bridge.character.name}'"
            : "NOT ASSIGNED (test mode, nothing sent)");

        GUI.Box(new Rect(10, 10, 520, 330), sb.ToString(), style);
    }
}

using UnityEngine;

namespace EmotionAI.Conversation
{
    /// <summary>
    /// Tuning values for turning FER/SER data into the face and voice notes sent to the character.
    /// Read-only at runtime (docs/ARCHITECTURE.md section 2). Results of earlier tuning: docs/M5_TUNING.md.
    /// </summary>
    [CreateAssetMenu(menuName = "EmotionAI/Emotion Tuning", fileName = "EmotionTuning")]
    public class EmotionTuningSO : ScriptableObject
    {
        [Header("Face")]
        [Tooltip("A new face label must be stable this long before it is sent.")]
        [SerializeField] private float _faceHoldSeconds = 1.5f;
        [Tooltip("'Not visible' must last this long before it is sent, so brief glances away are ignored.")]
        [SerializeField] private float _lookAwayHoldSeconds = 3f;
        [Tooltip("Share of the dominant emotion (of all emotions) above which it counts as 'clearly'.")]
        [Range(0f, 1f)] [SerializeField] private float _clearFaceShare = 0.35f;
        [Tooltip("Share of the dominant emotion above which it counts as 'strongly'.")]
        [Range(0f, 1f)] [SerializeField] private float _strongFaceShare = 0.6f;

        [Header("Voice baseline")]
        [Tooltip("First N utterances set the player's personal baseline.")]
        [Min(1)] [SerializeField] private int _calibrationUtterances = 3;
        [Tooltip("Difference from baseline counted as 'a bit' different.")]
        [SerializeField] private float _slightDelta = 0.07f;
        [Tooltip("Difference from baseline counted as 'much' different.")]
        [SerializeField] private float _clearDelta = 0.15f;

        [Header("Voice before calibration (absolute arousal/valence, 0..1)")]
        [Range(0f, 1f)] [SerializeField] private float _lowArousal = 0.35f;
        [Range(0f, 1f)] [SerializeField] private float _highArousal = 0.65f;
        [Range(0f, 1f)] [SerializeField] private float _lowValence = 0.4f;
        [Range(0f, 1f)] [SerializeField] private float _highValence = 0.6f;

        public float FaceHoldSeconds => _faceHoldSeconds;
        public float LookAwayHoldSeconds => _lookAwayHoldSeconds;
        public float ClearFaceShare => _clearFaceShare;
        public float StrongFaceShare => _strongFaceShare;
        public int CalibrationUtterances => _calibrationUtterances;
        public float SlightDelta => _slightDelta;
        public float ClearDelta => _clearDelta;
        public float LowArousal => _lowArousal;
        public float HighArousal => _highArousal;
        public float LowValence => _lowValence;
        public float HighValence => _highValence;
    }
}

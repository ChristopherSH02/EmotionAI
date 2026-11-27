namespace EmotionAI.Core
{
    /// <summary>
    /// Turns one FER reading into the short face label sent to the character, e.g. "clearly sad".
    /// Pure logic (no Unity objects) so it can be unit tested.
    /// </summary>
    public static class FaceLabels
    {
        public const string CameraUnavailable = "unknown (camera not available)";
        public const string NotVisible = "not visible (looking away)";
        public const string Unknown = "unknown";
        public const string Neutral = "neutral, calm";

        /// <param name="connected">A FER packet exists and the server is still sending.</param>
        /// <param name="faceVisible">FER found a face in the frame.</param>
        /// <param name="dominant">Dominant emotion name, e.g. "sad".</param>
        /// <param name="dominantValue">Value of the dominant emotion.</param>
        /// <param name="total">Sum of all emotion values (the FER server amplifies values, so they can exceed 100).</param>
        /// <param name="clearShare">Share of the total above which the emotion counts as "clearly".</param>
        /// <param name="strongShare">Share of the total above which the emotion counts as "strongly".</param>
        public static string Build(bool connected, bool faceVisible, string dominant, float dominantValue, float total,
                                   float clearShare, float strongShare)
        {
            if (!connected) return CameraUnavailable;
            if (!faceVisible) return NotVisible;
            if (string.IsNullOrEmpty(dominant) || total <= 0f) return Unknown;
            if (dominant == "neutral") return Neutral;

            float share = dominantValue / total;
            string intensity = share > strongShare ? "strongly" : share > clearShare ? "clearly" : "slightly";
            return $"{intensity} {dominant}";
        }

        /// <summary>How long a label must stay stable before it is sent. Brief glances away need longer.</summary>
        public static float HoldSeconds(string label, float faceHoldSeconds, float lookAwayHoldSeconds) =>
            label == NotVisible ? lookAwayHoldSeconds : faceHoldSeconds;
    }
}

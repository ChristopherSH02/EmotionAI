namespace EmotionAI.Core
{
    /// <summary>
    /// The player's personal voice baseline: the average arousal and valence of their first few utterances.
    /// Pure logic so it can be unit tested.
    /// </summary>
    public class VoiceBaseline
    {
        private readonly int _requiredUtterances;
        private float _sumArousal, _sumValence;

        public VoiceBaseline(int requiredUtterances)
        {
            _requiredUtterances = requiredUtterances < 1 ? 1 : requiredUtterances;
        }

        public int RequiredUtterances => _requiredUtterances;
        public int Count { get; private set; }
        public bool Calibrated => Count >= _requiredUtterances;
        public float Arousal { get; private set; }
        public float Valence { get; private set; }

        /// <summary>
        /// Add one utterance while calibrating. Returns true when this utterance completed the baseline.
        /// Ignored once calibrated.
        /// </summary>
        public bool Add(float arousal, float valence)
        {
            if (Calibrated) return false;

            _sumArousal += arousal;
            _sumValence += valence;
            Count++;
            if (!Calibrated) return false;

            Arousal = _sumArousal / Count;
            Valence = _sumValence / Count;
            return true;
        }

        public void Reset()
        {
            Count = 0;
            _sumArousal = _sumValence = 0f;
            Arousal = Valence = 0f;
        }
    }
}

namespace EmotionAI.Core
{
    /// <summary>
    /// Debounces a changing label: a new label becomes the candidate, and is only reported as "send now"
    /// once it has stayed the same for the hold time. Each label is sent once until it changes.
    /// Pure logic (time is passed in) so it can be unit tested.
    /// </summary>
    public class LabelHold
    {
        public const string None = "-";

        private float _candidateSince;

        /// <summary>The label currently being watched.</summary>
        public string Candidate { get; private set; } = None;

        /// <summary>The last label that was reported as "send now".</summary>
        public string Sent { get; private set; } = None;

        /// <summary>Feed the current label. Returns true exactly when it should be sent now.</summary>
        public bool Update(string label, float now, float holdSeconds)
        {
            if (label != Candidate)
            {
                Candidate = label;
                _candidateSince = now;
                return false;
            }
            if (label == Sent || now - _candidateSince < holdSeconds) return false;

            Sent = label;
            return true;
        }

        /// <summary>Restart the hold timer for the current candidate (e.g. after the player stops speaking).</summary>
        public void Restart(float now) => _candidateSince = now;
    }
}

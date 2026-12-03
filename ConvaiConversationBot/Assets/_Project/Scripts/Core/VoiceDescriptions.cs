namespace EmotionAI.Core
{
    /// <summary>
    /// Turns SER arousal/valence (0..1) into the short voice description sent to the character.
    /// Pure logic so it can be unit tested.
    /// </summary>
    public static class VoiceDescriptions
    {
        /// <summary>Before calibration: describe the absolute values, e.g. "energetic and positive".</summary>
        public static string Absolute(float arousal, float valence,
                                      float lowArousal, float highArousal, float lowValence, float highValence)
        {
            string energy = arousal > highArousal ? "energetic" : arousal < lowArousal ? "low-energy and subdued" : "even";
            string tone = valence > highValence ? "positive" : valence < lowValence ? "negative" : "neutral";
            return $"{energy} and {tone}";
        }

        /// <summary>After calibration: describe the difference from the player's baseline.</summary>
        /// <param name="arousalDelta">Arousal minus baseline arousal.</param>
        /// <param name="valenceDelta">Valence minus baseline valence.</param>
        /// <param name="slightDelta">Difference counted as "a bit" different.</param>
        /// <param name="clearDelta">Difference counted as "much" different.</param>
        public static string Relative(float arousalDelta, float valenceDelta, float slightDelta, float clearDelta)
        {
            string energy =
                arousalDelta >  clearDelta  ? "much more energetic than usual" :
                arousalDelta >  slightDelta ? "a bit more energetic than usual" :
                arousalDelta < -clearDelta  ? "much flatter and quieter than usual" :
                arousalDelta < -slightDelta ? "a bit flatter than usual" :
                                              "about as energetic as usual";

            string tone =
                valenceDelta >  clearDelta  ? "much warmer and more positive than usual" :
                valenceDelta >  slightDelta ? "a bit more positive than usual" :
                valenceDelta < -clearDelta  ? "much more negative than usual" :
                valenceDelta < -slightDelta ? "a bit more negative than usual" :
                                              "with their usual tone";

            return $"{energy}, {tone}";
        }
    }
}

using EmotionAI.Core;
using NUnit.Framework;

namespace EmotionAI.Tests
{
    public class VoiceDescriptionsTests
    {
        private const float Slight = 0.07f;
        private const float Clear = 0.15f;

        private static string Absolute(float arousal, float valence) =>
            VoiceDescriptions.Absolute(arousal, valence, 0.35f, 0.65f, 0.4f, 0.6f);

        [TestCase(0.78f, 0.94f, "energetic and positive")]      // live test 3, happy
        [TestCase(0.43f, 0.24f, "even and negative")]            // live test 3, tired
        [TestCase(0.34f, 0.68f, "low-energy and subdued and positive")]
        [TestCase(0.50f, 0.50f, "even and neutral")]
        public void Absolute_UsesThresholds(float arousal, float valence, string expected) =>
            Assert.AreEqual(expected, Absolute(arousal, valence));

        [Test]
        public void Absolute_BoundaryValues_AreMiddle() =>
            Assert.AreEqual("even and neutral", Absolute(0.65f, 0.4f));

        [TestCase( 0.20f, "much more energetic than usual")]
        [TestCase( 0.10f, "a bit more energetic than usual")]
        [TestCase( 0.00f, "about as energetic as usual")]
        [TestCase(-0.10f, "a bit flatter than usual")]
        [TestCase(-0.20f, "much flatter and quieter than usual")]
        public void Relative_Energy(float arousalDelta, string expectedEnergy) =>
            StringAssert.StartsWith(expectedEnergy + ",", VoiceDescriptions.Relative(arousalDelta, 0f, Slight, Clear));

        [TestCase( 0.20f, "much warmer and more positive than usual")]
        [TestCase( 0.10f, "a bit more positive than usual")]
        [TestCase( 0.00f, "with their usual tone")]
        [TestCase(-0.10f, "a bit more negative than usual")]
        [TestCase(-0.20f, "much more negative than usual")]
        public void Relative_Tone(float valenceDelta, string expectedTone) =>
            StringAssert.EndsWith(", " + expectedTone, VoiceDescriptions.Relative(0f, valenceDelta, Slight, Clear));

        [Test]
        public void Relative_ExactlyAtDelta_IsNotMore() =>
            Assert.AreEqual("about as energetic as usual, with their usual tone",
                            VoiceDescriptions.Relative(Slight, -Slight, Slight, Clear));
    }
}

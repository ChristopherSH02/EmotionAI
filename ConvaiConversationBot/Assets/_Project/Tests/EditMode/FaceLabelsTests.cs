using EmotionAI.Core;
using NUnit.Framework;

namespace EmotionAI.Tests
{
    public class FaceLabelsTests
    {
        private const float Clear = 0.35f;
        private const float Strong = 0.6f;

        private static string Label(float dominantValue, float total, string dominant = "sad") =>
            FaceLabels.Build(true, true, dominant, dominantValue, total, Clear, Strong);

        [Test]
        public void NotConnected_IsCameraUnavailable() =>
            Assert.AreEqual(FaceLabels.CameraUnavailable, FaceLabels.Build(false, true, "sad", 50, 100, Clear, Strong));

        [Test]
        public void NoFace_IsNotVisible() =>
            Assert.AreEqual(FaceLabels.NotVisible, FaceLabels.Build(true, false, "sad", 50, 100, Clear, Strong));

        [Test]
        public void ZeroTotal_IsUnknown() => Assert.AreEqual(FaceLabels.Unknown, Label(0, 0));

        [Test]
        public void MissingDominant_IsUnknown() => Assert.AreEqual(FaceLabels.Unknown, Label(50, 100, dominant: null));

        [Test]
        public void NeutralDominant_IsNeutralCalm() => Assert.AreEqual(FaceLabels.Neutral, Label(90, 100, "neutral"));

        [TestCase(61f, "strongly sad")]
        [TestCase(60f, "clearly sad")]    // must be above the threshold, not equal
        [TestCase(36f, "clearly sad")]
        [TestCase(35f, "slightly sad")]
        [TestCase(20f, "slightly sad")]
        public void Intensity_UsesShareOfTotal(float dominantValue, string expected) =>
            Assert.AreEqual(expected, Label(dominantValue, 100));

        [Test]
        public void AmplifiedValuesAbove100_StillUseShare() =>
            Assert.AreEqual("strongly happy", Label(150, 200, "happy"));   // 75 % share

        [Test]
        public void NotVisible_UsesLookAwayHold() =>
            Assert.AreEqual(3f, FaceLabels.HoldSeconds(FaceLabels.NotVisible, 1.5f, 3f));

        [Test]
        public void OtherLabels_UseFaceHold() =>
            Assert.AreEqual(1.5f, FaceLabels.HoldSeconds("clearly sad", 1.5f, 3f));
    }
}

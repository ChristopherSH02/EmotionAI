using EmotionAI.Core;
using NUnit.Framework;

namespace EmotionAI.Tests
{
    public class VoiceBaselineTests
    {
        [Test]
        public void CompletesAfterRequiredUtterances_WithAverage()
        {
            var baseline = new VoiceBaseline(3);
            Assert.IsFalse(baseline.Add(0.4f, 0.6f));
            Assert.IsFalse(baseline.Add(0.5f, 0.7f));
            Assert.IsFalse(baseline.Calibrated);
            Assert.IsTrue(baseline.Add(0.6f, 0.8f));
            Assert.IsTrue(baseline.Calibrated);
            Assert.AreEqual(0.5f, baseline.Arousal, 1e-5f);
            Assert.AreEqual(0.7f, baseline.Valence, 1e-5f);
        }

        [Test]
        public void IgnoresUtterancesAfterCalibration()
        {
            var baseline = new VoiceBaseline(1);
            baseline.Add(0.5f, 0.5f);
            Assert.IsFalse(baseline.Add(1f, 1f));
            Assert.AreEqual(1, baseline.Count);
            Assert.AreEqual(0.5f, baseline.Arousal, 1e-5f);
        }

        [Test]
        public void Reset_StartsOver()
        {
            var baseline = new VoiceBaseline(1);
            baseline.Add(0.5f, 0.5f);
            baseline.Reset();
            Assert.IsFalse(baseline.Calibrated);
            Assert.AreEqual(0, baseline.Count);
            Assert.AreEqual(0f, baseline.Arousal);
        }

        [Test]
        public void RequiredBelowOne_IsTreatedAsOne() =>
            Assert.AreEqual(1, new VoiceBaseline(0).RequiredUtterances);
    }
}

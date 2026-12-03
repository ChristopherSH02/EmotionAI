using EmotionAI.Core;
using NUnit.Framework;

namespace EmotionAI.Tests
{
    public class LabelHoldTests
    {
        private const float Hold = 1.5f;

        [Test]
        public void StartsEmpty()
        {
            var hold = new LabelHold();
            Assert.AreEqual(LabelHold.None, hold.Candidate);
            Assert.AreEqual(LabelHold.None, hold.Sent);
        }

        [Test]
        public void NewLabel_BecomesCandidate_NotSent()
        {
            var hold = new LabelHold();
            Assert.IsFalse(hold.Update("sad", 0f, Hold));
            Assert.AreEqual("sad", hold.Candidate);
            Assert.AreEqual(LabelHold.None, hold.Sent);
        }

        [Test]
        public void StableLabel_IsSentAfterHold_Once()
        {
            var hold = new LabelHold();
            hold.Update("sad", 0f, Hold);
            Assert.IsFalse(hold.Update("sad", 1.4f, Hold));
            Assert.IsTrue(hold.Update("sad", 1.5f, Hold));
            Assert.AreEqual("sad", hold.Sent);
            Assert.IsFalse(hold.Update("sad", 5f, Hold));   // not sent again
        }

        [Test]
        public void Flicker_ResetsTheTimer()
        {
            var hold = new LabelHold();
            hold.Update("sad", 0f, Hold);
            hold.Update("neutral", 1f, Hold);
            hold.Update("sad", 1.2f, Hold);
            Assert.IsFalse(hold.Update("sad", 2f, Hold));   // only 0.8 s since "sad" came back
            Assert.IsTrue(hold.Update("sad", 2.7f, Hold));
        }

        [Test]
        public void BriefGlance_ShorterThanLookAwayHold_IsNotSent()
        {
            var hold = new LabelHold();
            hold.Update("neutral", 0f, 1.5f);
            hold.Update("neutral", 2f, 1.5f);                 // neutral sent
            hold.Update(FaceLabels.NotVisible, 3f, 3f);
            Assert.IsFalse(hold.Update(FaceLabels.NotVisible, 4.5f, 3f));   // 1.5 s glance
            Assert.IsFalse(hold.Update("neutral", 4.6f, 1.5f));             // back: still the sent label
            Assert.AreEqual("neutral", hold.Sent);
        }

        [Test]
        public void Restart_DelaysSending()
        {
            var hold = new LabelHold();
            hold.Update("sad", 0f, Hold);
            hold.Restart(1f);   // e.g. the player just stopped speaking
            Assert.IsFalse(hold.Update("sad", 2f, Hold));
            Assert.IsTrue(hold.Update("sad", 2.5f, Hold));
        }
    }
}

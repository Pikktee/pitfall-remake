using NUnit.Framework;
using Pitfall.Visual;

namespace Pitfall.Tests
{
    /// <summary>
    /// Prüft die reine Frame-Index-Logik (Loop, Ping-Pong, Grenzfälle), die der
    /// <see cref="SpriteFrameAnimator"/> zur Laufzeit verwendet.
    /// </summary>
    public class FrameSequenceTests
    {
        [Test]
        public void Loop_AdvancesWithTime()
        {
            // 10 fps, 4 Frames: alle 0.1s ein Frame weiter.
            Assert.AreEqual(0, FrameSequence.IndexAt(0.00f, 10f, 4));
            Assert.AreEqual(0, FrameSequence.IndexAt(0.05f, 10f, 4));
            Assert.AreEqual(1, FrameSequence.IndexAt(0.10f, 10f, 4));
            Assert.AreEqual(3, FrameSequence.IndexAt(0.30f, 10f, 4));
        }

        [Test]
        public void Loop_WrapsAround()
        {
            // step 4 -> 4 % 4 == 0
            Assert.AreEqual(0, FrameSequence.IndexAt(0.40f, 10f, 4));
            Assert.AreEqual(1, FrameSequence.IndexAt(0.50f, 10f, 4));
        }

        [Test]
        public void PingPong_GoesForwardThenBackward()
        {
            // 10 fps, 4 Frames -> Periode 6: 0,1,2,3,2,1, dann wieder 0,1,...
            Assert.AreEqual(3, FrameSequence.IndexAt(0.30f, 10f, 4, true));
            Assert.AreEqual(2, FrameSequence.IndexAt(0.40f, 10f, 4, true));
            Assert.AreEqual(1, FrameSequence.IndexAt(0.50f, 10f, 4, true));
            Assert.AreEqual(0, FrameSequence.IndexAt(0.60f, 10f, 4, true));
            Assert.AreEqual(1, FrameSequence.IndexAt(0.70f, 10f, 4, true));
        }

        [Test]
        public void SingleFrame_AlwaysZero()
        {
            Assert.AreEqual(0, FrameSequence.IndexAt(5f, 10f, 1));
            Assert.AreEqual(0, FrameSequence.IndexAt(5f, 10f, 0));
        }

        [Test]
        public void NonPositiveFpsOrNegativeTime_Zero()
        {
            Assert.AreEqual(0, FrameSequence.IndexAt(5f, 0f, 4));
            Assert.AreEqual(0, FrameSequence.IndexAt(-3f, 10f, 4));
        }
    }
}

using NUnit.Framework;
using Pitfall.Hazards;

namespace Pitfall.Tests
{
    public class TimedToggleTests
    {
        [Test]
        public void StartsInGivenState()
        {
            Assert.IsTrue(new TimedToggle(1f, 1f, startOn: true).IsOn);
            Assert.IsFalse(new TimedToggle(1f, 1f, startOn: false).IsOn);
        }

        [Test]
        public void Tick_BelowDuration_DoesNotToggle()
        {
            var toggle = new TimedToggle(1f, 1f, startOn: true);

            toggle.Tick(0.5f);

            Assert.IsTrue(toggle.IsOn);
        }

        [Test]
        public void Tick_PastOnDuration_TogglesOff()
        {
            var toggle = new TimedToggle(1f, 2f, startOn: true);

            toggle.Tick(1.1f);

            Assert.IsFalse(toggle.IsOn);
        }

        [Test]
        public void FullCycle_OnOffOn()
        {
            var toggle = new TimedToggle(1f, 1f, startOn: true);

            toggle.Tick(1f); // -> off
            Assert.IsFalse(toggle.IsOn);
            toggle.Tick(1f); // -> on
            Assert.IsTrue(toggle.IsOn);
        }

        [Test]
        public void Tick_LargeStep_TogglesMultipleTimes()
        {
            var toggle = new TimedToggle(1f, 1f, startOn: true);

            // on(1) -> off(1) -> on(1) -> off, Rest 0.2 in der off-Phase
            toggle.Tick(3.2f);

            Assert.IsFalse(toggle.IsOn);
        }

        [Test]
        public void Tick_RespectsRemainder_AcrossCalls()
        {
            var toggle = new TimedToggle(1f, 1f, startOn: true);

            toggle.Tick(0.8f); // on, Rest 0.8
            Assert.IsTrue(toggle.IsOn);
            toggle.Tick(0.3f); // 1.1 -> off (0.1 in off)
            Assert.IsFalse(toggle.IsOn);
        }
    }
}

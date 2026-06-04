using NUnit.Framework;
using Pitfall.Hazards;
using UnityEngine;

namespace Pitfall.Tests
{
    public class BatPathTests
    {
        [Test]
        public void Horizontal_StartsAtMin()
        {
            float x = BatPath.Horizontal(0f, -4f, 4f, 2f);
            Assert.AreEqual(-4f, x, 1e-4f);
        }

        [Test]
        public void Horizontal_StaysWithinBounds()
        {
            for (float t = 0f; t < 20f; t += 0.13f)
            {
                float x = BatPath.Horizontal(t, -4f, 4f, 2f);
                Assert.GreaterOrEqual(x, -4f - 1e-4f);
                Assert.LessOrEqual(x, 4f + 1e-4f);
            }
        }

        [Test]
        public void Horizontal_ZeroSpan_ReturnsMin()
        {
            Assert.AreEqual(5f, BatPath.Horizontal(3f, 5f, 5f, 2f), 1e-4f);
        }

        [Test]
        public void Vertical_StartsAtBase()
        {
            Assert.AreEqual(2f, BatPath.Vertical(2f, 0f, 1.5f, 3f), 1e-4f);
        }

        [Test]
        public void Vertical_StaysWithinAmplitude()
        {
            for (float t = 0f; t < 20f; t += 0.13f)
            {
                float y = BatPath.Vertical(2f, t, 1.5f, 3f);
                Assert.GreaterOrEqual(y, 2f - 1.5f - 1e-4f);
                Assert.LessOrEqual(y, 2f + 1.5f + 1e-4f);
            }
        }

        [Test]
        public void Vertical_PeakAtQuarterPeriod()
        {
            // sin(t*freq)=1 bei t*freq = pi/2
            float freq = 3f;
            float t = (Mathf.PI / 2f) / freq;
            float y = BatPath.Vertical(0f, t, 1.5f, freq);
            Assert.AreEqual(1.5f, y, 1e-3f);
        }
    }
}

using NUnit.Framework;
using Pitfall.Visual;
using UnityEngine;

namespace Pitfall.Tests
{
    public class ParallaxMathTests
    {
        [Test]
        public void FullFactor_MovesByFullDelta()
        {
            var result = ParallaxMath.Step(new Vector3(0f, 0f, 5f), new Vector3(2f, 1f, 0f), 1f);
            Assert.AreEqual(2f, result.x, 1e-4f);
            Assert.AreEqual(1f, result.y, 1e-4f);
        }

        [Test]
        public void ZeroFactor_DoesNotMove()
        {
            var result = ParallaxMath.Step(new Vector3(3f, 4f, 5f), new Vector3(2f, 1f, 0f), 0f);
            Assert.AreEqual(3f, result.x, 1e-4f);
            Assert.AreEqual(4f, result.y, 1e-4f);
        }

        [Test]
        public void HalfFactor_MovesHalfDelta()
        {
            var result = ParallaxMath.Step(Vector3.zero, new Vector3(4f, 2f, 0f), 0.5f);
            Assert.AreEqual(2f, result.x, 1e-4f);
            Assert.AreEqual(1f, result.y, 1e-4f);
        }

        [Test]
        public void PreservesZ()
        {
            var result = ParallaxMath.Step(new Vector3(0f, 0f, -7f), new Vector3(5f, 5f, 9f), 0.5f);
            Assert.AreEqual(-7f, result.z, 1e-4f);
        }
    }
}

using NUnit.Framework;
using Pitfall.Player;

namespace Pitfall.Tests
{
    public class MovementMathTests
    {
        [Test]
        public void ApproachSpeed_MovesTowardTarget_ByAccelTimesDt()
        {
            float result = MovementMath.ApproachSpeed(current: 0f, target: 10f, accel: 100f, dt: 0.02f);
            Assert.AreEqual(2f, result, 0.0001f);
        }

        [Test]
        public void ApproachSpeed_DoesNotOvershootTarget()
        {
            float result = MovementMath.ApproachSpeed(current: 9.9f, target: 10f, accel: 100f, dt: 0.02f);
            Assert.AreEqual(10f, result, 0.0001f);
        }

        [Test]
        public void ApproachSpeed_DeceleratesTowardZero()
        {
            float result = MovementMath.ApproachSpeed(current: 5f, target: 0f, accel: 100f, dt: 0.02f);
            Assert.AreEqual(3f, result, 0.0001f);
        }
    }
}

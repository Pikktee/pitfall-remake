using NUnit.Framework;
using Pitfall.Player;
using UnityEngine;

namespace Pitfall.Tests
{
    public class PendulumTests
    {
        [Test]
        public void FromGrab_AtBottom_DerivesLengthAngleAndOmega()
        {
            var pivot = new Vector2(0f, 5f);
            var player = new Vector2(0f, 1f);          // 4 Einheiten unter dem Pivot
            var velocity = new Vector2(5f, 0f);        // rein horizontal

            var p = Pendulum.FromGrab(pivot, player, velocity, maxLength: 6f, minLength: 1f, damping: 0f);

            Assert.AreEqual(4f, p.Length, 0.0001f);
            Assert.AreEqual(0f, p.Angle, 0.0001f);     // senkrecht nach unten
            Assert.AreEqual(1.25f, p.AngularVelocity, 0.0001f); // 5 / 4
        }

        [Test]
        public void FromGrab_PlacesPlayerWithoutSnap()
        {
            var pivot = new Vector2(0f, 5f);
            var player = new Vector2(2f, 2f);
            var p = Pendulum.FromGrab(pivot, player, Vector2.zero, 10f, 1f, 0f);

            Vector2 pos = p.PositionFrom(pivot);

            Assert.AreEqual(player.x, pos.x, 0.0001f);
            Assert.AreEqual(player.y, pos.y, 0.0001f);
        }

        [Test]
        public void TangentialVelocity_AtBottom_RecoversHorizontalSpeed()
        {
            var pivot = new Vector2(0f, 5f);
            var player = new Vector2(0f, 1f);
            var p = Pendulum.FromGrab(pivot, player, new Vector2(5f, 0f), 6f, 1f, 0f);

            Vector2 v = p.TangentialVelocity();

            Assert.AreEqual(5f, v.x, 0.0001f);
            Assert.AreEqual(0f, v.y, 0.0001f);
        }

        [Test]
        public void Step_FromRest_SwingsBackTowardBottom()
        {
            // Nach rechts ausgelenkt, in Ruhe -> Gravitation beschleunigt zurück (negatives ω).
            var p = new Pendulum { Length = 4f, Angle = 0.5f, AngularVelocity = 0f, Damping = 0f };

            p.Step(0.02f, gravity: 30f);

            Assert.Less(p.AngularVelocity, 0f);
            Assert.Less(p.Angle, 0.5f);
        }

        [Test]
        public void Step_ClampsToMaxAngle_NoOvershoot()
        {
            // Schnelle Rotation, enges Limit -> Winkel darf das Limit nicht überschreiten.
            var p = new Pendulum
            {
                Length = 4f,
                Angle = 1.0f,
                AngularVelocity = 20f,
                Damping = 0f,
                MaxAngle = 1.2f
            };

            for (int i = 0; i < 20; i++)
                p.Step(0.02f, gravity: 0f);

            Assert.LessOrEqual(p.Angle, 1.2f + 0.0001f);
            Assert.AreEqual(1.2f, p.Angle, 0.0001f);     // am Anschlag
            Assert.AreEqual(0f, p.AngularVelocity, 0.0001f); // dort gestoppt
        }

        [Test]
        public void Step_Damping_ReducesAngularSpeedMagnitude()
        {
            var p = new Pendulum { Length = 4f, Angle = 0f, AngularVelocity = 2f, Damping = 5f };

            p.Step(0.02f, gravity: 30f);

            // Am Boden (Angle 0) wirkt keine Gravitation, nur Dämpfung -> ω sinkt.
            Assert.Less(p.AngularVelocity, 2f);
            Assert.Greater(p.AngularVelocity, 0f);
        }
    }
}

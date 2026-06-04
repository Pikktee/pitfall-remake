using NUnit.Framework;
using Pitfall.Player;
using Pitfall.World;
using UnityEngine;

namespace Pitfall.Tests
{
    public class SwingStateTests
    {
        private sealed class FakeVine : IVine
        {
            public Vector2 PivotPosition { get; set; }
            public float Length { get; set; }

            public int AttachSwingerCount { get; private set; }
            public int ReleaseRopeCount { get; private set; }
            public float LastReleaseAngularVelocity { get; private set; }

            public void AttachSwinger(Transform swinger) => AttachSwingerCount++;
            public void ReleaseRope(float angularVelocity)
            {
                ReleaseRopeCount++;
                LastReleaseAngularVelocity = angularVelocity;
            }
        }

        private FakePlayerContext _ctx;
        private PlayerStateMachine _sm;

        [SetUp]
        public void SetUp()
        {
            var config = ScriptableObject.CreateInstance<PlayerMovementConfig>();
            _ctx = new FakePlayerContext
            {
                Config = config,
                Position = new Vector2(0f, 1f),
                Velocity = new Vector2(5f, 0f),
            };
            _sm = PlayerStateMachine.CreateDefault(_ctx);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_ctx.Config);
        }

        private FakeVine SetUpReachableVine()
        {
            var vine = new FakeVine { PivotPosition = new Vector2(0f, 6f), Length = 5f };
            _ctx.ActiveVine = vine;
            return vine;
        }

        [Test]
        public void Fall_To_Swing_WhenVineAvailable()
        {
            _sm.Start(PlayerStateId.Fall);
            SetUpReachableVine();

            _sm.Tick(0.016f);

            Assert.AreEqual(PlayerStateId.Swing, _sm.CurrentId);
        }

        [Test]
        public void Jump_To_Swing_WhenVineAvailable()
        {
            _sm.Start(PlayerStateId.Jump);
            SetUpReachableVine();

            _sm.Tick(0.016f);

            Assert.AreEqual(PlayerStateId.Swing, _sm.CurrentId);
        }

        [Test]
        public void Swing_Enter_MakesBodyKinematic_AndClearsJumpBuffer()
        {
            _sm.Start(PlayerStateId.Fall);
            SetUpReachableVine();
            _ctx.JumpBuffered = true; // gepufferter Sprung vom Heransprung

            _sm.Tick(0.016f); // Fall -> Swing (Enter)

            Assert.AreEqual(PlayerStateId.Swing, _sm.CurrentId);
            Assert.IsTrue(_ctx.IsKinematic);
            Assert.IsFalse(_ctx.JumpBuffered);
        }

        [Test]
        public void Swing_FixedTick_UpdatesPositionAlongArc()
        {
            _sm.Start(PlayerStateId.Fall);
            SetUpReachableVine();
            _sm.Tick(0.016f); // -> Swing

            _sm.FixedTick(0.02f);

            // Kinematisch positioniert; Startgeschwindigkeit nach rechts -> x wächst.
            Assert.AreEqual(_ctx.LastSetPosition, _ctx.Position);
            Assert.Greater(_ctx.Position.x, 0f);
        }

        [Test]
        public void Swing_Release_OnJump_RestoresDynamic_LaunchesAndStartsCooldown()
        {
            _sm.Start(PlayerStateId.Fall);
            SetUpReachableVine();
            _sm.Tick(0.016f); // -> Swing (Enter verwirft Buffer)

            _ctx.JumpBuffered = true; // neuer Sprungdruck = loslassen
            _sm.Tick(0.016f);

            Assert.AreEqual(PlayerStateId.Fall, _sm.CurrentId);
            Assert.IsFalse(_ctx.IsKinematic);
            Assert.AreEqual(1, _ctx.VineCooldownStartCount);
            Assert.Greater(_ctx.Velocity.magnitude, 0f); // Schwung übertragen
        }

        [Test]
        public void Swing_Grab_NoTeleport_StaysAtGrabPosition()
        {
            // Außermittig greifen (Abstand < Lianenlänge): kein Sprung ans Seilende.
            _ctx.Position = new Vector2(2f, 2f);
            _ctx.Velocity = Vector2.zero;
            _sm.Start(PlayerStateId.Fall);
            SetUpReachableVine(); // Pivot (0,6), Länge 5

            _sm.Tick(0.016f); // -> Swing (Enter)

            Assert.AreEqual(PlayerStateId.Swing, _sm.CurrentId);
            Assert.AreEqual(2f, _ctx.LastSetPosition.x, 0.01f);
            Assert.AreEqual(2f, _ctx.LastSetPosition.y, 0.01f);
        }

        [Test]
        public void Swing_ClimbUp_ShortensRope()
        {
            var vine = SetUpReachableVine(); // Pivot (0,6), Länge 5; Spieler (0,1) -> Abstand 5
            _sm.Start(PlayerStateId.Fall);
            _sm.Tick(0.016f); // -> Swing

            _ctx.ClimbInput = 1f; // hoch klettern -> Seil verkürzen
            _sm.FixedTick(0.02f);

            float dist = Vector2.Distance(_ctx.Position, vine.PivotPosition);
            Assert.Less(dist, 5f); // näher am Pivot als die Ausgangslänge
        }
    }
}

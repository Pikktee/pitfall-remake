using NUnit.Framework;
using Pitfall.Player;
using Pitfall.World;
using UnityEngine;

namespace Pitfall.Tests
{
    public class ClimbStateTests
    {
        private sealed class FakeLadder : ILadder
        {
            public float CenterX { get; set; }
            public float TopY { get; set; }
            public float BottomY { get; set; }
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
                IsGrounded = true,
            };
            _sm = PlayerStateMachine.CreateDefault(_ctx);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_ctx.Config);
        }

        private FakeLadder AttachLadder(float centerX = 2f, float topY = 5f, float bottomY = -5f)
        {
            var ladder = new FakeLadder { CenterX = centerX, TopY = topY, BottomY = bottomY };
            _ctx.ActiveLadder = ladder;
            return ladder;
        }

        [Test]
        public void Idle_To_Climb_WhenOnLadder_AndVerticalInput()
        {
            _sm.Start(PlayerStateId.Idle);
            AttachLadder();
            _ctx.ClimbInput = 1f;

            _sm.Tick(0.016f);

            Assert.AreEqual(PlayerStateId.Climb, _sm.CurrentId);
        }

        [Test]
        public void Run_To_Climb_WhenOnLadder_AndVerticalInput()
        {
            _sm.Start(PlayerStateId.Run);
            AttachLadder();
            _ctx.ClimbInput = -1f;

            _sm.Tick(0.016f);

            Assert.AreEqual(PlayerStateId.Climb, _sm.CurrentId);
        }

        [Test]
        public void Fall_To_Climb_WhenOnLadder_AndVerticalInput()
        {
            _sm.Start(PlayerStateId.Fall);
            _ctx.IsGrounded = false;
            AttachLadder();
            _ctx.ClimbInput = 1f;

            _sm.Tick(0.016f);

            Assert.AreEqual(PlayerStateId.Climb, _sm.CurrentId);
        }

        [Test]
        public void Climb_Enter_MakesKinematic_AndSnapsToCenterX()
        {
            _sm.Start(PlayerStateId.Idle);
            AttachLadder(centerX: 2f);
            _ctx.ClimbInput = 1f;

            _sm.Tick(0.016f); // -> Climb (Enter)

            Assert.AreEqual(PlayerStateId.Climb, _sm.CurrentId);
            Assert.IsTrue(_ctx.IsKinematic);
            Assert.AreEqual(2f, _ctx.Position.x, 1e-4f);   // auf Schachtmitte eingerastet
            Assert.AreEqual(1f, _ctx.Position.y, 1e-4f);   // y unverändert (im Bereich)
        }

        [Test]
        public void Climb_FixedTick_MovesVertically_AlongLadder()
        {
            _sm.Start(PlayerStateId.Idle);
            AttachLadder(centerX: 2f);
            _ctx.ClimbInput = 1f; // hoch
            _sm.Tick(0.016f);     // -> Climb

            _sm.FixedTick(0.02f);

            Assert.Greater(_ctx.Position.y, 1f);           // nach oben geklettert
            Assert.AreEqual(2f, _ctx.Position.x, 1e-4f);   // X bleibt auf der Schachtmitte
        }

        [Test]
        public void Climb_FixedTick_ClampsAtTop()
        {
            _sm.Start(PlayerStateId.Idle);
            AttachLadder(topY: 2f, bottomY: -5f);
            _ctx.Position = new Vector2(0f, 1.9f);
            _ctx.ClimbInput = 1f; // dauerhaft hoch
            _sm.Tick(0.016f);     // -> Climb

            for (int i = 0; i < 10; i++)
                _sm.FixedTick(0.02f);

            Assert.AreEqual(2f, _ctx.Position.y, 1e-3f);   // an der Oberkante begrenzt
        }

        [Test]
        public void Climb_Jump_RestoresDynamic_AndJumps()
        {
            _sm.Start(PlayerStateId.Idle);
            AttachLadder();
            _ctx.ClimbInput = 1f;
            _sm.Tick(0.016f); // -> Climb

            _ctx.JumpBuffered = true;
            _sm.Tick(0.016f);

            Assert.AreEqual(PlayerStateId.Jump, _sm.CurrentId);
            Assert.IsFalse(_ctx.IsKinematic);
            Assert.Greater(_ctx.Velocity.y, 0f);           // Absprung-Impuls
        }

        [Test]
        public void Climb_Dismount_ToFall_WhenLadderGone()
        {
            _sm.Start(PlayerStateId.Idle);
            AttachLadder();
            _ctx.ClimbInput = 1f;
            _sm.Tick(0.016f); // -> Climb

            _ctx.ActiveLadder = null; // Leiterzone verlassen
            _sm.Tick(0.016f);

            Assert.AreEqual(PlayerStateId.Fall, _sm.CurrentId);
            Assert.IsFalse(_ctx.IsKinematic);
        }

        [Test]
        public void Climb_StepOff_AtTop_WithHorizontalInput_DiagonalJump()
        {
            _sm.Start(PlayerStateId.Idle);
            AttachLadder(centerX: 0f, topY: 1f, bottomY: -5f);
            _ctx.Position = new Vector2(0f, 1f); // bereits an der Oberkante
            _ctx.ClimbInput = 1f;
            _sm.Tick(0.016f); // -> Climb (Enter rastet bei y=1=Top ein)

            _ctx.MoveInput = 1f; // oben seitlich heraus -> diagonaler Absprung
            _sm.Tick(0.016f);

            Assert.AreEqual(PlayerStateId.Jump, _sm.CurrentId);
            Assert.IsFalse(_ctx.IsKinematic);
            Assert.Greater(_ctx.Velocity.x, 0f); // horizontaler Schwung (diagonal)
            Assert.Greater(_ctx.Velocity.y, 0f); // Aufwärts-Impuls (JumpState)
        }

        [Test]
        public void Climb_StepOff_AtBottom_WithHorizontalInput_ToRun()
        {
            _sm.Start(PlayerStateId.Idle);
            AttachLadder(centerX: 0f, topY: 5f, bottomY: -1f);
            _ctx.Position = new Vector2(0f, -1f); // bereits an der Unterkante
            _ctx.ClimbInput = -1f;
            _sm.Tick(0.016f); // -> Climb (Enter rastet bei y=-1=Bottom ein)

            _ctx.MoveInput = 1f; // unten seitlich heraustreten
            _sm.Tick(0.016f);

            Assert.AreEqual(PlayerStateId.Run, _sm.CurrentId);
            Assert.IsFalse(_ctx.IsKinematic);
            Assert.Greater(_ctx.Velocity.x, 0f);
        }
    }
}

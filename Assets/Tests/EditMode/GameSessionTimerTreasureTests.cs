using NUnit.Framework;
using Pitfall.Core;

namespace Pitfall.Tests
{
    public class GameSessionTimerTreasureTests
    {
        [Test]
        public void Tick_Decrements_AndFiresTimeChanged()
        {
            var session = new GameSession(3, startingTime: 10f);
            float reported = -1f;
            session.TimeChanged += t => reported = t;

            session.Tick(1f);

            Assert.AreEqual(9f, session.TimeRemaining, 1e-4f);
            Assert.AreEqual(9f, reported, 1e-4f);
        }

        [Test]
        public void Tick_NoTimer_WhenStartingTimeZero()
        {
            var session = new GameSession(3); // kein Timer
            bool fired = false;
            session.TimeChanged += _ => fired = true;

            session.Tick(5f);

            Assert.AreEqual(0f, session.TimeRemaining);
            Assert.IsFalse(fired);
            Assert.IsFalse(session.IsGameOver);
        }

        [Test]
        public void Tick_ToZero_FiresTimeUp_AndGameOver()
        {
            var session = new GameSession(3, startingTime: 2f);
            bool timeUp = false;
            int gameOver = 0;
            session.TimeUp += () => timeUp = true;
            session.GameOver += () => gameOver++;

            session.Tick(2.5f);

            Assert.AreEqual(0f, session.TimeRemaining);
            Assert.IsTrue(timeUp);
            Assert.AreEqual(1, gameOver);
            Assert.IsTrue(session.IsGameOver);
            Assert.IsTrue(session.IsEnded);
        }

        [Test]
        public void Tick_AfterEnded_DoesNothing()
        {
            var session = new GameSession(3, startingTime: 1f);
            session.Tick(2f); // -> TimeUp
            int extra = 0;
            session.TimeChanged += _ => extra++;

            session.Tick(1f);

            Assert.AreEqual(0, extra);
        }

        [Test]
        public void CollectTreasure_AddsScore_Increments_AndFiresEvent()
        {
            var session = new GameSession(3, totalTreasures: 3);
            int collected = -1, total = -1;
            session.TreasuresChanged += (c, t) => { collected = c; total = t; };

            session.CollectTreasure(500);

            Assert.AreEqual(500, session.Score);
            Assert.AreEqual(1, session.TreasuresCollected);
            Assert.AreEqual(1, collected);
            Assert.AreEqual(3, total);
            Assert.IsFalse(session.IsWon);
        }

        [Test]
        public void CollectTreasure_All_FiresWon_AndSetsIsWon()
        {
            var session = new GameSession(3, totalTreasures: 2);
            int won = 0;
            session.Won += () => won++;

            session.CollectTreasure(100);
            session.CollectTreasure(100);

            Assert.IsTrue(session.IsWon);
            Assert.IsTrue(session.IsEnded);
            Assert.AreEqual(1, won);
            Assert.AreEqual(200, session.Score);
        }

        [Test]
        public void CollectTreasure_AfterEnded_Ignored()
        {
            var session = new GameSession(3, totalTreasures: 1);
            session.CollectTreasure(100); // -> Won
            int scoreAfterWin = session.Score;

            session.CollectTreasure(100); // ignoriert (Runde beendet)

            Assert.AreEqual(scoreAfterWin, session.Score);
            Assert.AreEqual(1, session.TreasuresCollected);
        }

        [Test]
        public void Reset_RestoresTimer_TreasuresAndEndFlags()
        {
            var session = new GameSession(3, startingTime: 5f, totalTreasures: 2);
            session.CollectTreasure(100);
            session.Tick(6f); // -> TimeUp/GameOver

            session.Reset();

            Assert.AreEqual(5f, session.TimeRemaining, 1e-4f);
            Assert.AreEqual(0, session.TreasuresCollected);
            Assert.IsFalse(session.IsWon);
            Assert.IsFalse(session.IsGameOver);
            Assert.IsFalse(session.IsEnded);
        }

        [Test]
        public void ReachGoal_Wins_AndFiresWon()
        {
            var session = new GameSession(3, totalTreasures: 5); // nicht alle Schätze nötig
            int won = 0;
            session.Won += () => won++;

            session.ReachGoal();

            Assert.IsTrue(session.IsWon);
            Assert.IsTrue(session.IsEnded);
            Assert.AreEqual(1, won);
        }

        [Test]
        public void ReachGoal_AfterEnded_Ignored()
        {
            var session = new GameSession(1);
            session.LoseLife(); // -> Game Over
            int won = 0;
            session.Won += () => won++;

            session.ReachGoal();

            Assert.IsFalse(session.IsWon);
            Assert.AreEqual(0, won);
        }
    }
}

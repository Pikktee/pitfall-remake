using NUnit.Framework;
using Pitfall.Core;

namespace Pitfall.Tests
{
    public class GameSessionPowerUpTests
    {
        [Test]
        public void AddLife_IncreasesLives_AndFiresLivesChanged()
        {
            var session = new GameSession(3);
            int reported = -1;
            session.LivesChanged += l => reported = l;

            session.AddLife();

            Assert.AreEqual(4, session.Lives);
            Assert.AreEqual(4, reported);
        }

        [Test]
        public void AddLife_MultipleAndAfterLoss()
        {
            var session = new GameSession(3);
            session.LoseLife(); // 2
            session.AddLife(2);  // 4

            Assert.AreEqual(4, session.Lives);
        }

        [Test]
        public void AddLife_NonPositive_Ignored()
        {
            var session = new GameSession(3);
            int fired = 0;
            session.LivesChanged += _ => fired++;

            session.AddLife(0);
            session.AddLife(-2);

            Assert.AreEqual(3, session.Lives);
            Assert.AreEqual(0, fired);
        }

        [Test]
        public void AddLife_AfterGameOver_Ignored()
        {
            var session = new GameSession(1);
            session.LoseLife(); // -> Game Over

            session.AddLife(3);

            Assert.AreEqual(0, session.Lives);
            Assert.IsTrue(session.IsGameOver);
        }

        [Test]
        public void WinOnAllTreasures_False_CollectingAll_DoesNotWin()
        {
            var session = new GameSession(3, totalTreasures: 2) { WinOnAllTreasures = false };
            int won = 0;
            session.Won += () => won++;

            session.CollectTreasure(100);
            session.CollectTreasure(100);

            Assert.IsFalse(session.IsWon);
            Assert.AreEqual(0, won);
            Assert.AreEqual(200, session.Score, "Punkte werden trotzdem gutgeschrieben.");
            Assert.AreEqual(2, session.TreasuresCollected);
        }

        [Test]
        public void WinOnAllTreasures_False_ReachGoal_StillWins()
        {
            var session = new GameSession(3, totalTreasures: 2) { WinOnAllTreasures = false };
            int won = 0;
            session.Won += () => won++;

            session.CollectTreasure(100);
            session.ReachGoal();

            Assert.IsTrue(session.IsWon);
            Assert.AreEqual(1, won);
        }
    }
}

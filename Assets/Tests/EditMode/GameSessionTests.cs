using NUnit.Framework;
using Pitfall.Core;

namespace Pitfall.Tests
{
    public class GameSessionTests
    {
        [Test]
        public void StartsWithGivenLives_AndNotGameOver()
        {
            var session = new GameSession(3);
            Assert.AreEqual(3, session.Lives);
            Assert.IsFalse(session.IsGameOver);
        }

        [Test]
        public void LoseLife_Decrements_AndFiresEvent()
        {
            var session = new GameSession(3);
            int reported = -1;
            session.LivesChanged += lives => reported = lives;

            bool gameOver = session.LoseLife();

            Assert.AreEqual(2, session.Lives);
            Assert.AreEqual(2, reported);
            Assert.IsFalse(gameOver);
        }

        [Test]
        public void LoseLife_ReturnsTrue_AndFiresGameOver_OnLastLife()
        {
            var session = new GameSession(1);
            bool gameOverEvent = false;
            session.GameOver += () => gameOverEvent = true;

            bool gameOver = session.LoseLife();

            Assert.AreEqual(0, session.Lives);
            Assert.IsTrue(gameOver);
            Assert.IsTrue(session.IsGameOver);
            Assert.IsTrue(gameOverEvent);
        }

        [Test]
        public void GameOver_FiresOnlyOnce_EvenWithExtraLoseLife()
        {
            var session = new GameSession(1);
            int gameOverCount = 0;
            session.GameOver += () => gameOverCount++;

            session.LoseLife(); // -> Game Over
            session.LoseLife(); // bereits 0, kein erneutes Event

            Assert.AreEqual(1, gameOverCount);
        }

        [Test]
        public void Reset_RestoresLives_AndScore()
        {
            var session = new GameSession(3);
            session.AddScore(500);
            session.LoseLife();
            session.LoseLife();

            session.Reset();

            Assert.AreEqual(3, session.Lives);
            Assert.AreEqual(0, session.Score);
            Assert.IsFalse(session.IsGameOver);
        }

        [Test]
        public void AddScore_Accumulates_AndFiresEvent()
        {
            var session = new GameSession(3);
            int reported = 0;
            session.ScoreChanged += score => reported = score;

            session.AddScore(100);
            session.AddScore(50);

            Assert.AreEqual(150, session.Score);
            Assert.AreEqual(150, reported);
        }
    }
}

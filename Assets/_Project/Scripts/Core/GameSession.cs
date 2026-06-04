using System;

namespace Pitfall.Core
{
    /// <summary>
    /// Reiner Spielzustand (Leben, Punkte, Game-Over) ohne Unity-Abhängigkeit –
    /// dadurch in EditMode-Tests vollständig prüfbar. Die Szene-Orchestrierung
    /// (Respawn etc.) übernimmt der <see cref="GameManager"/>.
    /// </summary>
    public class GameSession
    {
        public int StartingLives { get; }
        public int Lives { get; private set; }
        public int Score { get; private set; }
        public bool IsGameOver => Lives <= 0;

        /// <summary>Feuert mit der neuen Anzahl Leben.</summary>
        public event Action<int> LivesChanged;
        /// <summary>Feuert mit dem neuen Punktestand.</summary>
        public event Action<int> ScoreChanged;
        /// <summary>Feuert einmalig, sobald das letzte Leben verbraucht ist.</summary>
        public event Action GameOver;

        public GameSession(int startingLives)
        {
            StartingLives = startingLives;
            Lives = startingLives;
        }

        /// <summary>Zieht ein Leben ab. Liefert true, wenn dadurch Game-Over eintritt.</summary>
        public bool LoseLife()
        {
            if (Lives <= 0)
                return true;

            Lives--;
            LivesChanged?.Invoke(Lives);

            if (Lives <= 0)
            {
                GameOver?.Invoke();
                return true;
            }
            return false;
        }

        public void AddScore(int points)
        {
            if (points == 0)
                return;
            Score += points;
            ScoreChanged?.Invoke(Score);
        }

        /// <summary>Setzt Leben und Punkte auf den Startwert zurück (neue Runde).</summary>
        public void Reset()
        {
            Lives = StartingLives;
            Score = 0;
            LivesChanged?.Invoke(Lives);
            ScoreChanged?.Invoke(Score);
        }
    }
}

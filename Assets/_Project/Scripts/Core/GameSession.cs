using System;

namespace Pitfall.Core
{
    /// <summary>
    /// Reiner Spielzustand (Leben, Punkte, Countdown-Timer, gesammelte Schätze,
    /// Game-Over/Win) ohne Unity-Abhängigkeit – dadurch in EditMode-Tests
    /// vollständig prüfbar. Die Szene-Orchestrierung (Respawn, Timer ticken,
    /// HUD) übernimmt der <see cref="GameManager"/>.
    /// </summary>
    public class GameSession
    {
        public int StartingLives { get; }
        public int Lives { get; private set; }
        public int Score { get; private set; }

        /// <summary>Startzeit in Sekunden (0 = kein Timer).</summary>
        public float StartingTime { get; }
        public float TimeRemaining { get; private set; }

        public int TotalTreasures { get; }
        public int TreasuresCollected { get; private set; }

        /// <summary>
        /// Wenn true (Standard), gewinnt das Einsammeln ALLER Schätze die Runde
        /// (Playground-Verhalten M5/M6). Bei echten Levels mit Levelziel auf false
        /// setzen – dann sind Schätze nur Bonus-Punkte und das Ziel entscheidet.
        /// </summary>
        public bool WinOnAllTreasures { get; set; } = true;

        public bool IsWon { get; private set; }
        public bool IsGameOver => Lives <= 0 || _timeUp;
        /// <summary>True, sobald die Runde entschieden ist (gewonnen oder verloren).</summary>
        public bool IsEnded => IsWon || IsGameOver;

        private bool _timeUp;
        private bool _gameOverFired;

        /// <summary>Feuert mit der neuen Anzahl Leben.</summary>
        public event Action<int> LivesChanged;
        /// <summary>Feuert mit dem neuen Punktestand.</summary>
        public event Action<int> ScoreChanged;
        /// <summary>Feuert mit der verbleibenden Zeit (Sekunden).</summary>
        public event Action<float> TimeChanged;
        /// <summary>Feuert einmalig, wenn die Zeit abläuft.</summary>
        public event Action TimeUp;
        /// <summary>Feuert mit (gesammelt, gesamt).</summary>
        public event Action<int, int> TreasuresChanged;
        /// <summary>Feuert einmalig, sobald das letzte Leben verbraucht ist oder die Zeit abläuft.</summary>
        public event Action GameOver;
        /// <summary>Feuert einmalig, sobald alle Schätze gesammelt sind.</summary>
        public event Action Won;

        public GameSession(int startingLives, float startingTime = 0f, int totalTreasures = 0)
        {
            StartingLives = startingLives;
            Lives = startingLives;
            StartingTime = startingTime;
            TimeRemaining = startingTime;
            TotalTreasures = totalTreasures;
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
                FireGameOver();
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

        /// <summary>
        /// Schreibt Extra-Leben gut (Power-Up). Nur während die Runde läuft; eine
        /// bereits entschiedene Runde lässt sich nicht "auffüllen".
        /// </summary>
        public void AddLife(int amount = 1)
        {
            if (IsEnded || amount <= 0)
                return;
            Lives += amount;
            LivesChanged?.Invoke(Lives);
        }

        /// <summary>Sammelt einen Schatz: Punkte gutschreiben, Zähler erhöhen, ggf. Win auslösen.</summary>
        public void CollectTreasure(int points)
        {
            if (IsEnded)
                return;

            AddScore(points);
            TreasuresCollected++;
            TreasuresChanged?.Invoke(TreasuresCollected, TotalTreasures);

            if (WinOnAllTreasures && TotalTreasures > 0 && TreasuresCollected >= TotalTreasures)
            {
                IsWon = true;
                Won?.Invoke();
            }
        }

        /// <summary>Levelziel erreicht: gewinnt die Runde (unabhängig von den Schätzen).</summary>
        public void ReachGoal()
        {
            if (IsEnded)
                return;
            IsWon = true;
            Won?.Invoke();
        }

        /// <summary>Lässt den Countdown um dt laufen. Bei 0 endet die Runde (Game-Over).</summary>
        public void Tick(float dt)
        {
            if (IsEnded || StartingTime <= 0f)
                return;

            TimeRemaining -= dt;
            if (TimeRemaining <= 0f)
            {
                TimeRemaining = 0f;
                _timeUp = true;
                TimeChanged?.Invoke(0f);
                TimeUp?.Invoke();
                FireGameOver();
            }
            else
            {
                TimeChanged?.Invoke(TimeRemaining);
            }
        }

        /// <summary>Setzt den Zustand auf die Startwerte zurück (neue Runde).</summary>
        public void Reset()
        {
            Lives = StartingLives;
            Score = 0;
            TimeRemaining = StartingTime;
            TreasuresCollected = 0;
            _timeUp = false;
            _gameOverFired = false;
            IsWon = false;

            LivesChanged?.Invoke(Lives);
            ScoreChanged?.Invoke(Score);
            TimeChanged?.Invoke(TimeRemaining);
            TreasuresChanged?.Invoke(TreasuresCollected, TotalTreasures);
        }

        private void FireGameOver()
        {
            if (_gameOverFired)
                return;
            _gameOverFired = true;
            GameOver?.Invoke();
        }
    }
}

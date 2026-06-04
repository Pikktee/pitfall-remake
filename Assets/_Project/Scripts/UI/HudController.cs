using Pitfall.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Pitfall.UI
{
    /// <summary>
    /// Dünner View-Adapter: spiegelt den <see cref="GameSession"/>-Zustand ins HUD
    /// (Leben, Score, Countdown, Schätze) und blendet Game-Over- bzw. Win-Panel ein.
    /// Enthält keine Spiellogik – die liegt testbar in <see cref="GameSession"/>.
    /// </summary>
    public class HudController : MonoBehaviour
    {
        [SerializeField] private GameManager gameManager;
        [SerializeField] private Text livesText;
        [SerializeField] private Text scoreText;
        [SerializeField] private Text timeText;
        [SerializeField] private Text treasuresText;
        [SerializeField] private Text levelText;
        [SerializeField] private Text winScoreText;
        [SerializeField] private GameObject gameOverPanel;
        [SerializeField] private GameObject winPanel;

        private GameSession _session;

        private void Start()
        {
            // Level-Nummer (aus dem Szenennamen abgeleitet) – statisch, kein Event nötig.
            if (levelText != null)
            {
                int n = SceneNavigator.CurrentLevelNumber();
                levelText.text = n > 0 ? $"Level {n}/{SceneNavigator.LevelCount}" : string.Empty;
                levelText.gameObject.SetActive(n > 0);
            }

            _session = gameManager != null ? gameManager.Session : null;
            if (_session == null)
                return;

            _session.LivesChanged += UpdateLives;
            _session.ScoreChanged += UpdateScore;
            _session.TimeChanged += UpdateTime;
            _session.TreasuresChanged += UpdateTreasures;
            _session.GameOver += ShowGameOver;
            _session.Won += ShowWin;

            // Initialwerte spiegeln.
            UpdateLives(_session.Lives);
            UpdateScore(_session.Score);
            UpdateTime(_session.TimeRemaining);
            UpdateTreasures(_session.TreasuresCollected, _session.TotalTreasures);
            if (gameOverPanel != null) gameOverPanel.SetActive(false);
            if (winPanel != null) winPanel.SetActive(false);
            if (timeText != null) timeText.gameObject.SetActive(_session.StartingTime > 0f);
        }

        private void OnDestroy()
        {
            if (_session == null)
                return;
            _session.LivesChanged -= UpdateLives;
            _session.ScoreChanged -= UpdateScore;
            _session.TimeChanged -= UpdateTime;
            _session.TreasuresChanged -= UpdateTreasures;
            _session.GameOver -= ShowGameOver;
            _session.Won -= ShowWin;
        }

        private void UpdateLives(int lives)
        {
            if (livesText != null) livesText.text = $"Leben: {lives}";
        }

        private void UpdateScore(int score)
        {
            if (scoreText != null) scoreText.text = $"Score: {score}";
        }

        private void UpdateTreasures(int collected, int total)
        {
            if (treasuresText != null) treasuresText.text = $"Schätze: {collected}/{total}";
        }

        private void UpdateTime(float seconds)
        {
            if (timeText == null) return;
            int total = Mathf.CeilToInt(seconds);
            timeText.text = $"Zeit: {total / 60:0}:{total % 60:00}";
        }

        private void ShowGameOver()
        {
            if (gameOverPanel != null) gameOverPanel.SetActive(true);
        }

        private void ShowWin()
        {
            if (winScoreText != null && _session != null)
            {
                int t = _session.TreasuresCollected, total = _session.TotalTreasures;
                winScoreText.text = total > 0
                    ? $"Punkte: {_session.Score}   ·   Schätze: {t}/{total}"
                    : $"Punkte: {_session.Score}";
            }
            if (winPanel != null) winPanel.SetActive(true);
        }
    }
}

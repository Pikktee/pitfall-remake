using System.Collections;
using Pitfall.Player;
using UnityEngine;

namespace Pitfall.Core
{
    /// <summary>
    /// Verbindet den reinen <see cref="GameSession"/>-Zustand mit der Szene:
    /// reagiert auf den Spielertod mit Leben-Abzug und Respawn bzw. Game-Over.
    /// Das HUD (Anzeige von Leben/Score) folgt in einem späteren Meilenstein und
    /// hängt sich an die <see cref="GameSession"/>-Events.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private PlayerHealth playerHealth;
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private int startingLives = 3;
        [SerializeField] private float respawnDelay = 1f;

        private GameSession _session;
        public GameSession Session => _session;

        private void Awake()
        {
            _session = new GameSession(startingLives);
            _session.LivesChanged += lives => Debug.Log($"[GameManager] Leben: {lives}");
            _session.GameOver += () => Debug.Log("[GameManager] Game Over – neue Runde.");
        }

        private void OnEnable()
        {
            if (playerHealth != null)
                playerHealth.Died += HandlePlayerDied;
        }

        private void OnDisable()
        {
            if (playerHealth != null)
                playerHealth.Died -= HandlePlayerDied;
        }

        private void HandlePlayerDied()
        {
            bool gameOver = _session.LoseLife();
            StartCoroutine(RespawnAfterDelay(gameOver));
        }

        private IEnumerator RespawnAfterDelay(bool gameOver)
        {
            yield return new WaitForSeconds(respawnDelay);

            if (gameOver)
                _session.Reset();

            Vector3 target = spawnPoint != null ? spawnPoint.position : Vector3.zero;
            player.Respawn(target);
        }
    }
}

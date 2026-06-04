using System.Collections;
using Pitfall.Collectibles;
using Pitfall.Player;
using Pitfall.Visual;
using Pitfall.World;
using UnityEngine;

namespace Pitfall.Core
{
    /// <summary>
    /// Verbindet den reinen <see cref="GameSession"/>-Zustand mit der Szene:
    /// reagiert auf den Spielertod mit Leben-Abzug und Respawn, lässt den
    /// Countdown-Timer laufen, bucht eingesammelte Schätze und hält die Runde bei
    /// Game-Over/Win an. Das HUD hängt sich an die <see cref="GameSession"/>-Events.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private PlayerHealth playerHealth;
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private int startingLives = 3;
        [SerializeField] private float respawnDelay = 1f;
        [Tooltip("Startzeit des Countdowns in Sekunden (0 = kein Timer).")]
        [SerializeField] private float startingTime = 0f;
        [Tooltip("Bei Game-Over/Win die Zeit anhalten (HUD zeigt Panel) statt Endlos-Reset.")]
        [SerializeField] private bool haltOnEnd = false;

        private GameSession _session;
        public GameSession Session => _session;

        private void Awake()
        {
            Time.timeScale = 1f; // evtl. hängengebliebenen Halt-Freeze zurücksetzen

            var treasures = FindObjectsByType<Treasure>(FindObjectsSortMode.None);
            _session = new GameSession(startingLives, startingTime, treasures.Length);

            foreach (var treasure in treasures)
                treasure.Collected += OnTreasureCollected;

            foreach (var life in FindObjectsByType<ExtraLife>(FindObjectsSortMode.None))
                life.Collected += OnExtraLifeCollected;

            var exits = FindObjectsByType<LevelExit>(FindObjectsSortMode.None);
            // Echtes Level mit Ziel: Schätze sind nur Bonus, das Ziel entscheidet
            // (sonst würde der letzte eingesammelte Schatz das Level vorzeitig beenden).
            if (exits.Length > 0)
                _session.WinOnAllTreasures = false;
            foreach (var exit in exits)
                exit.Reached += () => _session.ReachGoal();

            _session.LivesChanged += lives => Debug.Log($"[GameManager] Leben: {lives}");
            _session.GameOver += HandleGameOver;
            _session.Won += HandleWon;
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

        private void Update()
        {
            _session.Tick(Time.deltaTime);
        }

        private void OnTreasureCollected(Treasure treasure)
        {
            _session.CollectTreasure(treasure.Points);
        }

        private void OnExtraLifeCollected(ExtraLife life)
        {
            _session.AddLife(life.Lives);
            _session.AddScore(life.Points);
        }

        private void HandlePlayerDied()
        {
            bool gameOver = _session.LoseLife();
            if (gameOver)
                return; // Ende übernimmt das GameOver-Event (Halt bzw. Reset-Loop).

            StartCoroutine(RespawnAfterDelay(reset: false));
        }

        private void HandleGameOver()
        {
            if (haltOnEnd)
                Halt();
            else
                StartCoroutine(RespawnAfterDelay(reset: true)); // alter Endlos-Loop (M2–M4)
        }

        private void HandleWon()
        {
            Debug.Log("[GameManager] Gewonnen – Levelende erreicht!");
            CelebrateWin();
            Halt();
        }

        /// <summary>Levelende-Feier: Konfetti + freudiger Jubelsprung des Spielers
        /// (beide laufen in Echtzeit weiter, obwohl die Runde gleich eingefroren wird).</summary>
        private void CelebrateWin()
        {
            if (player != null)
            {
                var anim = player.GetComponentInChildren<PlayerAnimator>();
                if (anim != null)
                    anim.Celebrate();
            }

            var confetti = FindFirstObjectByType<Confetti>();
            if (confetti != null)
            {
                Vector3 origin = player != null ? player.transform.position : Vector3.zero;
                confetti.Play(origin + Vector3.up * 0.5f);
            }
        }

        /// <summary>Friert die Runde ein (Game-Over/Win-Bildschirm).</summary>
        private void Halt()
        {
            Time.timeScale = 0f;
        }

        private IEnumerator RespawnAfterDelay(bool reset)
        {
            yield return new WaitForSeconds(respawnDelay);

            if (reset)
                _session.Reset();

            Vector3 target = spawnPoint != null ? spawnPoint.position : Vector3.zero;
            player.Respawn(target);
        }
    }
}

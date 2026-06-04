using Pitfall.Core;
using Pitfall.Player;
using UnityEngine;

namespace Pitfall.Audio
{
    /// <summary>
    /// Dünner Audio-Adapter: spielt Level-Musik (Loop) und koppelt Soundeffekte an
    /// bestehende Spiel-Events – die State-Machine (<see cref="PlayerStateId.Jump"/>/
    /// <see cref="PlayerStateId.Swing"/>/<see cref="PlayerStateId.Dead"/>) und die
    /// <see cref="GameSession"/> (Schatz gesammelt / Win / Game-Over). Keine
    /// Spiellogik. SFX laufen über <c>PlayOneShot</c> auch bei <c>timeScale 0</c>
    /// (Win-/Game-Over-Stinger).
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private PlayerController player;
        [SerializeField] private GameManager gameManager;

        [Header("Clips")]
        [SerializeField] private AudioClip music;
        [SerializeField] private AudioClip jump;
        [SerializeField] private AudioClip collect;
        [SerializeField] private AudioClip death;
        [SerializeField] private AudioClip swing;
        [SerializeField] private AudioClip win;
        [SerializeField] private AudioClip gameOver;
        [SerializeField] private AudioClip extraLife;
        [SerializeField] private AudioClip land;

        private GameSession _session;
        private int _lastTreasures;
        private int _lastLives;

        private void Start()
        {
            if (musicSource != null && music != null)
            {
                musicSource.clip = music;
                musicSource.loop = true;
                musicSource.Play();
            }

            if (player != null && player.Machine != null)
                player.Machine.StateChanged += OnStateChanged;

            _session = gameManager != null ? gameManager.Session : null;
            if (_session != null)
            {
                _lastTreasures = _session.TreasuresCollected;
                _lastLives = _session.Lives;
                _session.TreasuresChanged += OnTreasuresChanged;
                _session.LivesChanged += OnLivesChanged;
                _session.Won += OnWon;
                _session.GameOver += OnGameOver;
            }
        }

        private void OnDestroy()
        {
            if (player != null && player.Machine != null)
                player.Machine.StateChanged -= OnStateChanged;
            if (_session != null)
            {
                _session.TreasuresChanged -= OnTreasuresChanged;
                _session.LivesChanged -= OnLivesChanged;
                _session.Won -= OnWon;
                _session.GameOver -= OnGameOver;
            }
        }

        private void OnStateChanged(PlayerStateId from, PlayerStateId to)
        {
            switch (to)
            {
                case PlayerStateId.Jump: Play(jump); break;
                case PlayerStateId.Swing: Play(swing); break;
                case PlayerStateId.Dead: Play(death); break;
                case PlayerStateId.Idle:
                case PlayerStateId.Run:
                    if (from == PlayerStateId.Fall) Play(land); // sanfter Aufprall beim Landen
                    break;
            }
        }

        private void OnTreasuresChanged(int collected, int total)
        {
            if (collected > _lastTreasures)
                Play(collect);
            _lastTreasures = collected;
        }

        private void OnLivesChanged(int lives)
        {
            if (lives > _lastLives)
                Play(extraLife); // Extra-Leben eingesammelt
            _lastLives = lives;
        }

        private void OnWon() => Play(win);
        private void OnGameOver() => Play(gameOver);

        private void Play(AudioClip clip)
        {
            if (sfxSource != null && clip != null)
                sfxSource.PlayOneShot(clip);
        }

#if UNITY_EDITOR
        /// <summary>
        /// Nur für Editor-Setup: alle Referenzen per direkter Feldzuweisung setzen.
        /// Asset-Referenzen (Clips) gingen über SerializedObject beim SaveScene im
        /// Batch-Modus verloren (fileID 0). Muss public sein (separate Assembly).
        /// </summary>
        public void EditorSetup(AudioSource musicSrc, AudioSource sfxSrc,
            PlayerController playerController, GameManager gm,
            AudioClip musicClip, AudioClip jumpClip, AudioClip collectClip, AudioClip deathClip,
            AudioClip swingClip, AudioClip winClip, AudioClip gameOverClip, AudioClip extraLifeClip,
            AudioClip landClip)
        {
            musicSource = musicSrc;
            sfxSource = sfxSrc;
            player = playerController;
            gameManager = gm;
            music = musicClip;
            jump = jumpClip;
            collect = collectClip;
            death = deathClip;
            swing = swingClip;
            win = winClip;
            gameOver = gameOverClip;
            extraLife = extraLifeClip;
            land = landClip;
        }
#endif
    }
}

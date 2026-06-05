using UnityEngine;

namespace Pitfall.Visual
{
    /// <summary>
    /// Dünner Adapter: spielt eine Sprite-Frame-Serie auf einem <see cref="SpriteRenderer"/>
    /// ab und liest den Frame-Index aus der reinen <see cref="FrameSequence"/>-Logik.
    /// Loop oder Ping-Pong, optional in Echtzeit (<c>unscaledTime</c>, vgl. <c>Confetti</c>).
    /// <see cref="Play"/>/<see cref="Stop"/> erlauben externe Steuerung – z. B. von
    /// <c>Fire</c>: lodernde Phase = Animation an, Glut-Phase = Ruhe-Sprite.
    ///
    /// Alle Zugriffe holen den Renderer faul nach, damit Aufrufe vor dem eigenen
    /// <see cref="Awake"/> (unbestimmte Reihenfolge zwischen GameObjects) sicher sind.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class SpriteFrameAnimator : MonoBehaviour
    {
        [SerializeField] private Sprite[] frames;
        [Tooltip("Optional: bei Stop(showRest:true) gezeigter Ruhe-Sprite (z. B. Glut).")]
        [SerializeField] private Sprite restSprite;
        [SerializeField] private float fps = 10f;
        [SerializeField] private bool pingPong = false;
        [SerializeField] private bool playOnAwake = true;
        [Tooltip("Läuft unabhängig von Time.timeScale (auch bei eingefrorener Runde).")]
        [SerializeField] private bool useUnscaledTime = false;

        private SpriteRenderer _sr;
        private float _startTime;
        private bool _playing;

        private float Now => useUnscaledTime ? Time.unscaledTime : Time.time;
        private int FrameCount => frames != null ? frames.Length : 0;

        private void Awake()
        {
            EnsureRenderer();
            if (playOnAwake)
                Play();
        }

        /// <summary>Startet die Animation ab dem aktuellen Zeitpunkt (neu).</summary>
        public void Play()
        {
            _startTime = Now;
            _playing = true;
        }

        /// <summary>Hält die Animation an; zeigt optional den Ruhe-Sprite (z. B. Glut).</summary>
        public void Stop(bool showRest = false)
        {
            _playing = false;
            if (showRest && restSprite != null)
            {
                EnsureRenderer();
                if (_sr != null)
                    _sr.sprite = restSprite;
            }
        }

        private void Update()
        {
            if (!_playing || FrameCount == 0)
                return;
            int i = FrameSequence.IndexAt(Now - _startTime, fps, FrameCount, pingPong);
            ShowFrame(i);
        }

        private void ShowFrame(int i)
        {
            EnsureRenderer();
            if (FrameCount == 0 || _sr == null)
                return;
            i = Mathf.Clamp(i, 0, frames.Length - 1);
            if (frames[i] != null)
                _sr.sprite = frames[i];
        }

        private void EnsureRenderer()
        {
            if (_sr == null)
                _sr = GetComponent<SpriteRenderer>();
        }

#if UNITY_EDITOR
        /// <summary>
        /// Editor-Setup mit <b>direkter</b> Feldzuweisung der Sprite-Frames. Asset-Referenzen,
        /// die im Batch-Mode über SerializedObject gesetzt werden, gehen beim SaveScene
        /// verloren (fileID 0) – daher diese public Methode (vgl. CLAUDE.md-Fallstrick).
        /// </summary>
        public void EditorConfigure(Sprite[] frameArray, Sprite rest, float framesPerSecond,
            bool ping, bool unscaled, bool autoPlay)
        {
            frames = frameArray;
            restSprite = rest;
            fps = framesPerSecond;
            pingPong = ping;
            useUnscaledTime = unscaled;
            playOnAwake = autoPlay;
        }
#endif
    }
}

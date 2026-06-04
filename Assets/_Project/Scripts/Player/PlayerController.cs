using Pitfall.InputControls;
using Pitfall.World;
using UnityEngine;

namespace Pitfall.Player
{
    /// <summary>
    /// Verbindet Eingabe, Physik und State-Maschine. Liest Input über den
    /// generierten <see cref="GameInput"/>-Wrapper, ermittelt Bodenkontakt und
    /// treibt die <see cref="PlayerStateMachine"/> an. Die eigentliche
    /// Bewegungs-/Übergangslogik liegt in den States.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerController : MonoBehaviour, IPlayerContext
    {
        [Header("Konfiguration")]
        [SerializeField] private PlayerMovementConfig config;

        [Header("Boden-Check")]
        [SerializeField] private Transform groundCheck;
        [SerializeField] private float groundCheckRadius = 0.15f;
        [Tooltip("Box-Größe für den Bodencheck. Breiter als die Kapsel = vergebendere Kanten (man fällt nicht schon, wenn nur die Fußspitze noch über der Kante steht).")]
        [SerializeField] private Vector2 groundCheckSize = new Vector2(0.74f, 0.22f);
        [SerializeField] private LayerMask groundLayer = ~0;

        private Rigidbody2D _rb;
        private GameInput _input;
        private PlayerStateMachine _machine;
        private PlayerHealth _health;

        private float _moveInput;
        private float _climbInput;
        private bool _jumpHeld;
        private float _jumpBufferCounter;
        private float _timeSinceGrounded;
        private bool _isGrounded;
        private int _facing = 1;

        private IVine _overlappingVine;
        private float _vineCooldown;
        private ILadder _overlappingLadder;

        public PlayerStateMachine Machine => _machine;

        // ---- IPlayerContext ----
        public PlayerMovementConfig Config => config;
        public Transform PlayerTransform => transform;
        public Vector2 Position => transform.position;
        public Vector2 Velocity => _rb.linearVelocity;
        public bool IsGrounded => _isGrounded;
        public float MoveInput => _moveInput;
        public float ClimbInput => _climbInput;
        public bool JumpBuffered => _jumpBufferCounter > 0f;
        public bool JumpHeld => _jumpHeld;
        public float TimeSinceGrounded => _timeSinceGrounded;
        public IVine ActiveVine => _vineCooldown > 0f ? null : _overlappingVine;
        public ILadder ActiveLadder => _overlappingLadder;
        public void ConsumeJumpBuffer() => _jumpBufferCounter = 0f;
        public void SetVelocity(Vector2 velocity) => _rb.linearVelocity = velocity;
        public void SetVelocityX(float x) => _rb.linearVelocity = new Vector2(x, _rb.linearVelocity.y);
        public void SetVelocityY(float y) => _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, y);
        // MovePosition (statt _rb.position) -> kinematische Bewegung wird interpoliert,
        // sonst ruckelt der Spieler beim Schwingen im Physik-Takt.
        public void SetPosition(Vector2 position) => _rb.MovePosition(position);
        public void StartVineCooldown() => _vineCooldown = config.vineRegrabCooldown;

        public void SetBodyKinematic(bool kinematic)
        {
            _rb.bodyType = kinematic ? RigidbodyType2D.Kinematic : RigidbodyType2D.Dynamic;
        }

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _rb.freezeRotation = true;
            _rb.gravityScale = config != null ? config.baseGravityScale : 1f;

            _input = new GameInput();
            // Im „Steuerung"-Screen gespeicherte Umbelegungen anwenden.
            InputRebinding.ApplyOverrides(_input.asset);
            _machine = PlayerStateMachine.CreateDefault(this);
            _health = GetComponent<PlayerHealth>();
        }

        private void OnEnable()
        {
            _input?.Player.Enable();
            if (_health != null)
                _health.Died += HandleDied;
        }

        private void OnDisable()
        {
            _input?.Player.Disable();
            if (_health != null)
                _health.Died -= HandleDied;
        }

        private void OnDestroy() => _input?.Dispose();

        private void HandleDied()
        {
            _machine.Change(PlayerStateId.Dead);
        }

        /// <summary>Versetzt den Spieler zurück an die angegebene Position und macht ihn wieder spielbar.</summary>
        public void Respawn(Vector3 position)
        {
            // WICHTIG: Stirbt der Spieler an einer Liane/Leiter, ist der Körper
            // kinematisch (Swing/Climb schalten ihn um). Ohne Rücksetzen bliebe er
            // nach dem Respawn kinematisch -> ignoriert Gravitation (schwebt) und
            // Sprung (kein Velocity-Effekt). Daher hier IMMER auf Dynamic + Basis-
            // Gravitation zurück, unabhängig vom State beim Tod.
            SetBodyKinematic(false);
            _rb.gravityScale = config != null ? config.baseGravityScale : 1f;
            _rb.position = position;
            transform.position = position;
            _rb.linearVelocity = Vector2.zero;
            _rb.angularVelocity = 0f;
            _timeSinceGrounded = 0f;
            _jumpBufferCounter = 0f;
            // Alte Greif-Referenzen aus der Todes-Szene verwerfen, damit der Spieler
            // nicht sofort wieder an einer Liane/Leiter "klebt".
            _overlappingVine = null;
            _overlappingLadder = null;
            _vineCooldown = 0f;
            _health?.Revive();
            _machine.Change(PlayerStateId.Idle);
        }

#if UNITY_EDITOR
        /// <summary>
        /// Nur für Editor-Setup-Tools: setzt die Bewegungs-Config per direkter
        /// Feldzuweisung. Über SerializedObject geht eine Asset-Referenz beim
        /// SaveScene im Batch-Modus verloren (serialisiert als fileID 0).
        /// </summary>
        public void EditorSetConfig(PlayerMovementConfig movementConfig)
        {
            config = movementConfig;
        }
#endif

        private void Start()
        {
            _machine.Start(PlayerStateId.Idle);
        }

        private void Update()
        {
            if (_vineCooldown > 0f)
                _vineCooldown = Mathf.Max(0f, _vineCooldown - Time.deltaTime);

            ReadInput();
            UpdateFacing();
            _machine.Tick(Time.deltaTime);
        }

        private void FixedUpdate()
        {
            UpdateGrounded();
            _machine.FixedTick(Time.fixedDeltaTime);

            // Gravitations-Tuning nur für den dynamischen Körper; beim Schwingen
            // ist er kinematisch und wird direkt positioniert.
            if (_rb.bodyType == RigidbodyType2D.Dynamic)
            {
                // Am Boden konstante Basis-Gravitation – verhindert das Zittern
                // durch ständiges Umschalten der Gravitationsskala im Bodenkontakt.
                if (_isGrounded)
                    _rb.gravityScale = config.baseGravityScale;
                else
                    ApplyBetterGravity();

                ClampFallSpeed();
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            var vine = other.GetComponentInParent<IVine>();
            if (vine != null)
                _overlappingVine = vine;

            var ladder = other.GetComponentInParent<ILadder>();
            if (ladder != null)
                _overlappingLadder = ladder;
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            var vine = other.GetComponentInParent<IVine>();
            if (vine != null && ReferenceEquals(vine, _overlappingVine))
                _overlappingVine = null;

            var ladder = other.GetComponentInParent<ILadder>();
            if (ladder != null && ReferenceEquals(ladder, _overlappingLadder))
                _overlappingLadder = null;
        }

        private void ReadInput()
        {
            Vector2 move = _input.Player.Move.ReadValue<Vector2>();
            _moveInput = Mathf.Abs(move.x) < config.inputDeadzone ? 0f : Mathf.Sign(move.x);
            _climbInput = Mathf.Abs(move.y) < config.inputDeadzone ? 0f : Mathf.Sign(move.y);
            _jumpHeld = _input.Player.Jump.IsPressed();

            if (_input.Player.Jump.WasPressedThisFrame())
                _jumpBufferCounter = config.jumpBufferTime;
            else
                _jumpBufferCounter = Mathf.Max(0f, _jumpBufferCounter - Time.deltaTime);
        }

        private void UpdateGrounded()
        {
            Vector2 origin = groundCheck != null ? (Vector2)groundCheck.position : (Vector2)transform.position;
            // Box (statt Einzelkreis): so zählt auch noch Boden, wenn der Spieler
            // nur mit der Fußkante über der Plattform steht -> vergebendere Kanten.
            _isGrounded = Physics2D.OverlapBox(origin, groundCheckSize, 0f, groundLayer) != null;
            if (_isGrounded)
                _timeSinceGrounded = 0f;
            else
                _timeSinceGrounded += Time.fixedDeltaTime;
        }

        /// <summary>Höhere Gravitation beim Fallen und beim losgelassenen Sprung – für ein knackiges Sprunggefühl.</summary>
        private void ApplyBetterGravity()
        {
            float vy = _rb.linearVelocity.y;
            float mult = 1f;
            if (vy < 0f)
                mult = config.fallGravityMult;
            else if (vy > 0f && !_jumpHeld)
                mult = config.lowJumpGravityMult;

            _rb.gravityScale = config.baseGravityScale * mult;
        }

        private void ClampFallSpeed()
        {
            if (_rb.linearVelocity.y < -config.maxFallSpeed)
                _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, -config.maxFallSpeed);
        }

        private void UpdateFacing()
        {
            if (_moveInput != 0f)
                _facing = _moveInput > 0f ? 1 : -1;

            Vector3 scale = transform.localScale;
            scale.x = Mathf.Abs(scale.x) * _facing;
            transform.localScale = scale;
        }

        private void OnDrawGizmosSelected()
        {
            if (groundCheck == null)
                return;
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(groundCheck.position, groundCheckSize);
        }
    }
}

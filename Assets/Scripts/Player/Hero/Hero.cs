using AudioSystem;
using Controller;
using Player.Abilities;
using Player.Input;
using Player.StateMachine;
using Shared.Damage;
using Shared.Sensors;
using UnityEngine;

namespace Player
{
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(BoxCollider2D))]
    [RequireComponent(typeof(Animator))]
    public sealed class Hero : MonoBehaviour, IDamageable
    {
        private const string PlayerChildName = "Player";
        private const float ZeroDirectionThreshold = 0f;
        private const float WallCheckDistance = 0.5f;
        [SerializeField]
        private HeroData _heroData;
        [SerializeField]
        private Transform _groundCheckPoint;
        [SerializeField]
        private LayerMask _groundLayerMask;
        [SerializeField]
        private Transform _attackPoint;
        [SerializeField]
        private Transform _leftWallCheckPoint;
        [SerializeField]
        private Transform _rightWallCheckPoint;
        [SerializeField]
        private PassiveHealthRegeneration _passiveHealthRegen;
        private bool _hasPerformedAirAttack;
        private bool _isGrounded;
        private bool _wasMoving;
        private bool _isDead;
        private DamageService _damageService;
        private SpriteRenderer _spriteRenderer;
        private HealthManager _healthManager;
        private ArmorManager _armorManager;
        private GroundSensor _groundCheck;
        private IInputProvider _inputProvider;

        public static event System.Action OnHeroDiedGlobal;

        public static Hero Instance { get; private set; }

        public AudioController AudioController { get; private set; }

        public AbilityManager AbilityManager { get; private set; }

        public HeroStateMachine StateMachine { get; private set; }

        public AnimationService AnimationService { get; private set; }

        public Rigidbody2D Rigidbody { get; private set; }

        public HeroData Data => _heroData;

        public IInputProvider InputProvider => _inputProvider;

        public Transform AttackPoint => _attackPoint;

        public int Lives => _healthManager != null
            ? _healthManager.CurrentHealth
            : 0;

        public float FacingDirection => _spriteRenderer != null && _spriteRenderer.flipX
            ? -1f
            : 1f;

        public bool HasPerformedAirAttack => _hasPerformedAirAttack;

        public void SetInputProvider(IInputProvider inputProvider)
        {
            _inputProvider = inputProvider ?? throw new System.ArgumentNullException(nameof(inputProvider));
        }

        public void SetAirAttackPerformed(bool isPerformed)
        {
            _hasPerformedAirAttack = isPerformed;
        }

        public void DecreaseLives(int amount)
        {
            _healthManager?.TakeDamage(amount);
        }

        public void SetHealth(int health)
        {
            _healthManager?.SetHealth(health);
        }

        public void OnAttackHit()
        {
            if (StateMachine?.Current is IDamageDealer damageDealer)
            {
                damageDealer.DealDamage();
            }
        }

        public void OnAttackEnd()
        {
            if (StateMachine?.Current is IAnimationEndHandler animationEndHandler)
            {
                animationEndHandler.OnAnimationEnd();
            }
        }

        public void TakeDamage(int amount)
        {
            if (_isDead)
            {
                return;
            }

            _damageService?.ApplyDamage(amount);
        }

        public void SetFacing(float direction)
        {
            if (_spriteRenderer == null || Mathf.Abs(direction) <= ZeroDirectionThreshold)
            {
                return;
            }

            _spriteRenderer.flipX = direction < ZeroDirectionThreshold;
        }

        public bool HasArmor()
        {
            return _armorManager != null && _armorManager.HasArmor;
        }

        public void AddArmor(int amount)
        {
            _armorManager?.AddArmor(amount);
        }

        public bool IsAlive()
        {
            return _isDead == false && _healthManager != null && _healthManager.CurrentHealth > 0;
        }

        public bool NeedsHealing()
        {
            return _healthManager != null && _healthManager.CurrentHealth < _healthManager.MaxHealth;
        }

        public bool IsTouchingWall()
        {
            if (_leftWallCheckPoint == null || _rightWallCheckPoint == null)
            {
                return false;
            }

            bool leftWallDetected = Physics2D.Raycast(_leftWallCheckPoint.position,
            Vector2.left,
            WallCheckDistance,
            _groundLayerMask);
            bool rightWallDetected = Physics2D.Raycast(_rightWallCheckPoint.position,
            Vector2.right,
            WallCheckDistance,
            _groundLayerMask);
            return leftWallDetected || rightWallDetected;
        }

        private void Awake()
        {
            if (_heroData == null)
            {
                enabled = false;
                return;
            }

            Instance = this;
            InitializeAbilityManager();
            InitializeComponents();
            InitializeSensors();
            InitializeStateMachine();
            SubscribeToEvents();
        }

        private void Start()
        {
            if (_passiveHealthRegen == null)
            {
                _passiveHealthRegen = GetComponent<PassiveHealthRegeneration>();
            }
        }

        private void Update()
        {
            StateMachine?.Tick();
            if (_isDead)
            {
                return;
            }

            UpdateMovementSounds();
        }

        private void FixedUpdate()
        {
            if (_isDead)
            {
                return;
            }

            StateMachine?.FixedTick();
            UpdateGroundCheck();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }

            UnsubscribeFromEvents();
            StopMovementSounds();
        }

        private void InitializeComponents()
        {
            _healthManager = GetComponent<HealthManager>();
            if (_healthManager == null)
            {
                _healthManager = FindFirstObjectByType<HealthManager>();
            }

            _armorManager = GetComponent<ArmorManager>();
            if (_armorManager == null)
            {
                _armorManager = FindFirstObjectByType<ArmorManager>();
            }

            Rigidbody = GetComponent<Rigidbody2D>();
            AnimationService = new AnimationService(GetComponent<Animator>());
            AudioController = GetComponent<AudioController>();
            if (AudioController == null)
            {
                AudioController = GetComponentInChildren<AudioController>(true);
            }

            if (AudioController == null)
            {
                AudioController = FindFirstObjectByType<AudioController>();
            }

            _inputProvider = GetComponent<AggregatedInputProvider>();
            if (_inputProvider == null)
            {
                _inputProvider = GetComponent<IInputProvider>();
            }

            _groundCheck = _groundCheckPoint != null
                ? _groundCheckPoint.GetComponent<GroundSensor>()
                : null;
            InitializeSpriteRenderer();
            _damageService = new DamageService(this, _healthManager);
        }

        private void InitializeSpriteRenderer()
        {
            Transform playerTransform = transform.Find(PlayerChildName);
            _spriteRenderer = playerTransform != null
                ? playerTransform.GetComponent<SpriteRenderer>()
                : null;
            if (_spriteRenderer == null)
            {
                _spriteRenderer = GetComponentInChildren<SpriteRenderer>(true);
            }
        }

        private void InitializeAbilityManager()
        {
            AbilityManager = new AbilityManager(this);
        }

        private void InitializeStateMachine()
        {
            StateMachine = new HeroStateMachine(this);
            StateMachine.Change<IdleState>();
        }

        private void InitializeSensors()
        {
            InitializeGroundSensor();
            InitializeEnemyScanner();
            EnsureInputProvider();
        }

        private void InitializeGroundSensor()
        {
            if (_groundCheckPoint == null)
            {
                return;
            }

            if (_groundCheck == null)
            {
                _groundCheck = _groundCheckPoint.gameObject.AddComponent<GroundSensor>();
            }

            if (_groundLayerMask.value != 0)
            {
                _groundCheck.SetLayers(_groundLayerMask);
            }
        }

        private void InitializeEnemyScanner()
        {
            if (GetComponentInChildren<EnemyScanner>() != null)
            {
                return;
            }

            gameObject.AddComponent<EnemyScanner>();
        }

        private void EnsureInputProvider()
        {
            if (_inputProvider != null)
            {
                return;
            }

            _inputProvider = gameObject.AddComponent<LegacyInputProvider>();
        }

        private void SubscribeToEvents()
        {
            if (_healthManager != null)
            {
                _healthManager.OnDeath += HandleHeroDeath;
            }
        }

        private void UnsubscribeFromEvents()
        {
            if (_healthManager != null)
            {
                _healthManager.OnDeath -= HandleHeroDeath;
            }
        }

        private void HandleHeroDeath()
        {
            if (_isDead)
            {
                return;
            }

            _isDead = true;
            OnHeroDiedGlobal?.Invoke();
            AudioController?.PlayDeathSound();
            StopMovementSounds();
            StateMachine.Change<DeathState>();
        }

        private void UpdateGroundCheck()
        {
            _isGrounded = _groundCheck != null && _groundCheck.IsGrounded;
        }

        private void UpdateMovementSounds()
        {
            if (AudioController == null || _isDead)
            {
                return;
            }

            float horizontalInput = _inputProvider != null
                ? _inputProvider.HorizontalAxis
                : 0f;
            bool hasMovementInput = Mathf.Abs(horizontalInput) > ZeroDirectionThreshold;
            bool shouldPlayFootsteps = hasMovementInput && _isGrounded;
            if (shouldPlayFootsteps && _wasMoving == false)
            {
                AudioController.StartFootsteps();
                _wasMoving = true;
            }
            else if (shouldPlayFootsteps == false && _wasMoving)
            {
                AudioController.StopFootsteps();
                _wasMoving = false;
            }
        }

        private void StopMovementSounds()
        {
            AudioController?.StopFootsteps();
        }
    }
}

using AudioSystem;
using Controller;
using GeneralLogicEnemies;
using Player;
using Shared.Damage;
using UnityEngine;
using UnityEngine.Video;

namespace HardBossLogic
{
    [RequireComponent(typeof(Animator))]
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class BossKuznets : Entity, IDamageable
    {
        private const float TimerEndThreshold = 0f;
        private const int SpinAttackChance = 2;
        private const float DestroyDelay = 6.3f;
        private const float AttackMissSoundVolumeMultiplier = 0.7f;
        private const float SpinSoundVolumeMultiplier = 0.8f;
        private static readonly int StateParameterHash = Animator.StringToHash("state");
        [SerializeField]
        private VideoPlayer _introVideoPlayer;
        [SerializeField]
        private GameObject _videoPanel;
        [SerializeField]
        private string _videoFileName = "Kuznets.mp4";
        [SerializeField]
        private Transform _playerTransform;
        [SerializeField]
        private LayerMask _playerLayerMask;
        [SerializeField]
        private float _moveSpeed = 3f;
        [SerializeField]
        private float _aggroDistance = 8f;
        [SerializeField]
        private float _meleeRange = 2f;
        [SerializeField]
        private float _spinRadius = 3f;
        [SerializeField]
        private float _spinDuration = 1.5f;
        [SerializeField]
        private float _tauntDuration = 1.2f;
        [SerializeField]
        private int _meleeDamage = 1;
        [SerializeField]
        private int _spinDamage = 1;
        [SerializeField]
        private float _attackCooldown = 0.5f;
        [SerializeField]
        private AudioClip _bossMusic;
        [SerializeField]
        private AudioClip _attackSound;
        [SerializeField]
        private AudioClip _attackMissSound;
        [SerializeField]
        private AudioClip _takeDamageSound;
        [SerializeField]
        private AudioClip _deathSound;
        [SerializeField]
        private AudioClip _spinStartSound;
        [SerializeField]
        private AudioClip _spinHitSound;
        [SerializeField]
        private AudioClip _tauntSound;
        [SerializeField]
        private AudioClip _moveSound;
        [SerializeField]
        private AudioClip _aggroSound;
        [SerializeField]
        private float _soundEffectVolume = 1f;
        [SerializeField]
        private float _moveSoundInterval = 0.6f;
        [SerializeField]
        private float _spinSoundInterval = 0.3f;
        private Rigidbody2D _rigidbody;
        private BossLocomotion _locomotion;
        private Animator _animator;
        private BossAudio _audio;
        private BossHealthBar _healthBar;
        private BossState _currentState = BossState.Idle;
        private bool _isAggro;
        private float _stateTimer;
        private bool _shouldTaunt;
        private float _lastAttackTime;
        private float _lastMoveSoundTime;
        private float _lastSpinSoundTime;
        private bool _wasAttackSuccessful;
        private BossIntroSequence _intro;

        public bool IsAggro => _isAggro;

        public override void TakeDamage(int amount)
        {
            if (_currentState == BossState.Death || amount <= 0)
            {
                return;
            }

            PlayTakeDamageSound();
            base.TakeDamage(amount);
        }

        public override void Die()
        {
            if (_currentState == BossState.Death)
            {
                return;
            }

            _audio?.StopMusic();
            PlayDeathSound();
            SwitchState(BossState.Death);
            base.Die();
            Destroy(gameObject, DestroyDelay);
        }

        public void AnimEvent_MeleeHit()
        {
            PlayAttackSound();
            _wasAttackSuccessful = ApplyDamageInRadius(_meleeRange, _meleeDamage);
        }

        public void AnimEvent_SpinTick()
        {
            if (Time.time >= _lastSpinSoundTime + _spinSoundInterval)
            {
                PlaySpinHitSound();
                _lastSpinSoundTime = Time.time;
            }

            ApplyDamageInRadius(_spinRadius, _spinDamage);
        }

        public void AnimEvent_AttackFinished()
        {
            if (_wasAttackSuccessful == false)
            {
                PlayAttackMissSound();
            }

            _shouldTaunt = true;
            SwitchState(BossState.Idle);
        }

        public void AnimEvent_SpinFinished()
        {
            _shouldTaunt = true;
            SwitchState(BossState.Idle);
        }

        public void AnimEvent_TauntFinished()
        {
            SwitchState(BossState.Idle);
        }

        public void AnimEvent_AttackStart()
        {
            PlayAttackSound();
        }

        protected override void Awake()
        {
            base.Awake();
            _healthBar = GetComponent<BossHealthBar>();
            _animator = GetComponent<Animator>();
            _rigidbody = GetComponent<Rigidbody2D>();
            _locomotion = new BossLocomotion(transform, _rigidbody, false);
            AudioController output = FindFirstObjectByType<AudioController>();
            _audio = new BossAudio(output, _bossMusic);
            _intro = new BossIntroSequence(this,
            _introVideoPlayer,
            _videoPanel,
            _videoFileName,
            _healthBar,
            output,
            StopMovement,
            _audio.StartMusic,
            () => _currentState != BossState.Death);
            if (_videoPanel != null)
            {
                _videoPanel.SetActive(false);
            }

            FindPlayerIfNeeded();
        }

        private void Update()
        {
            if (_currentState == BossState.Death)
            {
                return;
            }

            if (_intro.IsPlaying)
            {
                if (Input.GetKeyDown(KeyCode.Escape))
                {
                    _intro.Finish();
                }

                return;
            }

            FindPlayerIfNeeded();
            CheckAggro();
            if (_isAggro == false)
            {
                return;
            }

            UpdateCurrentState();
        }

        private void OnDestroy()
        {
            _intro?.Dispose();
            if (_isAggro)
            {
                _audio?.StopMusic();
            }
        }

        private void UpdateCurrentState()
        {
            switch (_currentState)
            {
                case BossState.Idle:
                    UpdateIdleState();
                    break;
                case BossState.Walk:
                    UpdateWalkState();
                    break;
                case BossState.SpinAttack:
                    UpdateSpinAttackState();
                    break;
                case BossState.Taunt:
                    UpdateTauntState();
                    break;
            }
        }

        private void CheckAggro()
        {
            if (Time.timeSinceLevelLoad < 1.5f)
            {
                return;
            }

            if (_isAggro || _playerTransform == null)
            {
                return;
            }

            if (Vector2.Distance(transform.position, _playerTransform.position) > _aggroDistance)
            {
                return;
            }

            _isAggro = true;
            if (!_intro.HasPlayed && _introVideoPlayer != null && _videoPanel != null)
            {
                _audio?.StopMusic();
                _intro.Play();
            }
            else
            {
                _healthBar?.SetVisible(true);
                _audio.StartMusic();
            }

            SwitchState(BossState.Idle);
        }

        private void UpdateIdleState()
        {
            if (_playerTransform == null)
            {
                return;
            }

            if (_shouldTaunt)
            {
                _shouldTaunt = false;
                SwitchState(BossState.Taunt);
                return;
            }

            float distanceToPlayer = Vector2.Distance(transform.position, _playerTransform.position);
            if (distanceToPlayer <= _meleeRange && Time.time >= _lastAttackTime + _attackCooldown)
            {
                _lastAttackTime = Time.time;

                if (UnityEngine.Random.Range(0, SpinAttackChance) == 0)
                {
                    SwitchState(BossState.SpinAttack);
                }
                else
                {
                    SwitchState(BossState.Attack);
                }
                    
                return;
            }

            SwitchState(BossState.Walk);
        }

        private void UpdateWalkState()
        {
            MoveTowardsPlayer();
            PlayMoveSound();
            float distanceToPlayer = Vector2.Distance(transform.position, _playerTransform.position);
            if (distanceToPlayer <= _meleeRange)
            {
                SwitchState(BossState.Idle);
            }
        }

        private void UpdateSpinAttackState()
        {
            _stateTimer -= Time.deltaTime;
            MoveTowardsPlayer();
            if (_stateTimer <= TimerEndThreshold)
            {
                SwitchState(BossState.Idle);
            }
        }

        private void UpdateTauntState()
        {
            _stateTimer -= Time.deltaTime;
            StopMovement();
            if (_stateTimer <= TimerEndThreshold)
            {
                SwitchState(BossState.Idle);
            }
        }

        private void MoveTowardsPlayer()
        {
            _locomotion.MoveTowards(_playerTransform, _moveSpeed);
        }

        private bool ApplyDamageInRadius(float radius, int damage)
        {
            Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, radius, _playerLayerMask);
            bool hitSuccessful = false;
            foreach (Collider2D hit in hits)
            {
                IDamageable damageable = hit.GetComponent<IDamageable>() ?? hit.GetComponentInParent<IDamageable>();
                if (damageable == null)
                {
                    continue;
                }

                damageable.TakeDamage(damage);
                hitSuccessful = true;
            }

            return hitSuccessful;
        }

        private void SwitchState(BossState nextState)
        {
            _currentState = nextState;
            if (_animator != null)
            {
                _animator.SetInteger(StateParameterHash, (int)nextState);
            }

            switch (nextState)
            {
                case BossState.SpinAttack:
                    _stateTimer = _spinDuration;
                    _lastSpinSoundTime = 0f;
                    PlaySpinStartSound();
                    break;
                case BossState.Taunt:
                    _stateTimer = _tauntDuration;
                    PlayTauntSound();
                    break;
                case BossState.Death:
                    StopMovement();
                    break;
                case BossState.Attack:
                    _wasAttackSuccessful = false;
                    StopMovement();
                    break;
            }
        }

        private void FindPlayerIfNeeded()
        {
            if (_playerTransform != null)
            {
                return;
            }

            Hero hero = FindFirstObjectByType<Hero>();
            if (hero != null)
            {
                _playerTransform = hero.transform;
            }
        }

        private void StopMovement()
        {
            _locomotion?.Stop();
        }

        private void PlayAttackSound() => _audio.Play(_attackSound, _soundEffectVolume);

        private void PlayAttackMissSound() => _audio.Play(_attackMissSound,
             _soundEffectVolume * AttackMissSoundVolumeMultiplier);

        private void PlayTakeDamageSound() => _audio.Play(_takeDamageSound, _soundEffectVolume);

        private void PlayDeathSound() => _audio.Play(_deathSound, _soundEffectVolume);

        private void PlaySpinStartSound() => _audio.Play(_spinStartSound, _soundEffectVolume);

        private void PlaySpinHitSound() => _audio.Play(_spinHitSound, _soundEffectVolume * SpinSoundVolumeMultiplier);

        private void PlayTauntSound() => _audio.Play(_tauntSound, _soundEffectVolume);

        private void PlayAggroSound() => _audio.Play(_aggroSound, _soundEffectVolume);

        private void PlayMoveSound()
        {
            if (Time.time < _lastMoveSoundTime + _moveSoundInterval)
            {
                return;
            }

            _lastMoveSoundTime = Time.time;
            _audio.Play(_moveSound, _soundEffectVolume);
        }
    }
}

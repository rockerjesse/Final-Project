using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

using Cinemachine;

namespace StarterAssets
{
    [RequireComponent(typeof(CharacterController))]
#if ENABLE_INPUT_SYSTEM
    [RequireComponent(typeof(PlayerInput))]
#endif
    public class ThirdPersonController : MonoBehaviour
    {
        [Header("Player")]
        [Tooltip("Move speed of the character in m/s")]
        public float MoveSpeed = 2.0f;

        [Tooltip("Sprint speed of the character in m/s")]
        public float SprintSpeed = 5.335f;

        [Tooltip("How fast the character turns to face movement direction")]
        [Range(0.0f, 0.3f)]
        public float RotationSmoothTime = 0.12f;

        [Tooltip("Acceleration and deceleration")]
        public float SpeedChangeRate = 10.0f;

        public AudioClip LandingAudioClip;
        public AudioClip[] FootstepAudioClips;
        [Range(0, 1)] public float FootstepAudioVolume = 0.5f;

        [Space(10)]
        [Tooltip("The height the player can jump")]
        public float JumpHeight = 1.2f;

        [Tooltip("The character uses its own gravity value. The engine default is -9.81f")]
        public float Gravity = -15.0f;

        [Space(10)]
        [Tooltip("Time required to pass before being able to jump again. Set to 0f to instantly jump again")]
        public float JumpTimeout = 0.50f;

        [Tooltip("Time required to pass before entering the fall state. Useful for walking down stairs")]
        public float FallTimeout = 0.15f;

        [Header("Stamina")]
        public float maxStamina = 7.0f;
        public float sprintDrainPerSecond = 1.0f;
        public float regenPerSecond = 1.6f;
        [Tooltip("When stamina hits 0, sprint is blocked for at least this long.")]
        public float exhaustedMinSeconds = 1.0f;
        [Tooltip("Stamina required before exhaustion clears (prevents flicker).")]
        public float staminaToExitExhausted = 1.0f;
        public bool infiniteStamina = false;

        public float CurrentStamina => _stamina;
        public float Stamina01 => (maxStamina <= 0f) ? 0f : Mathf.Clamp01(_stamina / maxStamina);
        public bool IsExhausted => _isExhausted;

        private float _stamina;
        private bool _isExhausted;
        private float _exhaustedUntil;

        [Header("Player Grounded")]
        [Tooltip("If the character is grounded or not. Not part of the CharacterController built in grounded check")]
        public bool Grounded = true;

        [Tooltip("Useful for rough ground")]
        public float GroundedOffset = -0.14f;

        [Tooltip("The radius of the grounded check. Should match the radius of the CharacterController")]
        public float GroundedRadius = 0.28f;

        [Tooltip("What layers the character uses as ground")]
        public LayerMask GroundLayers;

        [Header("Cinemachine")]
        [Tooltip("The follow target set in the Cinemachine Virtual Camera that the camera will follow")]
        public GameObject CinemachineCameraTarget;

        [Tooltip("Optional: Drag your PlayerFollowCamera (CinemachineVirtualCamera) here for FOV effects.")]
        public CinemachineVirtualCamera followVirtualCamera;

        [Tooltip("How far in degrees can you move the camera up")]
        public float TopClamp = 70.0f;

        [Tooltip("How far in degrees can you move the camera down")]
        public float BottomClamp = -30.0f;

        [Tooltip("Additional degrees to override the camera.")]
        public float CameraAngleOverride = 0.0f;

        [Tooltip("For locking the camera position on all axis")]
        public bool LockCameraPosition = false;

        [Header("Exhaustion Camera FX")]
        [Tooltip("FOV shifts at full exhaustion (negative narrows, positive widens).")]
        public float exhaustedFovOffset = -3.0f;

        [Tooltip("FOV wobble amplitude at full exhaustion.")]
        public float fovWobbleAmplitude = 0.9f;

        [Tooltip("FOV wobble speed.")]
        public float fovWobbleSpeed = 2.2f;

        [Tooltip("How quickly FOV eases toward target.")]
        public float fovLerpSpeed = 10.0f;

        [Tooltip("Camera sway in degrees at full exhaustion.")]
        public float swayDegreesAtFullExhaustion = 0.7f;

        [Tooltip("Camera sway speed.")]
        public float swaySpeed = 1.6f;

        [Tooltip("While aiming, sway is multiplied by this (lower = steadier aim).")]
        [Range(0f, 1f)]
        public float aimSwayMultiplier = 0.2f;

        private float _baseFov = 60f;
        private float _currentFov = 60f;
        private Camera _mainCameraComponent;

        public GameObject crosshair;

        // ----------------------------
        // PISTOL AMMO
        // ----------------------------
        [Header("Pistol Ammo")]
        public int pistolMagSize = 12;
        public int startingMagAmmo = 12;
        public int startingReserveAmmo = 36;
        public bool infiniteReserve = false;
        public float reloadSeconds = 1.1f;
        public bool autoReloadWhenEmpty = true;

        [Header("Weapon Audio (optional)")]
        public AudioClip dryFireClip;
        public AudioClip reloadClip;
        [Range(0f, 1f)] public float weaponAudioVolume = 0.9f;

        public int PistolAmmoInMag => _pistolAmmoInMag;
        public int PistolAmmoInReserve => _pistolAmmoInReserve;
        public bool IsReloading => _isReloading;

        private int _pistolAmmoInMag;
        private int _pistolAmmoInReserve;
        private bool _isReloading;
        private float _reloadTimer;

        // cinemachine rotation storage
        private float _cinemachineTargetYaw;
        private float _cinemachineTargetPitch;

        // player movement
        private float _speed;
        private float _animationBlend;
        private float _targetRotation = 0.0f;
        private float _rotationVelocity;
        private float _verticalVelocity;
        private float _terminalVelocity = 53.0f;

        // timeouts
        private float _jumpTimeoutDelta;
        private float _fallTimeoutDelta;

        // animation IDs
        private int _animIDSpeed;
        private int _animIDGrounded;
        private int _animIDJump;
        private int _animIDFreeFall;
        private int _animIDMotionSpeed;

        private int _animIDAim;
        private int _animIDWeaponType;
        private int _animIDFire;

        private enum WeaponType { None = 0, Pistol = 1, Melee = 2 }
        private WeaponType _currentWeapon = WeaponType.None;

#if ENABLE_INPUT_SYSTEM
        private PlayerInput _playerInput;
#endif
        private Animator _animator;
        private CharacterController _controller;
        private StarterAssetsInputs _input;
        private GameObject _mainCamera;

        private const float _threshold = 0.01f;

        private bool _hasAnimator;
        private bool IsCurrentDeviceMouse
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return _playerInput.currentControlScheme == "KeyboardMouse";
#else
                return false;
#endif
            }
        }

        private void Awake()
        {
            if (_mainCamera == null)
            {
                _mainCamera = GameObject.FindGameObjectWithTag("MainCamera");
                if (_mainCamera != null)
                    _mainCameraComponent = _mainCamera.GetComponent<Camera>();
            }
        }

        private void Start()
        {
            _cinemachineTargetYaw = CinemachineCameraTarget.transform.rotation.eulerAngles.y;

            _hasAnimator = TryGetComponent(out _animator);
            _controller = GetComponent<CharacterController>();
            _input = GetComponent<StarterAssetsInputs>();

#if ENABLE_INPUT_SYSTEM
            _playerInput = GetComponent<PlayerInput>();
#else
            Debug.LogError("Starter Assets package is missing dependencies. Please use Tools/Starter Assets/Reinstall Dependencies to fix it");
#endif

            AssignAnimationIDs();

            _jumpTimeoutDelta = JumpTimeout;
            _fallTimeoutDelta = FallTimeout;

            // stamina init
            _stamina = Mathf.Max(0f, maxStamina);
            _isExhausted = false;
            _exhaustedUntil = 0f;

            // ammo init
            _pistolAmmoInMag = Mathf.Clamp(startingMagAmmo, 0, pistolMagSize);
            _pistolAmmoInReserve = Mathf.Max(0, startingReserveAmmo);
            _isReloading = false;
            _reloadTimer = 0f;

            // FOV init (prefer virtual camera lens)
            if (followVirtualCamera != null)
                _baseFov = followVirtualCamera.m_Lens.FieldOfView;
            else if (_mainCameraComponent != null)
                _baseFov = _mainCameraComponent.fieldOfView;

            _currentFov = _baseFov;
            ApplyFov(_currentFov);
        }

        private void Update()
        {
            _hasAnimator = TryGetComponent(out _animator);

            JumpAndGravity();
            GroundedCheck();
            Move();
            HandleWeaponSelection();

            HandleReloadTimer();
            HandleManualReloadInput();

            Attack();

            if (crosshair != null)
                crosshair.SetActive(_input.aim && _currentWeapon == WeaponType.Pistol);
        }

        private void LateUpdate()
        {
            CameraRotation();
            UpdateExhaustionCameraFx();
        }

        private void AssignAnimationIDs()
        {
            _animIDSpeed = Animator.StringToHash("Speed");
            _animIDGrounded = Animator.StringToHash("Grounded");
            _animIDJump = Animator.StringToHash("Jump");
            _animIDFreeFall = Animator.StringToHash("FreeFall");
            _animIDMotionSpeed = Animator.StringToHash("MotionSpeed");

            _animIDAim = Animator.StringToHash("Aim");
            _animIDWeaponType = Animator.StringToHash("WeaponType");
            _animIDFire = Animator.StringToHash("Fire");
        }

        private void GroundedCheck()
        {
            Vector3 spherePosition = new Vector3(transform.position.x, transform.position.y - GroundedOffset, transform.position.z);
            Grounded = Physics.CheckSphere(spherePosition, GroundedRadius, GroundLayers, QueryTriggerInteraction.Ignore);

            if (_hasAnimator)
                _animator.SetBool(_animIDGrounded, Grounded);
        }

        private float GetExhaustion01()
        {
            // 0 = fresh, 1 = exhausted
            if (infiniteStamina) return 0f;
            return 1f - Stamina01;
        }

        private void UpdateExhaustionCameraFx()
        {
            float exhaustion01 = GetExhaustion01();
            if (exhaustion01 <= 0.001f)
            {
                // Ease back to base FOV when rested
                _currentFov = Mathf.Lerp(_currentFov, _baseFov, Time.deltaTime * fovLerpSpeed);
                ApplyFov(_currentFov);
                return;
            }

            float wobble = Mathf.Sin(Time.time * fovWobbleSpeed) * (fovWobbleAmplitude * exhaustion01);
            float targetFov = _baseFov + (exhaustedFovOffset * exhaustion01) + wobble;

            _currentFov = Mathf.Lerp(_currentFov, targetFov, Time.deltaTime * fovLerpSpeed);
            ApplyFov(_currentFov);
        }

        private void ApplyFov(float fov)
        {
            if (followVirtualCamera != null)
            {
                followVirtualCamera.m_Lens.FieldOfView = fov;
                return;
            }

            if (_mainCameraComponent != null)
                _mainCameraComponent.fieldOfView = fov;
        }

        private void CameraRotation()
        {
            if (_input.look.sqrMagnitude >= _threshold && !LockCameraPosition)
            {
                float deltaTimeMultiplier = IsCurrentDeviceMouse ? 1.0f : Time.deltaTime;
                _cinemachineTargetYaw += _input.look.x * deltaTimeMultiplier;
                _cinemachineTargetPitch += _input.look.y * deltaTimeMultiplier;
            }

            _cinemachineTargetYaw = ClampAngle(_cinemachineTargetYaw, float.MinValue, float.MaxValue);
            _cinemachineTargetPitch = ClampAngle(_cinemachineTargetPitch, BottomClamp, TopClamp);

            // Add fatigue sway on top of the stored yaw/pitch (doesn't permanently drift)
            float swayYaw = 0f;
            float swayPitch = 0f;

            if (!LockCameraPosition && CinemachineCameraTarget != null)
            {
                float exhaustion01 = GetExhaustion01();
                float aimMul = _input.aim ? aimSwayMultiplier : 1f;
                float swayStrength = swayDegreesAtFullExhaustion * exhaustion01 * aimMul;

                swayYaw = Mathf.Sin(Time.time * swaySpeed) * swayStrength;
                swayPitch = Mathf.Cos(Time.time * (swaySpeed * 0.85f)) * swayStrength;
            }

            CinemachineCameraTarget.transform.rotation = Quaternion.Euler(
                (_cinemachineTargetPitch + CameraAngleOverride) + swayPitch,
                _cinemachineTargetYaw + swayYaw,
                0.0f
            );
        }

        private void UpdateStamina(bool isSprinting, bool isMoving)
        {
            if (infiniteStamina)
            {
                _stamina = Mathf.Max(0f, maxStamina);
                _isExhausted = false;
                return;
            }

            if (maxStamina <= 0f)
            {
                _stamina = 0f;
                _isExhausted = true;
                return;
            }

            if (isSprinting && isMoving)
            {
                _stamina -= sprintDrainPerSecond * Time.deltaTime;

                if (_stamina <= 0f)
                {
                    _stamina = 0f;
                    if (!_isExhausted)
                    {
                        _isExhausted = true;
                        _exhaustedUntil = Time.time + exhaustedMinSeconds;
                    }
                }
            }
            else
            {
                _stamina += regenPerSecond * Time.deltaTime;
                _stamina = Mathf.Clamp(_stamina, 0f, maxStamina);
            }

            if (_isExhausted)
            {
                if (Time.time >= _exhaustedUntil && _stamina >= staminaToExitExhausted)
                    _isExhausted = false;
            }
        }

        private bool CanSprintNow()
        {
            if (infiniteStamina) return true;
            if (_isExhausted) return false;
            return _stamina > 0.01f;
        }

        private void Move()
        {
            bool isMovingInput = _input.move.sqrMagnitude > 0.0001f;

            // player wants sprint only if moving + sprint held + not aiming
            bool wantsSprint = isMovingInput && _input.sprint && !_input.aim;

            // first pass sprint decision
            bool sprintThisFrame = wantsSprint && CanSprintNow();

            // update stamina using that decision
            UpdateStamina(sprintThisFrame, isMovingInput);

            // re-evaluate after drain (so sprint can stop immediately at 0)
            sprintThisFrame = wantsSprint && CanSprintNow();

            float targetSpeed = sprintThisFrame ? SprintSpeed : MoveSpeed;
            if (!isMovingInput) targetSpeed = 0.0f;

            float currentHorizontalSpeed = new Vector3(_controller.velocity.x, 0.0f, _controller.velocity.z).magnitude;

            float speedOffset = 0.1f;
            float inputMagnitude = _input.analogMovement ? _input.move.magnitude : 1f;

            if (currentHorizontalSpeed < targetSpeed - speedOffset ||
                currentHorizontalSpeed > targetSpeed + speedOffset)
            {
                _speed = Mathf.Lerp(currentHorizontalSpeed, targetSpeed * inputMagnitude, Time.deltaTime * SpeedChangeRate);
                _speed = Mathf.Round(_speed * 1000f) / 1000f;
            }
            else
            {
                _speed = targetSpeed;
            }

            _animationBlend = Mathf.Lerp(_animationBlend, targetSpeed, Time.deltaTime * SpeedChangeRate);
            if (_animationBlend < 0.01f) _animationBlend = 0f;

            Vector3 inputDirection = new Vector3(_input.move.x, 0.0f, _input.move.y).normalized;

            if (_input.move != Vector2.zero)
            {
                _targetRotation = Mathf.Atan2(inputDirection.x, inputDirection.z) * Mathf.Rad2Deg +
                                  _mainCamera.transform.eulerAngles.y;
                float rotation = Mathf.SmoothDampAngle(transform.eulerAngles.y, _targetRotation, ref _rotationVelocity, RotationSmoothTime);
                transform.rotation = Quaternion.Euler(0.0f, rotation, 0.0f);
            }

            Vector3 targetDirection = Quaternion.Euler(0.0f, _targetRotation, 0.0f) * Vector3.forward;

            _controller.Move(targetDirection.normalized * (_speed * Time.deltaTime) +
                             new Vector3(0.0f, _verticalVelocity, 0.0f) * Time.deltaTime);

            if (_hasAnimator)
            {
                _animator.SetFloat(_animIDSpeed, _animationBlend);
                _animator.SetFloat(_animIDMotionSpeed, inputMagnitude);
            }
        }

        private void JumpAndGravity()
        {
            if (Grounded)
            {
                _fallTimeoutDelta = FallTimeout;

                if (_hasAnimator)
                {
                    _animator.SetBool(_animIDJump, false);
                    _animator.SetBool(_animIDFreeFall, false);
                }

                if (_verticalVelocity < 0.0f)
                    _verticalVelocity = -2f;

                if (_input.jump && _jumpTimeoutDelta <= 0.0f)
                {
                    _verticalVelocity = Mathf.Sqrt(JumpHeight * -2f * Gravity);

                    if (_hasAnimator)
                        _animator.SetBool(_animIDJump, true);
                }

                if (_jumpTimeoutDelta >= 0.0f)
                    _jumpTimeoutDelta -= Time.deltaTime;
            }
            else
            {
                _jumpTimeoutDelta = JumpTimeout;

                if (_fallTimeoutDelta >= 0.0f)
                    _fallTimeoutDelta -= Time.deltaTime;
                else
                {
                    if (_hasAnimator)
                        _animator.SetBool(_animIDFreeFall, true);
                }

                _input.jump = false;
            }

            if (_verticalVelocity < _terminalVelocity)
                _verticalVelocity += Gravity * Time.deltaTime;
        }

        private static float ClampAngle(float lfAngle, float lfMin, float lfMax)
        {
            if (lfAngle < -360f) lfAngle += 360f;
            if (lfAngle > 360f) lfAngle -= 360f;
            return Mathf.Clamp(lfAngle, lfMin, lfMax);
        }

        private void OnFootstep(AnimationEvent animationEvent)
        {
            if (animationEvent.animatorClipInfo.weight > 0.5f)
            {
                if (FootstepAudioClips.Length > 0)
                {
                    var index = Random.Range(0, FootstepAudioClips.Length);
                    AudioSource.PlayClipAtPoint(FootstepAudioClips[index], transform.TransformPoint(_controller.center), FootstepAudioVolume);
                }
            }
        }

        private void OnLand(AnimationEvent animationEvent)
        {
            if (animationEvent.animatorClipInfo.weight > 0.5f)
                AudioSource.PlayClipAtPoint(LandingAudioClip, transform.TransformPoint(_controller.center), FootstepAudioVolume);
        }

        // ----------------------------
        // AMMO / RELOAD
        // ----------------------------
        private void HandleReloadTimer()
        {
            if (!_isReloading) return;

            _reloadTimer -= Time.deltaTime;
            if (_reloadTimer > 0f) return;

            FinishReload();
        }

        private void HandleManualReloadInput()
        {
            if (_currentWeapon != WeaponType.Pistol) return;

            bool reloadPressed = false;

#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
                reloadPressed = true;
#endif
            if (reloadPressed)
                TryStartReload();
        }

        private void TryStartReload()
        {
            if (_isReloading) return;
            if (_currentWeapon != WeaponType.Pistol) return;
            if (_pistolAmmoInMag >= pistolMagSize) return;

            if (!infiniteReserve && _pistolAmmoInReserve <= 0)
                return;

            _isReloading = true;
            _reloadTimer = Mathf.Max(0.05f, reloadSeconds);

            if (reloadClip)
                AudioSource.PlayClipAtPoint(reloadClip, transform.position, weaponAudioVolume);
        }

        private void FinishReload()
        {
            _isReloading = false;

            int spaceInMag = pistolMagSize - _pistolAmmoInMag;
            if (spaceInMag <= 0) return;

            if (infiniteReserve)
            {
                _pistolAmmoInMag = pistolMagSize;
                return;
            }

            int take = Mathf.Min(spaceInMag, _pistolAmmoInReserve);
            _pistolAmmoInMag += take;
            _pistolAmmoInReserve -= take;
        }

        private void PlayDryFire()
        {
            if (dryFireClip)
                AudioSource.PlayClipAtPoint(dryFireClip, transform.position, weaponAudioVolume);
        }

        public void AddPistolReserve(int amount)
        {
            if (amount <= 0) return;
            _pistolAmmoInReserve += amount;
        }

        public void AddPistolMag(int amount)
        {
            if (amount <= 0) return;
            _pistolAmmoInMag = Mathf.Clamp(_pistolAmmoInMag + amount, 0, pistolMagSize);
        }

        private void Attack()
        {
            bool hasWeapon = _currentWeapon != WeaponType.None;
            bool isReady = _input.aim && hasWeapon;

            bool firePressed = _input.fire;
            _input.fire = false;

            if (_hasAnimator)
                _animator.SetBool(_animIDAim, isReady);

            if (!firePressed || !isReady)
                return;

            if (_isReloading)
                return;

            if (_currentWeapon == WeaponType.Pistol)
            {
                if (_pistolAmmoInMag <= 0)
                {
                    PlayDryFire();
                    if (autoReloadWhenEmpty) TryStartReload();
                    return;
                }

                _pistolAmmoInMag--;

                if (_hasAnimator)
                    _animator.SetTrigger(_animIDFire);

                if (_pistolAmmoInMag <= 0 && autoReloadWhenEmpty)
                {
                    if (infiniteReserve || _pistolAmmoInReserve > 0)
                        TryStartReload();
                }

                return;
            }

            if (_currentWeapon == WeaponType.Melee)
            {
                if (_hasAnimator)
                    _animator.SetTrigger(_animIDFire);
            }
        }

        private void HandleWeaponSelection()
        {
            if (_input.selectPistol)
            {
                _currentWeapon = (_currentWeapon == WeaponType.Pistol) ? WeaponType.None : WeaponType.Pistol;
                _input.selectPistol = false;
            }

            if (_input.selectMelee)
            {
                _currentWeapon = (_currentWeapon == WeaponType.Melee) ? WeaponType.None : WeaponType.Melee;
                _input.selectMelee = false;
            }

            if (_hasAnimator)
                _animator.SetInteger(_animIDWeaponType, (int)_currentWeapon);
        }
    }
}

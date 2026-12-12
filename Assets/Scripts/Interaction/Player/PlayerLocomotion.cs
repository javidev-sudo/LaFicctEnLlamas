using UnityEngine;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Manages player locomotion physics, jumping, crouching, gravity,
    /// CharacterController movement, walk cycle accumulation, StarterAssets-grade
    /// speed smoothing, footstep audio, and Mecanim Animator / procedural limb animation.
    /// Completely decoupled from camera orientation and input polling.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerLocomotion : MonoBehaviour
    {
        [Header("Locomotion Speeds (m/s)")]
        [SerializeField] private float walkSpeed = 3.5f;
        [SerializeField] private float sprintSpeed = 6.8f;
        [SerializeField] private float crouchSpeed = 2.0f;
        [SerializeField] private float speedChangeRate = 10.0f;
        [SerializeField] private float rotationSmoothTime = 0.12f;

        [Header("Jump & Gravity")]
        [SerializeField] private float jumpHeight = 1.2f;
        [SerializeField] private float gravity = -15.0f;
        [SerializeField] private float jumpTimeout = 0.20f;
        [SerializeField] private float fallTimeout = 0.15f;
        [SerializeField] private float terminalVelocity = -53.0f;

        [Header("Grounded Check")]
        [SerializeField] private float groundedOffset = -0.14f;
        [SerializeField] private float groundedRadius = 0.28f;
        [SerializeField] private LayerMask groundLayers = ~0;

        [Header("Character Dimensions")]
        [SerializeField] private float standingHeight = 1.75f;
        [SerializeField] private float crouchHeight = 1.05f;

        [Header("Audio SFX")]
        [SerializeField] private AudioClip[] footstepAudioClips;
        [SerializeField] private AudioClip landingAudioClip;
        [Range(0f, 1f)] [SerializeField] private float footstepVolume = 0.45f;

        private CharacterController _controller;
        private GameObject _characterBody;
        private Animator _animator;
        private AudioSource _audioSource;
        private Transform _leftArm;
        private Transform _rightArm;
        private Transform _leftLeg;
        private Transform _rightLeg;

        // Kinematics & state
        private float _speed;
        private float _animationBlend;
        private float _targetRotation;
        private float _rotationVelocity;
        private float _verticalVelocity;
        private float _jumpTimeoutDelta;
        private float _fallTimeoutDelta;
        private float _footstepTimer;
        private float _walkCycle;
        private bool _isGrounded = true;
        private bool _wasGrounded = true;
        private bool _crouching;
        private bool _isMoving;
        private Vector3 _velocity;
        private bool _hasAnimator;

        // Mecanim animation parameter IDs (StarterAssetsThirdPerson)
        private static readonly int AnimIDSpeed = Animator.StringToHash("Speed");
        private static readonly int AnimIDGrounded = Animator.StringToHash("Grounded");
        private static readonly int AnimIDJump = Animator.StringToHash("Jump");
        private static readonly int AnimIDFreeFall = Animator.StringToHash("FreeFall");
        private static readonly int AnimIDMotionSpeed = Animator.StringToHash("MotionSpeed");

        public float Height => _controller != null ? _controller.height : standingHeight;
        public float EyeHeight => (_controller != null ? _controller.height : standingHeight) - 0.14f;
        public float WalkCycle => _walkCycle;
        public bool IsGrounded => _isGrounded;
        public bool IsCrouching => _crouching;
        public bool IsMoving => _isMoving;
        public Vector3 Velocity => _velocity;
        public float CurrentSpeed => _speed;

        public AudioClip[] FootstepClips
        {
            get => footstepAudioClips;
            set => footstepAudioClips = value;
        }

        public AudioClip LandingClip
        {
            get => landingAudioClip;
            set => landingAudioClip = value;
        }

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _audioSource = GetComponent<AudioSource>();
            if (_audioSource == null)
            {
                _audioSource = gameObject.AddComponent<AudioSource>();
                _audioSource.spatialBlend = 1.0f;
                _audioSource.playOnAwake = false;
            }

            _jumpTimeoutDelta = jumpTimeout;
            _fallTimeoutDelta = fallTimeout;
        }

        public void Initialize(
            CharacterController controller,
            GameObject characterBody = null,
            Transform lArm = null,
            Transform rArm = null,
            Transform lLeg = null,
            Transform rLeg = null)
        {
            _controller = controller != null ? controller : GetComponent<CharacterController>();
            if (_controller != null)
            {
                _controller.height = standingHeight;
                _controller.center = new Vector3(0f, standingHeight * 0.5f, 0f);
            }
            BindCharacterRig(characterBody, lArm, rArm, lLeg, rLeg);
        }

        public void BindCharacterRig(GameObject body, Transform lArm = null, Transform rArm = null, Transform lLeg = null, Transform rLeg = null)
        {
            _characterBody = body;
            _leftArm = lArm;
            _rightArm = rArm;
            _leftLeg = lLeg;
            _rightLeg = rLeg;

            if (_characterBody != null)
            {
                _animator = _characterBody.GetComponentInChildren<Animator>();
                _hasAnimator = _animator != null;
            }
            else
            {
                _hasAnimator = false;
            }
        }

        public void ProcessMovement(
            Vector2 moveInput,
            bool sprint,
            bool crouch,
            bool jump,
            Camera cam,
            bool isThirdPerson)
        {
            if (_controller == null) _controller = GetComponent<CharacterController>();

            // 1. Crouch and dimensions
            _crouching = crouch;
            float targetHeight = _crouching ? crouchHeight : standingHeight;
            _controller.height = Mathf.Lerp(_controller.height, targetHeight, Time.deltaTime * 10f);
            _controller.center = new Vector3(0f, _controller.height * 0.5f, 0f);

            // 2. Grounded Check (SphereCast + Controller fallback)
            Vector3 spherePos = new Vector3(transform.position.x, transform.position.y - groundedOffset, transform.position.z);
            bool sphereGrounded = Physics.CheckSphere(spherePos, groundedRadius, groundLayers, QueryTriggerInteraction.Ignore);
            _isGrounded = sphereGrounded || _controller.isGrounded;

            // Landing sound trigger
            if (!_wasGrounded && _isGrounded)
            {
                PlayLandingSound();
            }
            _wasGrounded = _isGrounded;

            // 3. Jump and Gravity
            HandleJumpAndGravity(jump);

            // 4. Movement vector & Target Speed
            float targetSpeed = _crouching ? crouchSpeed : (sprint ? sprintSpeed : walkSpeed);
            if (moveInput == Vector2.zero) targetSpeed = 0.0f;

            float currentHorizontalSpeed = new Vector3(_controller.velocity.x, 0.0f, _controller.velocity.z).magnitude;
            float speedOffset = 0.1f;
            float inputMagnitude = moveInput.magnitude;

            if (currentHorizontalSpeed < targetSpeed - speedOffset || currentHorizontalSpeed > targetSpeed + speedOffset)
            {
                _speed = Mathf.Lerp(currentHorizontalSpeed, targetSpeed * inputMagnitude, Time.deltaTime * speedChangeRate);
                _speed = Mathf.Round(_speed * 1000f) / 1000f;
            }
            else
            {
                _speed = targetSpeed;
            }

            _animationBlend = Mathf.Lerp(_animationBlend, targetSpeed, Time.deltaTime * speedChangeRate);
            if (_animationBlend < 0.01f) _animationBlend = 0f;

            Vector3 moveDirection = Vector3.zero;

            if (isThirdPerson && cam != null)
            {
                // Third Person directional locomotion
                Vector3 inputDirection = new Vector3(moveInput.x, 0.0f, moveInput.y).normalized;

                if (moveInput != Vector2.zero)
                {
                    _targetRotation = Mathf.Atan2(inputDirection.x, inputDirection.z) * Mathf.Rad2Deg + cam.transform.eulerAngles.y;
                    float rotation = Mathf.SmoothDampAngle(transform.eulerAngles.y, _targetRotation, ref _rotationVelocity, rotationSmoothTime);
                    transform.rotation = Quaternion.Euler(0.0f, rotation, 0.0f);

                    if (_characterBody != null)
                    {
                        _characterBody.transform.rotation = Quaternion.Euler(0.0f, rotation, 0.0f);
                    }
                }

                moveDirection = Quaternion.Euler(0.0f, _targetRotation, 0.0f) * Vector3.forward;
                if (moveInput == Vector2.zero) moveDirection = Vector3.zero;
            }
            else
            {
                // First Person directional locomotion
                if (moveInput != Vector2.zero)
                {
                    moveDirection = (transform.right * moveInput.x + transform.forward * moveInput.y).normalized;
                }
            }

            _velocity = moveDirection.normalized * (_speed * Time.deltaTime) + new Vector3(0.0f, _verticalVelocity, 0.0f) * Time.deltaTime;
            _controller.Move(_velocity);

            _isMoving = moveInput.sqrMagnitude > 0.001f && _speed > 0.1f;

            // 5. Update Mecanim Animator or fallback procedural rig
            if (_hasAnimator)
            {
                _animator.SetFloat(AnimIDSpeed, _animationBlend);
                _animator.SetFloat(AnimIDMotionSpeed, inputMagnitude > 0.01f ? 1.0f : 0.0f);
                _animator.SetBool(AnimIDGrounded, _isGrounded);
            }
            else
            {
                // Legacy procedural swing
                if (_isGrounded && _isMoving)
                    _walkCycle += Time.deltaTime * (sprint ? 11f : 7.5f);
                else
                    _walkCycle = 0f;

                AnimateProceduralRig();
            }

            // 6. Footstep audio cadence
            HandleFootstepAudio(sprint);
        }

        private void HandleJumpAndGravity(bool jump)
        {
            if (_isGrounded)
            {
                _fallTimeoutDelta = fallTimeout;

                if (_hasAnimator)
                {
                    _animator.SetBool(AnimIDJump, false);
                    _animator.SetBool(AnimIDFreeFall, false);
                }

                if (_verticalVelocity < 0.0f)
                {
                    _verticalVelocity = -2f;
                }

                // Ballistic Jump
                if (jump && _jumpTimeoutDelta <= 0.0f)
                {
                    _verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);

                    if (_hasAnimator)
                    {
                        _animator.SetBool(AnimIDJump, true);
                    }
                }

                if (_jumpTimeoutDelta >= 0.0f)
                {
                    _jumpTimeoutDelta -= Time.deltaTime;
                }
            }
            else
            {
                _jumpTimeoutDelta = jumpTimeout;

                if (_fallTimeoutDelta >= 0.0f)
                {
                    _fallTimeoutDelta -= Time.deltaTime;
                }
                else if (_hasAnimator)
                {
                    _animator.SetBool(AnimIDFreeFall, true);
                }
            }

            // Linear acceleration due to gravity
            if (_verticalVelocity > terminalVelocity)
            {
                _verticalVelocity += gravity * Time.deltaTime;
            }
        }

        private void HandleFootstepAudio(bool sprint)
        {
            if (!_isGrounded || !_isMoving || footstepAudioClips == null || footstepAudioClips.Length == 0)
            {
                _footstepTimer = 0f;
                return;
            }

            float stepInterval = sprint ? 0.32f : 0.48f;
            _footstepTimer += Time.deltaTime;
            if (_footstepTimer >= stepInterval)
            {
                _footstepTimer = 0f;
                PlayFootstepSound();
            }
        }

        private void PlayFootstepSound()
        {
            if (footstepAudioClips == null || footstepAudioClips.Length == 0) return;
            int idx = Random.Range(0, footstepAudioClips.Length);
            AudioClip clip = footstepAudioClips[idx];
            if (clip != null)
            {
                if (_audioSource != null)
                    _audioSource.PlayOneShot(clip, footstepVolume);
                else
                    AudioSource.PlayClipAtPoint(clip, transform.position, footstepVolume);
            }
        }

        private void PlayLandingSound()
        {
            if (landingAudioClip == null) return;
            if (_audioSource != null)
                _audioSource.PlayOneShot(landingAudioClip, footstepVolume * 1.2f);
            else
                AudioSource.PlayClipAtPoint(landingAudioClip, transform.position, footstepVolume * 1.2f);
        }

        public void Teleport(Vector3 targetPosition)
        {
            if (_controller == null) _controller = GetComponent<CharacterController>();
            _controller.enabled = false;
            transform.position = targetPosition;
            _verticalVelocity = 0f;
            _controller.enabled = true;
        }

        private void AnimateProceduralRig()
        {
            if (_characterBody == null || !_characterBody.activeSelf) return;

            bool isWalking = _walkCycle > 0f;
            float swing = isWalking ? Mathf.Sin(_walkCycle) * 32f : 0f;

            if (_leftArm != null)
                _leftArm.localRotation = Quaternion.Slerp(_leftArm.localRotation, Quaternion.Euler(swing, 0f, 0f), Time.deltaTime * 15f);
            if (_rightArm != null)
                _rightArm.localRotation = Quaternion.Slerp(_rightArm.localRotation, Quaternion.Euler(-swing, 0f, 0f), Time.deltaTime * 15f);
            if (_leftLeg != null)
                _leftLeg.localRotation = Quaternion.Slerp(_leftLeg.localRotation, Quaternion.Euler(-swing, 0f, 0f), Time.deltaTime * 15f);
            if (_rightLeg != null)
                _rightLeg.localRotation = Quaternion.Slerp(_rightLeg.localRotation, Quaternion.Euler(swing, 0f, 0f), Time.deltaTime * 15f);

            float scaleY = _crouching ? 0.68f : 1.0f;
            _characterBody.transform.localScale = Vector3.Lerp(
                _characterBody.transform.localScale, new Vector3(1f, scaleY, 1f), Time.deltaTime * 10f);
        }
    }
}

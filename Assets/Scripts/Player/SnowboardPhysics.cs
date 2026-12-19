using UnityEngine;
using Shredsquatch.Core;
using Shredsquatch.Tricks;

namespace Shredsquatch.Player
{
    public class SnowboardPhysics : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private CharacterController _controller;
        [SerializeField] private PlayerInput _input;

        [Header("Movement Settings")]
        [SerializeField] private float _gravity = 20f;
        [SerializeField] private float _slopeAcceleration = 15f;
        [SerializeField] private float _maxSpeed = 120f;            // km/h
        [SerializeField] private float _turnSpeed = 100f;
        [SerializeField] private float _tuckSpeedBonus = 1.5f;
        [SerializeField] private float _brakeStrength = 0.5f;
        [SerializeField] private float _groundStickSpeed = 5f;      // m/s pressed into the slope while grounded
        [Tooltip("Furthest the rider can face away from straight downhill (+Z), in degrees either side.")]
        [SerializeField] private float _maxHeadingAngle = 80f;

        [Header("Ground Detection")]
        [SerializeField] private float _groundCheckDistance = 0.5f;
        [SerializeField] private LayerMask _groundMask;

        private const float KmhToMs = 1f / 3.6f;

        // State (speeds are metres per second; Constants.Speed values are km/h)
        private Vector3 _velocity;
        private float _currentSpeed;
        private float _currentLeanAngle;
        private bool _isGrounded;
        private bool _isInPowder;
        private bool _isJumping;
        private Vector3 _groundNormal = Vector3.up;
        private float _carveBoostAccumulator;

        // Park boxes: the heading lock lives here so it heals itself from the ground ray every frame
        private GrindSurface _groundSurface;   // GrindSurface owning the collider under the ground ray
        private GrindSurface _lockedSurface;   // box the heading lock currently holds
        private bool _boxLocked;

        // Public properties
        public float CurrentSpeed => _currentSpeed;
        public float CurrentSpeedKmh => _currentSpeed * 3.6f;
        public bool IsGrounded => _isGrounded;
        public bool IsInPowder => _isInPowder;
        public float LeanAngle => _currentLeanAngle;
        public Vector3 Velocity => _velocity;
        public float Gravity => _gravity;

        /// <summary>True while still climbing after a jump (the ground ray is not consulted).</summary>
        public bool IsRising => _isJumping && _velocity.y > 0f;

        /// <summary>Collider under the ground ray; null when airborne or rising.</summary>
        public Collider GroundCollider { get; private set; }

        /// <summary>The park box the heading is locked to, or null when not riding one.</summary>
        public GrindSurface CurrentGrindSurface => _boxLocked ? _lockedSurface : null;

        /// <summary>
        /// While true (ragdoll / recovery) no acceleration or steering is applied.
        /// Gravity and ground contact keep running so the rider stays on the slope.
        /// </summary>
        public bool MovementLocked { get; set; }

        /// <summary>
        /// Extra velocity (m/s) from outside the rider, added to every move: Storm Mode's gusts.
        /// Whoever sets it must keep it current and zero it when done. Cleared by ResetMotion.
        /// </summary>
        public Vector3 ExternalVelocity { get; set; }

        /// <summary>How icy the ground underfoot is: 0 on snow, 1 on the glacier's bare ice (less grip).</summary>
        public float IceAmount { get; private set; }

        // Events
        public event System.Action OnCrash;
        public event System.Action OnEdgeCatch;
        public event System.Action<float> OnHeadingCorrected;   // degrees the heading was snapped by
        public event System.Action BeforeMove;     // after ground check + steering, before gravity and the move
        public event System.Action OnMotionReset;  // raised by ResetMotion (teleport, run start, recovery)

        private float MaxSpeedMs => _maxSpeed * KmhToMs;

        private void Awake()
        {
            if (_controller == null) _controller = GetComponent<CharacterController>();
            if (_input == null) _input = GetComponent<PlayerInput>();

            // Default ground mask to Everything if not configured
            if (_groundMask == 0) _groundMask = ~0;
        }

        private void Update()
        {
            if (GameManager.Instance?.CurrentState != GameState.Playing)
                return;

            CheckGround();
            KeepHeadingDownhill();

            if (!MovementLocked)
            {
                HandleMovement();
                HandleCarving();
            }

            // Grounded state is fresh here, so ramp lips can launch the rider before this frame's move
            BeforeMove?.Invoke();

            ApplyGravity();
            MovePlayer();

            // Update max speed tracking
            GameManager.Instance?.UpdateMaxSpeed(CurrentSpeedKmh);
        }

        private void CheckGround()
        {
            // While still rising from a jump, don't re-ground: the ray would catch the
            // slope we just left and cancel the jump on the very next frame.
            if (_isJumping)
            {
                if (_velocity.y > 0f)
                {
                    _isGrounded = false;
                    _groundNormal = Vector3.up;
                    ClearGroundSurface();
                    return;
                }
                _isJumping = false;
            }

            // Trigger volumes (ramp zones, rails, coins) must never act as an invisible floor
            RaycastHit hit;
            _isGrounded = Physics.Raycast(
                transform.position + Vector3.up * 0.1f,
                Vector3.down,
                out hit,
                _groundCheckDistance + 0.1f,
                _groundMask,
                QueryTriggerInteraction.Ignore
            );

            if (_isGrounded)
            {
                _groundNormal = hit.normal;

                // Check for powder (could be a tag or layer)
                _isInPowder = hit.collider.CompareTag("Powder");

                // Only look the box up when the surface underfoot changes
                if (hit.collider != GroundCollider)
                {
                    GroundCollider = hit.collider;
                    _groundSurface = hit.collider.GetComponentInParent<GrindSurface>();
                }
            }
            else
            {
                _groundNormal = Vector3.up;
                ClearGroundSurface();
            }

            UpdateBoxLock();
        }

        private void ClearGroundSurface()
        {
            GroundCollider = null;
            _groundSurface = null;
            _boxLocked = false;
            _lockedSurface = null;
        }

        /// <summary>
        /// Engage the heading lock when riding onto a box near its axis and roughly along it;
        /// once engaged, hold it until the rider drifts clearly off the side.
        /// </summary>
        private void UpdateBoxLock()
        {
            if (_groundSurface == null)
            {
                _boxLocked = false;
                _lockedSurface = null;
                return;
            }

            float lateral = Mathf.Abs(_groundSurface.LateralOffset(transform.position));

            if (_boxLocked && _lockedSurface == _groundSurface)
            {
                if (lateral > Constants.Box.LockHalfWidth + Constants.Box.LockReleaseMargin)
                {
                    _boxLocked = false;
                    _lockedSurface = null;
                }
                return;
            }

            float yaw = Mathf.DeltaAngle(0f, transform.eulerAngles.y);
            bool engage = lateral <= Constants.Box.LockHalfWidth
                && Mathf.Abs(Mathf.DeltaAngle(yaw, _groundSurface.AxisYaw)) <= Constants.Box.LockMaxEntryAngle;

            _boxLocked = engage;
            _lockedSurface = engage ? _groundSurface : null;
        }

        /// <summary>
        /// The mountain only descends toward +Z, and grounded velocity follows the rider's facing.
        /// Landing a 180 (spins rotate the rider in the air) would otherwise send them back uphill
        /// at full speed straight into the Sasquatch, and steering could turn them around too.
        /// Landing facing uphill means riding away switch, so turn the stance around, then keep
        /// the heading within the downhill arc.
        /// </summary>
        private void KeepHeadingDownhill()
        {
            if (!_isGrounded) return;

            Vector3 euler = transform.eulerAngles;
            float yaw = Mathf.DeltaAngle(0f, euler.y);
            float heading = yaw;

            if (Mathf.Abs(heading) > 90f)
            {
                heading = Mathf.DeltaAngle(0f, heading + 180f);
            }

            heading = Mathf.Clamp(heading, -_maxHeadingAngle, _maxHeadingAngle);

            if (!Mathf.Approximately(heading, yaw))
            {
                euler.y = heading;
                transform.eulerAngles = euler;
                OnHeadingCorrected?.Invoke(Mathf.DeltaAngle(yaw, heading));
            }
        }

        private void HandleMovement()
        {
            if (!_isGrounded) return;

            // Base acceleration from slope steepness
            float slopeAngle = Vector3.Angle(_groundNormal, Vector3.up);
            float slopeAccel = slopeAngle * _slopeAcceleration * 0.01f;

            // Apply tuck bonus
            if (_input.IsTucking)
            {
                slopeAccel *= _tuckSpeedBonus;
            }

            // Apply brake
            if (_input.IsBraking)
            {
                slopeAccel -= _brakeStrength * _currentSpeed;
            }

            // Apply powder drag
            if (_isInPowder)
            {
                slopeAccel *= Constants.Speed.PowderDrag;
            }

            // Update speed
            _currentSpeed += slopeAccel * Time.deltaTime;
            _currentSpeed = Mathf.Clamp(_currentSpeed, 0, MaxSpeedMs);

            // Determine target speed range based on state (constants are km/h)
            float targetMaxSpeed = (_input.IsTucking ? Constants.Speed.TuckMax : Constants.Speed.Cruise) * KmhToMs;
            if (_currentSpeed > targetMaxSpeed && !_input.IsTucking)
            {
                _currentSpeed = Mathf.Lerp(_currentSpeed, targetMaxSpeed, Time.deltaTime * 0.5f);
            }
        }

        private void HandleCarving()
        {
            if (!_isGrounded) return;

            if (_boxLocked && _lockedSurface != null)
            {
                // On a box the heading follows the box axis; steer input only drives RailGrindController's balance game.
                float yaw = Mathf.DeltaAngle(0f, transform.eulerAngles.y);
                float newYaw = Mathf.MoveTowardsAngle(yaw, _lockedSurface.AxisYaw, Constants.Box.HeadingSnapRate * Time.deltaTime);
                transform.rotation = Quaternion.Euler(0f, newYaw, 0f);

                // Flatten off the edge; RiderAnimator sets the board's lean from LeanAngle
                _currentLeanAngle = Mathf.Lerp(_currentLeanAngle, 0f, Time.deltaTime * 5f);

                _carveBoostAccumulator = 0f;
                return;
            }

            float steerInput = _input.SteerInput;

            // Update lean angle
            float targetLean = steerInput * Constants.Carving.CarveMaxAngle;
            _currentLeanAngle = Mathf.Lerp(_currentLeanAngle, targetLean, Time.deltaTime * 5f);

            // Apply turn (RiderAnimator puts the board on edge from LeanAngle)
            float turnAmount = steerInput * _turnSpeed * Time.deltaTime;
            transform.Rotate(0, turnAmount, 0);

            // Check for edge catch (at or above threshold)
            float absLean = Mathf.Abs(_currentLeanAngle);
            if (absLean >= Constants.Carving.EdgeCatchAngle)
            {
                TriggerEdgeCatch();
                return;
            }

            // Apply carve boost (in the carve zone, up to and including max carve angle)
            if (absLean >= Constants.Carving.CarveMinAngle && absLean <= Constants.Carving.CarveMaxAngle)
            {
                _carveBoostAccumulator += Time.deltaTime;
                if (_carveBoostAccumulator >= 1f)
                {
                    _currentSpeed += Constants.Speed.CarveBoost * KmhToMs;
                    _carveBoostAccumulator = 0f;
                }
            }
            else
            {
                _carveBoostAccumulator = 0f;
            }
        }

        private void ApplyGravity()
        {
            if (_isGrounded)
            {
                // Follow the slope, and press into it so the controller stays in contact
                Vector3 desired = transform.forward * _currentSpeed;

                if (_boxLocked && _lockedSurface != null)
                {
                    // Slide along the box axis and steer back toward its centre line
                    float lateral = _lockedSurface.LateralOffset(transform.position);
                    float side = Mathf.Clamp(-Constants.Box.CentringGain * lateral,
                        -Constants.Box.CentringMaxSpeed, Constants.Box.CentringMaxSpeed);
                    desired = _lockedSurface.AxisFlat * _currentSpeed + _lockedSurface.RightFlat * side;
                }

                _velocity = Vector3.ProjectOnPlane(desired, _groundNormal);
                _velocity.y -= _groundStickSpeed;
            }
            else
            {
                // Apply gravity when airborne
                _velocity.y -= _gravity * Time.deltaTime;
            }
        }

        private void MovePlayer()
        {
            Vector3 motion = (_velocity + ExternalVelocity) * Time.deltaTime;
            if (_controller != null && _controller.enabled)
            {
                _controller.Move(motion);
            }
            else
            {
                transform.position += motion;
            }
        }

        public void ApplyJumpForce(float force)
        {
            _isGrounded = false;
            _isJumping = true;

            // Leave at full heading speed (transform.forward is always horizontal): the slope-projected
            // grounded velocity lost cos^2 of the deck angle.
            _velocity = transform.forward * _currentSpeed;
            _velocity.y = force;

            ClearGroundSurface();
        }

        public void ApplyBoost(float speedBoost)
        {
            _currentSpeed = Mathf.Clamp(_currentSpeed + speedBoost, 0f, MaxSpeedMs * 1.5f);
        }

        public void TriggerCrash(Vector3 impactPoint, float impactSpeed)
        {
            _currentSpeed = 0;
            _velocity = Vector3.zero;
            _isJumping = false;
            OnCrash?.Invoke();
        }

        private void TriggerEdgeCatch()
        {
            _currentSpeed *= 0.5f;
            _currentLeanAngle = 0;
            OnEdgeCatch?.Invoke();
        }

        public void SetSpeedAfterRecovery()
        {
            _currentSpeed = Constants.Speed.WipeoutRecovery * KmhToMs;
        }

        /// <summary>
        /// Zero all motion state (used when the rider is teleported, e.g. at run start).
        /// </summary>
        public void ResetMotion()
        {
            _velocity = Vector3.zero;
            _currentSpeed = 0f;
            _currentLeanAngle = 0f;
            _carveBoostAccumulator = 0f;
            _isJumping = false;
            _isGrounded = false;
            _groundNormal = Vector3.up;
            MovementLocked = false;
            ExternalVelocity = Vector3.zero;
            ClearGroundSurface();

            OnMotionReset?.Invoke();
        }
    }
}

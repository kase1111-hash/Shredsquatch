using UnityEngine;
using System.Collections;
using Shredsquatch.Core;

namespace Shredsquatch.Player
{
    public class CrashHandler : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private SnowboardPhysics _physics;
        [SerializeField] private Animator _animator;
        [SerializeField] private Collider _playerCollider;

        [Header("Ragdoll")]
        [SerializeField] private Rigidbody[] _ragdollBodies;
        [SerializeField] private Collider[] _ragdollColliders;

        [Header("Effects")]
        [SerializeField] private ParticleSystem _powderSprayPrefab;

        private PlayerController _player;   // puts the rider on open snow before they get up

        // State
        private bool _isInRagdoll;
        private bool _isRecovering;
        private bool _isInvincible;
        private float _tumbleDistance;
        private float _lastGrazeTime = -10f;

        private const float GrazeCooldown = 0.75f;

        // Properties
        public bool IsInRagdoll => _isInRagdoll;
        public bool IsRecovering => _isRecovering;
        public bool IsInvincible => _isInvincible;

        // Falling into a crevasse: nothing to hit and nothing to land on, only the end of the run
        private bool InCrevasse => _physics != null && _physics.InCrevasse;

        // Events
        public event System.Action OnRagdollStart;
        public event System.Action OnRagdollEnd;
        public event System.Action OnRecoveryComplete;
        public event System.Action OnGraze;   // brushed an obstacle below crash speed

        // The new wipeout (workstream F). Until F lands these read the old state and the new
        // events are never raised.

        /// <summary>Down or getting up: IsInRagdoll || IsRecovering.</summary>
        public bool IsDown => _isInRagdoll || _isRecovering;

        /// <summary>
        /// True when a hit would put the rider down: not down, not getting up, not invincible, not in
        /// a crevasse. Traffic, plows, lift chairs and rockfall check this before playing a hit.
        /// </summary>
        public bool Vulnerable => !_isInRagdoll && !_isRecovering && !_isInvincible && !InCrevasse;

        /// <summary>Where the wipeout is. Stub: Tumble while down, GetUp while recovering, else None.</summary>
        public WipeoutPhase Phase => _isInRagdoll ? WipeoutPhase.Tumble : (_isRecovering ? WipeoutPhase.GetUp : WipeoutPhase.None);

        /// <summary>0-1 through the current phase; 0 when not down. Stub: 0.</summary>
        public float PhaseProgress => 0f;

#pragma warning disable CS0067 // raised once the new wipeout is in (workstream F)
        /// <summary>The body came to rest: where it lies (world), and the slide's direction (world, flat). Not raised yet.</summary>
        public event System.Action<Vector3, Vector3> OnSlideStopped;

        /// <summary>The get-up starts (the same moment as OnRagdollEnd). Not raised yet.</summary>
        public event System.Action OnGetUpStart;
#pragma warning restore CS0067

        private void Awake()
        {
            if (_physics == null) _physics = GetComponent<SnowboardPhysics>();
            _player = GetComponent<PlayerController>();
        }

        private void Start()
        {
            // Disable ragdoll at start
            SetRagdollActive(false);

            if (_physics != null)
            {
                _physics.OnCrash += HandleCrash;
                _physics.OnEdgeCatch += HandleEdgeCatch;
                _physics.OnMotionReset += HandleMotionReset;
            }
        }

        private void OnDestroy()
        {
            if (_physics != null)
            {
                _physics.OnCrash -= HandleCrash;
                _physics.OnEdgeCatch -= HandleEdgeCatch;
                _physics.OnMotionReset -= HandleMotionReset;
            }
        }

        /// <summary>
        /// Teleport, run start or recovery: a wipeout from before must not play out in the new
        /// place. Without this, restarting while down replayed the tumble at the start line and
        /// then snapped the new run to recovery speed.
        /// </summary>
        private void HandleMotionReset()
        {
            StopAllCoroutines();

            bool wasDown = _isInRagdoll;
            _isInRagdoll = false;
            _isRecovering = false;
            _isInvincible = false;
            _lastGrazeTime = -10f;

            SetRagdollActive(false);
            if (_animator != null) _animator.enabled = true;

            if (wasDown) OnRagdollEnd?.Invoke();
        }

        public void HandleCollision(Collision collision, float currentSpeed)
        {
            if (collision == null || collision.contactCount == 0) return;
            HandleObstacleHit(collision.gameObject, collision.GetContact(0).point, currentSpeed);
        }

        /// <summary>
        /// Shared obstacle-impact logic for rigidbody collisions and CharacterController hits.
        /// </summary>
        public void HandleObstacleHit(GameObject obstacle, Vector3 contactPoint, float currentSpeed)
        {
            if (_isInvincible || _isInRagdoll || _isRecovering || InCrevasse) return;
            if (obstacle == null || !IsObstacle(obstacle)) return;

            float speedKmh = currentSpeed * 3.6f;

            if (speedKmh > Constants.Speed.CrashThreshold)
            {
                // Full ragdoll, then stop the board (OnCrash also ends the trick combo)
                StartCoroutine(RagdollSequence(speedKmh, contactPoint));
                _physics.TriggerCrash(contactPoint, currentSpeed);
            }
            else
            {
                // Powder spray, minor slow (rate-limited: controller hits repeat every frame)
                if (Time.time - _lastGrazeTime < GrazeCooldown) return;
                _lastGrazeTime = Time.time;

                TriggerPowderSpray(contactPoint);
                _physics.ApplyBoost(-20f / 3.6f); // -20 km/h
                OnGraze?.Invoke();
            }
        }

        /// <summary>
        /// Wipe the rider out from something that never touches the CharacterController (an
        /// Avalanche boulder catching them from behind). Returns false if they were already down
        /// or still invincible.
        /// </summary>
        public bool Knockdown(Vector3 impactPoint, float impactSpeedKmh)
        {
            if (_isInvincible || _isInRagdoll || _isRecovering || _physics == null || InCrevasse) return false;

            // Same order as an obstacle hit: start the tumble, then stop the board
            StartCoroutine(RagdollSequence(Mathf.Max(impactSpeedKmh, Constants.Speed.CrashThreshold), impactPoint));
            _physics.TriggerCrash(impactPoint, _physics.CurrentSpeed);
            return true;
        }

        /// <summary>
        /// Knock the rider down, thrown along push (world, any length; y ignored). impactSpeedKmh
        /// is floored at 50. False (and nothing happens) when not Vulnerable. Stub: the two-argument
        /// Knockdown, push unused.
        /// </summary>
        public bool Knockdown(Vector3 impactPoint, float impactSpeedKmh, Vector3 push)
        {
            return Knockdown(impactPoint, impactSpeedKmh);
        }

        /// <summary>
        /// A landing too far off: the rider tumbles by the larger error (tilt + forward, yaw +
        /// clockwise from above). travel: the way the rider was moving on touchdown (world). False
        /// when not Vulnerable: score it as sketchy then. Stub: does nothing and returns false.
        /// </summary>
        public bool LandingCrash(Vector3 travel, float yawErrorDeg, float tiltErrorDeg)
        {
            return false;
        }

        private static bool IsObstacle(GameObject obj)
        {
            if (obj.CompareTag("Tree") || obj.CompareTag("Rock")) return true;

            // Colliders are sometimes on a child of the tagged prefab root
            Transform parent = obj.transform.parent;
            return parent != null && (parent.CompareTag("Tree") || parent.CompareTag("Rock"));
        }

        public void HandleBadLanding(float angleOff)
        {
            if (_isInvincible || _isInRagdoll || _isRecovering || InCrevasse) return;

            if (angleOff > Constants.Jump.LandingAngleMax)
            {
                // Perpendicular landing = crash
                StartCoroutine(RagdollSequence(_physics.CurrentSpeedKmh, transform.position));
            }
            else if (angleOff > Constants.Jump.LandingAngleClean)
            {
                // Stumble
                _physics.ApplyBoost(-30f / 3.6f); // -30 km/h
                TriggerStumble();
            }
        }

        private void HandleCrash()
        {
            if (!_isInRagdoll && !_isInvincible && !InCrevasse)
            {
                StartCoroutine(RagdollSequence(_physics.CurrentSpeedKmh, transform.position));
            }
        }

        private void HandleEdgeCatch()
        {
            if (!_isInRagdoll && !_isInvincible && !InCrevasse)
            {
                // Half ragdoll time for edge catch
                StartCoroutine(RagdollSequence(_physics.CurrentSpeedKmh * 0.5f, transform.position, true));
            }
        }

        private IEnumerator RagdollSequence(float speedKmh, Vector3 impactPoint, bool isEdgeCatch = false)
        {
            _isInRagdoll = true;
            if (_physics != null) _physics.MovementLocked = true;

            // Every wipeout comes through here (obstacles, bad landings, edge catches, boulders),
            // so this is where the run's no-crash streak is broken
            GameManager.Instance?.RecordWipeout();
            OnRagdollStart?.Invoke();

            // Disable normal controls
            if (_animator != null)
            {
                _animator.enabled = false;
            }

            // Enable ragdoll physics
            SetRagdollActive(true);

            // Apply impact force
            Vector3 impactDirection = (transform.position - impactPoint).normalized + Vector3.up * 0.5f;
            float impactForce = speedKmh * 10f;

            if (_ragdollBodies != null)
            {
                foreach (var rb in _ragdollBodies)
                {
                    if (rb != null)
                    {
                        rb.AddForce(impactDirection * impactForce, ForceMode.Impulse);
                    }
                }
            }

            // Calculate tumble distance
            float speedRatio = Mathf.InverseLerp(50f, 100f, speedKmh);
            _tumbleDistance = Mathf.Lerp(
                Constants.Crash.TumbleDistanceBase,
                Constants.Crash.TumbleDistanceMax,
                speedRatio
            );

            // Ragdoll duration
            float ragdollTime = Mathf.Lerp(
                Constants.Crash.RagdollMinDuration,
                Constants.Crash.RagdollMaxDuration,
                speedRatio
            );

            if (isEdgeCatch)
            {
                ragdollTime *= 0.5f;
            }

            yield return new WaitForSeconds(ragdollTime);

            // Tumbled into a crevasse meanwhile: nobody gets up down there (the run is ending)
            if (InCrevasse) yield break;

            // Get up on open snow, never on a rock, a trunk, a roof or a couloir wall (decision 6). The move
            // is not a motion reset, so this coroutine carries on into the recovery
            if (_player != null) _player.StandOnOpenSnow();

            // End ragdoll
            SetRagdollActive(false);
            _isInRagdoll = false;
            OnRagdollEnd?.Invoke();

            // Start recovery
            yield return StartCoroutine(RecoverySequence());
        }

        private IEnumerator RecoverySequence()
        {
            _isRecovering = true;

            // Re-enable animator
            if (_animator != null)
            {
                _animator.enabled = true;
                _animator.SetTrigger("StandUp");
            }

            yield return new WaitForSeconds(Constants.Crash.RecoveryTime);

            _isRecovering = false;

            // Never hand the controls back halfway down a crevasse
            if (InCrevasse) yield break;

            _physics.MovementLocked = false;
            _physics.SetSpeedAfterRecovery();

            // Grant invincibility
            _isInvincible = true;
            OnRecoveryComplete?.Invoke();

            yield return new WaitForSeconds(Constants.Crash.InvincibilityTime);

            _isInvincible = false;
        }

        private void SetRagdollActive(bool active)
        {
            if (_ragdollBodies == null) return;

            foreach (var rb in _ragdollBodies)
            {
                if (rb != null)
                {
                    rb.isKinematic = !active;
                }
            }

            if (_ragdollColliders != null)
            {
                foreach (var col in _ragdollColliders)
                {
                    if (col != null)
                    {
                        col.enabled = active;
                    }
                }
            }

            // Toggle main collider opposite
            if (_playerCollider != null)
            {
                _playerCollider.enabled = !active;
            }
        }

        private void TriggerPowderSpray(Vector3 position)
        {
            // Spawn powder particle effect
            if (_powderSprayPrefab != null)
            {
                ParticleSystem spray = Instantiate(_powderSprayPrefab, position, Quaternion.identity);
                spray.Play();
                Destroy(spray.gameObject, spray.main.duration + spray.main.startLifetime.constantMax);
            }

            // Trigger near-miss feedback (screen shake + haptics)
            if (GameFeedback.Instance != null)
            {
                GameFeedback.Instance.TriggerNearMiss();
            }
        }

        private void TriggerStumble()
        {
            if (_animator != null)
            {
                _animator.SetTrigger("Stumble");
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            HandleCollision(collision, _physics.CurrentSpeed);
        }

        // The rider moves with a CharacterController, which reports contacts here
        // rather than through OnCollisionEnter.
        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (_physics == null || hit.gameObject == null) return;
            HandleObstacleHit(hit.gameObject, hit.point, _physics.CurrentSpeed);
        }
    }
}

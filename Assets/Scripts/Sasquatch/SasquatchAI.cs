using UnityEngine;
using UnityEngine.AI;
using Shredsquatch.Core;
using Shredsquatch.Throwing;

namespace Shredsquatch.Sasquatch
{
    public class SasquatchAI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform _player;
        [SerializeField] private NavMeshAgent _agent;
        [SerializeField] private Animator _animator;
        [SerializeField] private AudioSource _roarAudio;

        // Cached component references
        private Player.SnowboardPhysics _playerPhysics;
        private Player.PlayerController _playerController;
        private Player.CrevasseWatcher _playerCrevasse;     // added to the rider after the rest: looked up lazily
        private float _nextCrevasseLookup;

        [Header("Chase Settings")]
        [SerializeField] private float _baseSpeed = 25f;          // m/s (90 km/h)
        [SerializeField] private float _targetDistance = 400f;
        [SerializeField] private float _catchDistance = 3f;

        [Header("Visual")]
        [SerializeField] private GameObject _eyeGlowLeft;
        [SerializeField] private GameObject _eyeGlowRight;
        [SerializeField] private ParticleSystem _snowTrail;

        [Header("Proximity Audio")]
        [SerializeField] private AudioSource _proximityAudio;
        [SerializeField] private float _proximityMaxDistance = 300f;
        [SerializeField] private float _proximityFullVolume = 0.8f;

        // State
        private bool _isActive;
        private bool _hasSpawned;
        private float _currentDistance = float.MaxValue;   // nowhere near until it has spawned
        private float _currentSpeed;
        private bool _isRepelled;
        private float _repelTimer;

        // Rubber-band state
        private float _rubberBandMultiplier = 1f;
        private float _smoothedPlayerSpeed;

        // Ground following for the direct-movement fallback (no NavMesh on procedural terrain)
        private int _groundMask;

        // A snowball or a pellet in the face dazes it for a moment (then it shrugs hits off for a while)
        private readonly StunWindow _stun = new StunWindow(Constants.Targets.StunImmunitySeconds);
        private Vector3 _velocity;

        private const float StunSpeedKept = 0.2f;   // knocked off its stride at once...
        private const float StunStopRate = 8f;      // ...and down to a standstill fast
        private const float ChaseRate = 2f;         // how quickly it gets back up to speed
        private const float TopOfHeadHeight = 3.5f; // just over its head, metres above its feet
        private const float BreathFadeRate = 4f;    // volume per second: its breathing is gone a moment after the rider drops into a crevasse

        // Properties
        public bool IsActive => _isActive;
        public bool IsRepelled => _isRepelled;
        public float DistanceToPlayer => _currentDistance;
        public float CurrentSpeed => _currentSpeed * 3.6f; // km/h

        /// <summary>How it is moving right now, m/s (zero unless it is on the hunt): throws lead it by this.</summary>
        public Vector3 Velocity => _isActive ? _velocity : Vector3.zero;

        /// <summary>A point just above its head, where the points for a stun pop up.</summary>
        public Vector3 TopOfHead => transform.position + Vector3.up * TopOfHeadHeight;

        /// <summary>How dazed it looks, 0 to 1: comes on fast with a stun, eases off as it comes round.</summary>
        public float Daze => _stun.Daze;

        // Events
        public event System.Action OnSpawn;
        public event System.Action OnCatchPlayer;
        public event System.Action<float> OnDistanceChanged;

        private void Awake()
        {
            _groundMask = LayerMask.GetMask("Ground");
            if (_groundMask == 0) _groundMask = ~0;

            // The run, roar and lunge are procedural; make sure every Sasquatch has them
            if (GetComponent<SasquatchAnimator>() == null)
            {
                gameObject.AddComponent<SasquatchAnimator>();
            }

            // ...and wears the skin picked in Settings
            if (GetComponent<SasquatchSkinManager>() == null)
            {
                gameObject.AddComponent<SasquatchSkinManager>();
            }

            // Wire audio sources for procedural Sasquatch
            var sources = GetComponents<AudioSource>();
            if (_roarAudio == null && sources.Length > 0)
                _roarAudio = sources[0];
            if (_proximityAudio == null && sources.Length > 1)
                _proximityAudio = sources[1];
            // Create proximity source if missing
            if (_proximityAudio == null)
            {
                _proximityAudio = gameObject.AddComponent<AudioSource>();
                _proximityAudio.loop = true;
                _proximityAudio.playOnAwake = false;
                _proximityAudio.spatialBlend = 1f;
                _proximityAudio.volume = 0f;
            }
        }

        private void Start()
        {
            // Hide until spawn
            gameObject.SetActive(false);

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnDistanceChanged += CheckSpawnCondition;
                GameManager.Instance.OnRunStarted += Reset;
                GameManager.Instance.OnStateChanged += HandleStateChanged;
            }
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnDistanceChanged -= CheckSpawnCondition;
                GameManager.Instance.OnRunStarted -= Reset;
                GameManager.Instance.OnStateChanged -= HandleStateChanged;
            }
        }

        /// <summary>
        /// The hunt only exists inside a run. A run can end without a catch (the player quits
        /// from the pause menu); without this it kept running at the parked rider and "caught"
        /// them on the results screen or the title.
        /// </summary>
        private void HandleStateChanged(GameState state)
        {
            switch (state)
            {
                case GameState.GameOver:
                    // Caught or not, it stops where it stands behind the results
                    _isActive = false;
                    if (_proximityAudio != null && _proximityAudio.isPlaying) _proximityAudio.Pause();
                    break;

                case GameState.Paused:
                    // Its breathing stops with everything else; UpdateVisuals starts it again
                    if (_proximityAudio != null && _proximityAudio.isPlaying) _proximityAudio.Pause();
                    break;

                case GameState.MainMenu:
                    Reset();
                    break;
            }
        }

        private void Update()
        {
            if (!_isActive) return;

            // Frozen while paused: it must not close in, or keep reporting its distance (which
            // drives the rumble and the camera shake), under the pause menu
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing) return;

            UpdateDistance();
            UpdateRubberBand();
            UpdateMovement();
            CheckCatch();
            UpdateVisuals();
            UpdateRepellent();
            _stun.Tick(Time.deltaTime);
        }

        private void CheckSpawnCondition(float distanceKm)
        {
            if (_hasSpawned) return;

            if (distanceKm >= Constants.Sasquatch.SpawnDistance)
            {
                Spawn();
            }
        }

        private void Spawn()
        {
            if (_player == null) return;

            _hasSpawned = true;
            _isActive = true;
            gameObject.SetActive(true);

            // Spawn uphill from player (negative Z direction, since the player travels +Z downhill).
            // Using the world Z-axis instead of _player.forward prevents the Sasquatch from
            // spawning beside or in front of the player when they are mid-carve.
            Vector3 spawnPos = _player.position - Vector3.forward * 800f;
            spawnPos.y = SampleGroundHeight(spawnPos, _player.position.y);
            transform.position = spawnPos;
            LookAtPlayerHorizontally();

            // Known before anyone is told it has appeared: listeners read the distance at once
            _currentDistance = Vector3.Distance(transform.position, _player.position);

            // Dramatic entrance
            PlayRoar();

            if (_animator != null)
            {
                _animator.SetTrigger("Spawn");
            }

            OnSpawn?.Invoke();

            Debug.Log("Sasquatch has spawned!");
        }

        private void UpdateDistance()
        {
            if (_player == null) return;

            _currentDistance = Vector3.Distance(transform.position, _player.position);
            OnDistanceChanged?.Invoke(_currentDistance);
        }

        private void UpdateRubberBand()
        {
            if (_player == null) return;

            // Cache player physics component if needed
            if (_playerPhysics == null)
            {
                _playerPhysics = _player.GetComponent<Player.SnowboardPhysics>();
            }

            // Get player speed from SnowboardPhysics (smoothed to avoid jitter)
            float playerSpeed = _playerPhysics != null ? _playerPhysics.CurrentSpeed : 0f;
            _smoothedPlayerSpeed = Mathf.Lerp(_smoothedPlayerSpeed, playerSpeed, Time.deltaTime * 2f);

            // Rubber-band based on distance
            if (_currentDistance > Constants.Sasquatch.FarThreshold)
            {
                // Player is far ahead - speed up
                _rubberBandMultiplier = Constants.Sasquatch.BurstSpeedMod;
            }
            else if (_currentDistance < Constants.Sasquatch.CloseThreshold)
            {
                // Player is close - slow down slightly
                _rubberBandMultiplier = Constants.Sasquatch.TiredSpeedMod;
            }
            else
            {
                // In target range - match player roughly
                _rubberBandMultiplier = 1f;
            }

            // If player crashed, speed up more
            if (_playerController == null) _playerController = _player.GetComponent<Player.PlayerController>();
            if (_playerController != null && _playerController.IsInRagdoll())
            {
                _rubberBandMultiplier = Constants.Sasquatch.BurstSpeedMod * 1.2f;
            }
        }

        private void UpdateMovement()
        {
            if (_player == null) return;

            // Calculate speed. Its pace follows the steepness as a board's top speed does (decision 13):
            // a wipeout costs about what it does on the bunny grade
            float targetSpeed = _baseSpeed * _rubberBandMultiplier
                * Shredsquatch.Player.BoardSpeed.ChasePace((float)Shredsquatch.Terrain.CourseMap.Grade(transform.position.z));

            if (_isRepelled)
            {
                targetSpeed *= Constants.Powerup.RepellentSlowdown;
            }

            // Dazed, it stops in its tracks
            bool stunned = _stun.IsStunned;
            if (stunned) targetSpeed = 0f;

            _currentSpeed = Mathf.Lerp(_currentSpeed, targetSpeed, Time.deltaTime * (stunned ? StunStopRate : ChaseRate));

            // Move toward player
            if (_agent != null && _agent.isOnNavMesh)
            {
                _agent.speed = _currentSpeed;
                _agent.SetDestination(_player.position);
                _velocity = _agent.velocity;
            }
            else
            {
                // Fallback: direct movement along the ground toward the player
                Vector3 from = transform.position;
                Vector3 toPlayer = _player.position - from;
                toPlayer.y = 0f;
                Vector3 direction = toPlayer.sqrMagnitude > 0.0001f ? toPlayer.normalized : Vector3.forward;
                Vector3 next = from + direction * _currentSpeed * Time.deltaTime;
                next.y = SampleGroundHeight(next, from.y);
                transform.position = next;
                LookAtPlayerHorizontally();

                if (Time.deltaTime > 0f) _velocity = (next - from) / Time.deltaTime;
            }

            // Animation
            if (_animator != null)
            {
                _animator.SetFloat("Speed", _currentSpeed / _baseSpeed);
            }
        }

        private void CheckCatch()
        {
            // Dazed, it cannot grab anyone; and a rider dropping into a crevasse is beyond its reach
            if (_stun.IsStunned || RiderIsFalling()) return;

            if (_currentDistance <= _catchDistance)
            {
                CatchPlayer();
            }
        }

        private bool RiderIsFalling()
        {
            if (_playerCrevasse == null && _player != null && Time.time >= _nextCrevasseLookup)
            {
                _playerCrevasse = _player.GetComponent<Player.CrevasseWatcher>();
                _nextCrevasseLookup = Time.time + 1f;
            }
            return _playerCrevasse != null && _playerCrevasse.IsFalling;
        }

        private void CatchPlayer()
        {
            _isActive = false;

            // Play catch animation/sound
            if (_animator != null)
            {
                _animator.SetTrigger("Catch");
            }

            PlayRoar();

            OnCatchPlayer?.Invoke();

            // End the game
            GameManager.Instance?.EndRun();
        }

        private void UpdateVisuals()
        {
            // Eye glow intensity based on distance
            float glowIntensity = Mathf.InverseLerp(800f, 100f, _currentDistance);

            if (_eyeGlowLeft != null)
            {
                var renderer = _eyeGlowLeft.GetComponent<Renderer>();
                if (renderer != null && renderer.material.HasProperty("_EmissionIntensity"))
                {
                    renderer.material.SetFloat("_EmissionIntensity", glowIntensity * 2f);
                }
            }

            if (_eyeGlowRight != null)
            {
                var renderer = _eyeGlowRight.GetComponent<Renderer>();
                if (renderer != null && renderer.material.HasProperty("_EmissionIntensity"))
                {
                    renderer.material.SetFloat("_EmissionIntensity", glowIntensity * 2f);
                }
            }

            // Snow trail when moving fast
            if (_snowTrail != null)
            {
                var emission = _snowTrail.emission;
                emission.enabled = _currentSpeed > _baseSpeed * 0.5f;
            }

            // Proximity audio: louder as distance decreases. None of it reaches a rider who has
            // dropped into a crevasse: the breathing fades out and stays out in the dark
            if (_proximityAudio != null)
            {
                if (RiderIsFalling())
                {
                    _proximityAudio.volume = Mathf.MoveTowards(_proximityAudio.volume, 0f, BreathFadeRate * Time.deltaTime);
                    if (_proximityAudio.volume <= 0f && _proximityAudio.isPlaying) _proximityAudio.Pause();
                }
                else if (_currentDistance < _proximityMaxDistance)
                {
                    float t = Mathf.InverseLerp(_proximityMaxDistance, 30f, _currentDistance);
                    _proximityAudio.volume = Mathf.Lerp(0.05f, _proximityFullVolume, t) * GameSettings.SfxVolume;
                    if (!_proximityAudio.isPlaying && _proximityAudio.clip != null) _proximityAudio.Play();
                }
                else
                {
                    _proximityAudio.volume = 0f;
                    if (_proximityAudio.isPlaying) _proximityAudio.Pause();
                }
            }
        }

        private void UpdateRepellent()
        {
            if (_isRepelled)
            {
                _repelTimer -= Time.deltaTime;
                if (_repelTimer <= 0)
                {
                    _isRepelled = false;
                }
            }
        }

        public void ApplyRepellent()
        {
            _isRepelled = true;
            _repelTimer = Constants.Powerup.RepellentDuration;

            // Play confused/slowed animation
            if (_animator != null)
            {
                _animator.SetTrigger("Repelled");
            }
        }

        public void PlayRoar()
        {
            if (_roarAudio != null)
            {
                _roarAudio.Play();
            }
        }

        /// <summary>Raised once each time a hit dazes it (not while it is still dazed or briefly immune after).</summary>
        public event System.Action OnStunned;

        /// <summary>True while it is dazed by a hit and has stopped chasing.</summary>
        public bool IsStunned => _stun.IsStunned;

        /// <summary>
        /// Daze it for a moment after a snowball or pellet hit. Returns true when the hit dazed it
        /// (it is chasing and neither dazed already nor in the immunity window after a daze);
        /// only then is the hit worth points.
        /// </summary>
        public bool Stun(float seconds)
        {
            // Only on the hunt: not before it spawns, not once it has caught the rider, not outside a run
            if (!_isActive || !isActiveAndEnabled) return false;
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing) return false;
            if (!_stun.TryStun(seconds)) return false;

            _currentSpeed *= StunSpeedKept;
            SafeExecution.TryInvoke(OnStunned, "SasquatchAI.OnStunned");
            return true;
        }

        private void Reset()
        {
            _hasSpawned = false;
            _isActive = false;
            _isRepelled = false;
            _currentSpeed = 0f;
            _velocity = Vector3.zero;
            _stun.Reset();
            _rubberBandMultiplier = 1f;
            _currentDistance = float.MaxValue;   // nowhere near, until it spawns again
            gameObject.SetActive(false);
        }

        public void SetPlayerReference(Transform player)
        {
            _player = player;

            // Clear cached references so they get re-fetched
            _playerPhysics = null;
            _playerController = null;
            _playerCrevasse = null;
            _nextCrevasseLookup = 0f;
        }

        /// <summary>
        /// Give the proximity loop (its breathing, louder the closer it gets) a clip to play.
        /// </summary>
        public void SetProximityClip(AudioClip clip)
        {
            if (_proximityAudio == null) return;

            _proximityAudio.clip = clip;

            // The volume is already scripted by distance; keep the 3D falloff gentle so it stays
            // audible across the whole proximity range and only adds direction
            _proximityAudio.dopplerLevel = 0f;
            _proximityAudio.rolloffMode = AudioRolloffMode.Linear;
            _proximityAudio.minDistance = 60f;
            _proximityAudio.maxDistance = _proximityMaxDistance * 2f;
        }

        private float SampleGroundHeight(Vector3 position, float fallback)
        {
            Vector3 origin = new Vector3(position.x, position.y + 200f, position.z);
            if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 600f, _groundMask))
            {
                return hit.point.y;
            }
            return fallback;
        }

        private void LookAtPlayerHorizontally()
        {
            if (_player == null) return;
            Vector3 target = _player.position;
            target.y = transform.position.y;
            if ((target - transform.position).sqrMagnitude > 0.0001f)
            {
                transform.LookAt(target);
            }
        }

        // Called when destroying trees
        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Tree"))
            {
                // Smash through trees
                Rigidbody treeRb = other.GetComponent<Rigidbody>();
                if (treeRb != null)
                {
                    treeRb.isKinematic = false;
                    treeRb.AddForce(transform.forward * 1000f + Vector3.up * 500f);
                }
                else
                {
                    // Just destroy it
                    Destroy(other.gameObject, 0.5f);
                }
            }
        }
    }
}

using UnityEngine;
using UnityEngine.AI;
using Shredsquatch.Core;
using Shredsquatch.Terrain;
using Shredsquatch.Throwing;

namespace Shredsquatch.Sasquatch
{
    public partial class SasquatchAI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform _player;
        [SerializeField] private NavMeshAgent _agent;
        [SerializeField] private Animator _animator;
        [SerializeField] private AudioSource _roarAudio;

        // Cached component references
        private Player.PlayerController _playerController;
        private Player.CrashHandler _playerCrash;
        private Player.SnowboardPhysics _playerPhysics;
        private Player.PlayerInput _playerInput;
        private float _leashSeconds;            // since it came
        private bool _leashed;                  // it holds back this frame (ChaseRules.Leashed)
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
        private bool _begun;
        private float _currentDistance = float.MaxValue;   // nowhere near until it has spawned
        private float _currentSpeed;
        private bool _isRepelled;
        private float _repelTimer;

        // The chase's cycle (first Sasquatch, escape or give-up, a pause, a faster one) and the
        // watch that puts it back on the snow when it is stuck or off the ground
        private ChaseTuning _tuning = ChaseTuning.Normal;   // the run's difficulty's numbers
        private ChaseCycle _cycle = new ChaseCycle(1);
        private readonly StuckWatch _stuck = new StuckWatch();
        private readonly SasquatchLeap _leap = new SasquatchLeap();    // off a cliff, or up a wall
        private SasquatchClock _clock;
        private TerrainGenerator _terrain;
        private float _gap;          // course gap: the rider's z minus its z
        private float _targetPace;   // m/s it heads for this frame (ChaseRules.Pace)
        private int _seed = 1;

        // Where it stands down the course, in double: a chase can last hundreds of kilometres, and a
        // step of a few centimetres must not be rounded away. The transform is written from it;
        // _placedZ is the world z last written, so a move made by anything else is noticed.
        private double _courseZ;
        private float _placedZ = float.NaN;

        // Ground following for the direct-movement fallback (no NavMesh on procedural terrain)
        private int _groundMask;

        // A snowball or a pellet in the face dazes it for a moment (then it shrugs hits off for a while)
        private StunWindow _stun = new StunWindow(ChaseTuning.Normal.StunRest);   // a run's own (Reset)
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

        /// <summary>Its feet are off the snow: falling from a cliff's edge or leaping up a wall.</summary>
        public bool IsLeaping => _isActive && _leap.InAir;

        /// <summary>Of a leap: up a wall, rather than down.</summary>
        public bool IsLeapingUp => IsLeaping && _leap.Rising;

        public float CurrentSpeed => _currentSpeed * 3.6f; // km/h

        /// <summary>
        /// How it is moving over the ground, m/s (zero unless it is on the hunt): throws lead it by this. In
        /// a leap it keeps the rise or fall it last ran with, so an aim at it does not swing about.
        /// </summary>
        public Vector3 Velocity => _isActive ? _velocity : Vector3.zero;

        /// <summary>A point just above its head, where the points for a stun pop up.</summary>
        public Vector3 TopOfHead => transform.position + Vector3.up * TopOfHeadHeight;

        /// <summary>How dazed it looks, 0 to 1: comes on fast with a stun, eases off as it comes round.</summary>
        public float Daze => _stun.Daze;

        /// <summary>
        /// Course gap (m): the rider's z minus its z, positive while it is behind. Updated each
        /// hunting frame; the gap it had when it went (escaped or gave up) while gone; 0 before the first.
        /// </summary>
        public float ChaseGap => _gap;

        /// <summary>0 for the run's first Sasquatch, +1 for each after an escape or a give-up.</summary>
        public int Generation => _cycle.Generation;

        /// <summary>Waiting for the first, hunting, or gone between one and the next.</summary>
        public ChasePhase Phase => _cycle.Phase;

        /// <summary>Sasquatches the rider got 1000 m clear of this run.</summary>
        public int Escapes => _cycle.Escapes;

        /// <summary>Sasquatches that gave up on the rider this run.</summary>
        public int GiveUps => _cycle.GiveUps;

        /// <summary>True between an escape or give-up and the next spawn (the object is switched off).</summary>
        public bool IsGone => _cycle.Phase == ChasePhase.Gone;

        /// <summary>The pace (m/s) it is heading for this frame (ChaseRules.Pace; 0 while gone).</summary>
        public float ChasePace => IsGone ? 0f : _targetPace;

        // Events
        public event System.Action OnSpawn;
        public event System.Action OnCatchPlayer;
        public event System.Action<float> OnDistanceChanged;

        private void Awake()
        {
            _groundMask = LayerMask.GetMask("Ground");
            if (_groundMask == 0) _groundMask = ~0;

            // The clock that counts the gone spell lives beside it, since this object is switched
            // off while it is gone
            if (_clock == null)
            {
                var clock = new GameObject("SasquatchClock");
                clock.transform.SetParent(transform.parent, false);
                _clock = clock.AddComponent<SasquatchClock>();
                _clock.Owner = this;
            }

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

            CourseOrigin.Shifted += HandleShifted;
        }

        private void Start()
        {
            Begin();
        }

        // Once: as it starts, or before that when a kept run that has it on the hunt is ridden on at once
        private void Begin()
        {
            if (_begun) return;
            _begun = true;

            // Hide until spawn
            gameObject.SetActive(false);

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnDistanceChanged += CheckSpawnCondition;
                GameManager.Instance.OnRunStarted += Reset;
                GameManager.Instance.OnStateChanged += HandleStateChanged;
                GameManager.Instance.OnRunKept += HandleRunKept;
                GameManager.Instance.OnRunContinued += TakeUp;

                // It is made half a minute into the session: a run already on has its difficulty and its course
                Reset();
            }
        }

        private void OnDestroy()
        {
            CourseOrigin.Shifted -= HandleShifted;
            if (_clock != null) Destroy(_clock.gameObject);
            _clock = null;

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnDistanceChanged -= CheckSpawnCondition;
                GameManager.Instance.OnRunStarted -= Reset;
                GameManager.Instance.OnStateChanged -= HandleStateChanged;
                GameManager.Instance.OnRunKept -= HandleRunKept;
                GameManager.Instance.OnRunContinued -= TakeUp;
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
                    Hush();
                    // Nothing counts these down any more: it would swat, or see stars, for as long as the results are up
                    _isRepelled = false;
                    _repelTimer = 0f;
                    _stun.Reset();
                    break;

                case GameState.Paused:
                    // Its breathing stops with everything else; UpdateVisuals starts it again
                    if (_proximityAudio != null && _proximityAudio.isPlaying) _proximityAudio.Pause();
                    break;

                case GameState.MainMenu:
                case GameState.Film:
                    Reset();
                    break;
            }
        }

        private void Update()
        {
            if (!_isActive)
            {
                ComeDown();
                return;
            }

            // Frozen while paused: it must not close in, or keep reporting its distance (which
            // drives the rumble and the camera shake), under the pause menu
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing) return;

            float dt = Time.deltaTime;
            _anger.Tick(dt);    // outside a building it cools off too
            if (WaitsForTheLodge(dt)) return;
            UpdateDistance();
            if (_player != null) _gap = (float)(CourseOrigin.CourseZ(_player.position.z) - CourseZHere());
            UpdatePace();
            float startZ = transform.position.z;
            UpdateMovement();
            CheckCatch();

            // A catch comes first: a catch at the escape frame ends the run, and pays nothing
            if (_isActive) UpdateCycle(dt);
            if (!_isActive) return;     // nothing may start its breath again: no later frame would stop it

            UpdateStuck(dt, Headway(transform.position.z - startZ));
            UpdateVisuals();
            UpdateRepellent();
            _stun.Tick(Time.deltaTime);
        }

        /// <summary>
        /// The run ended while it was in a leap, off a cliff and onto the rider often enough: it still falls (or climbs)
        /// to the snow, or it would sit down to its meal in the air.
        /// </summary>
        private void ComeDown()
        {
            if (!_leap.InAir || GameManager.Instance == null || GameManager.Instance.CurrentState != GameState.GameOver) return;

            Vector3 at = transform.position;
            float ground = GroundY(at.x, at.z, at.y);
            PlaceAt(at.x, _leap.Tick(Time.deltaTime, at.y, ground, ground, ground, 0f), CourseZHere());
        }

        /// <summary>The hunt is over: no more breath, and no more snow thrown up behind it.</summary>
        private void Hush()
        {
            if (_proximityAudio != null)
            {
                _proximityAudio.volume = 0f;
                _proximityAudio.Stop();
            }
            if (_snowTrail != null)
            {
                var emission = _snowTrail.emission;
                emission.enabled = false;
            }
        }

        private void CheckSpawnCondition(float distanceKm)
        {
            if (_hasSpawned || _lodge.Held || Player.IndoorZone.Current != null) return;

            if (distanceKm >= _tuning.SpawnKm)
            {
                if (_player == null) return;

                GameManager run = GameManager.Instance;
                if (run != null && !GameModes.HasSasquatch(run.CurrentMode, run.CurrentDifficulty)) return;
                _cycle.Begin();
                _hasSpawned = true;
                SpawnAt(_cycle.StartGap, ChaseMoment.Spawned);
            }
        }

        /// <summary>
        /// Bring it on gap metres up the course from the rider, already running at its pace: the
        /// run's first (Spawned), the next one after an escape or a give-up (Respawned), or a kept run's
        /// own again (None).
        /// </summary>
        private void SpawnAt(float gap, ChaseMoment why)
        {
            if (_player == null) return;

            _isActive = true;
            _leashSeconds = 0f;
            _leashed = false;
            IsTheSameAgain = why == ChaseMoment.None;
            gameObject.SetActive(true);
            FindTerrain();

            // Straight up the course (negative Z, since the rider travels +Z downhill), not behind
            // the rider's facing, so it never appears beside or ahead of a rider mid-carve
            Vector3 rider = _player.position;
            float z = rider.z - gap;
            float x = AppearAt(rider.x, z);
            PlaceAt(x, GroundY(x, z, rider.y), CourseOrigin.CourseZ(rider.z) - gap);
            LookAtPlayerHorizontally();

            _gap = gap;
            _isRepelled = false;
            _repelTimer = 0f;
            _stun.Reset();
            _anger.Clear();
            _stuck.Restart();
            _leap.Reset();
            _velocity = Vector3.zero;
            _currentSpeed = ChaseRules.Pace(RunKm(), _cycle.Generation, gap, false, GradeHere(), _tuning) * FootingHere();
            _targetPace = _currentSpeed;

            // Known before anyone is told it has appeared: listeners read the distance at once
            _currentDistance = Vector3.Distance(transform.position, rider);

            // Dramatic entrance
            PlayRoar();

            if (_animator != null)
            {
                _animator.SetTrigger("Spawn");
            }

            OnSpawn?.Invoke();
            if (why == ChaseMoment.None) return;    // the one the rider knew already: no turn in the chase
            ChaseEvents.Raise(new ChaseNews(why, _cycle.Generation, 0, gap, _cycle.Escapes, _cycle.GiveUps));
        }

        /// <summary>
        /// Count the gone spell on (SasquatchClock calls it every frame while the Sasquatch is
        /// switched off). Does nothing unless gone and the game is Playing, nor while the rider is in a
        /// building. A respawn happens inside it.
        /// </summary>
        public void TickGone(float dt)
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.CurrentState != GameState.Playing) return;
            if (WaitsForTheLodge(dt)) return;
            if (_cycle.Phase != ChasePhase.Gone || _player == null) return;

            if (_cycle.Tick(dt, 0f, RiderDown()) == ChaseMoment.Respawned)
            {
                SpawnAt(_cycle.StartGap, ChaseMoment.Respawned);
            }
        }

        private void UpdateDistance()
        {
            if (_player == null) return;

            _currentDistance = Vector3.Distance(transform.position, _player.position);
            OnDistanceChanged?.Invoke(_currentDistance);
        }

        /// <summary>It holds back right now, on Easy (ChaseRules.Leashed): a gap that opens is not the rider's doing.</summary>
        public bool IsLeashed => _leashed;

        private void UpdatePace()
        {
            _targetPace = Hurried(ChaseRules.Pace(RunKm(), _cycle.Generation, _gap, RiderDown(), GradeHere(), _tuning)) * FootingHere();
            _targetPace = OnTheLeash(HeldBack(_targetPace));
        }

        // On Easy it keeps behind a rider who rides on (ChaseRules.Leashed)
        private float OnTheLeash(float pace)
        {
            _leashSeconds += Time.deltaTime;
            float held = ChaseRules.Leashed(pace, _gap, RiderCoursePace(), RiderDown(), _playerInput != null && _playerInput.IsBraking, _leashSeconds, _tuning);
            _leashed = held < pace;
            return held;
        }

        // m/s down the course
        private float RiderCoursePace()
        {
            if (_playerPhysics == null && _player != null)
            {
                _playerPhysics = _player.GetComponent<Player.SnowboardPhysics>();
                _playerInput = _player.GetComponent<Player.PlayerInput>();
            }
            return _playerPhysics != null ? _playerPhysics.Velocity.z : 0f;
        }

        private void UpdateCycle(float dt)
        {
            ChaseMoment moment = _cycle.Tick(dt, _gap, RiderDown(), _leashed);
            if (moment == ChaseMoment.Escaped || moment == ChaseMoment.GaveUp) Despawn(moment);
        }

        /// <summary>It escaped from view or gave up: pay the rider, tell the game, and switch it off until the next.</summary>
        private void Despawn(ChaseMoment why)
        {
            int points = _cycle.LastPoints;
            if (GameManager.Instance != null && points > 0) 
                GameManager.Instance.AddBonusScore(points, why == ChaseMoment.GaveUp ? ScoreSource.GiveUp : ScoreSource.Escape);
            ChaseEvents.Raise(new ChaseNews(why, _cycle.Generation, points, _gap, _cycle.Escapes, _cycle.GiveUps));

            _isActive = false;
            _anger.Clear();
            _velocity = Vector3.zero;
            _currentSpeed = 0f;
            _currentDistance = float.MaxValue;   // nowhere near while it is gone
            Hush();
            gameObject.SetActive(false);
        }

        /// <summary>Put it back on the snow behind the rider when it has stuck fast or left the ground.</summary>
        private void UpdateStuck(float dt, float movedZ)
        {
            if (_player == null) return;
            Vector3 p = transform.position;
            float pace = _stun.IsStunned ? 0f : _targetPace * (_isRepelled ? Constants.Powerup.RepellentSlowdown : 1f);
            float snow = _leap.WatchedSnow(p.y, GroundY(p.x, p.z, p.y));
            bool stuck = _stuck.Tick(dt, p.x, p.y, p.z, snow, movedZ, pace);
            if (!CutOffByTheRidge(dt) && !stuck) return;
            _stuck.Restart();
            _leap.Reset();

            float gap = StuckWatch.PutBackGap(_gap, _tuning);
            Vector3 rider = _player.position;
            float z = rider.z - gap;
            float x = AppearAt(rider.x, z);
            PlaceAt(x, GroundY(x, z, rider.y), CourseOrigin.CourseZ(rider.z) - gap);
            LookAtPlayerHorizontally();
            _gap = gap;
            _currentSpeed = _targetPace;
            _currentDistance = Vector3.Distance(transform.position, rider);
        }

        /// <summary>The rider is tumbling, settling or getting up.</summary>
        private bool RiderDown()
        {
            if (_player == null) return false;
            if (_playerController == null) _playerController = _player.GetComponent<Player.PlayerController>();
            if (_playerCrash == null) _playerCrash = _player.GetComponent<Player.CrashHandler>();
            bool ragdoll = _playerController != null ? _playerController.IsInRagdoll() : _playerCrash != null && _playerCrash.IsInRagdoll;
            return ragdoll || (_playerCrash != null && _playerCrash.IsRecovering);
        }

        private static float RunKm()
        {
            return GameManager.Instance != null ? GameManager.Instance.CurrentRun.Distance : ChaseRules.SpawnKm;
        }

        private float GradeHere()
        {
            return (float)CourseMap.Grade(CourseZHere());
        }

        // It slips on the frozen lake (ChaseRules.Footing)
        private float FootingHere()
        {
            return _terrain != null ? ChaseRules.Footing(_terrain.Seed, _terrain.Features, transform.position.x, CourseZHere()) : 1f;
        }

        /// <summary>Its z down the course: what the last step left, or where something else has put it since.</summary>
        private double CourseZHere()
        {
            float z = transform.position.z;
            if (z != _placedZ)
            {
                _placedZ = z;
                _courseZ = CourseOrigin.CourseZ(z);
            }
            return _courseZ;
        }

        private void PlaceAt(float x, float y, double courseZ)
        {
            _courseZ = courseZ;
            transform.position = new Vector3(x, y, CourseOrigin.WorldZ(courseZ));
            _placedZ = transform.position.z;
        }

        // The world moved: it stands where it stood on the course (its trail in the air goes with it)
        private void HandleShifted(Vector3 delta)
        {
            Vector3 stood = transform.position;
            double courseZ = stood.z == _placedZ ? _courseZ : CourseOrigin.CourseZ(stood.z) + delta.z;
            Vector3 moved = stood + delta;
            if (_agent != null && _agent.isActiveAndEnabled && _agent.isOnNavMesh) _agent.Warp(moved);
            PlaceAt(moved.x, moved.y, courseZ);
            WorldShift.Move(_snowTrail, delta);
        }

        private void FindTerrain()
        {
            if (_terrain == null) _terrain = FindAnyObjectByType<TerrainGenerator>();
        }

        /// <summary>The height of its floor at (x, z), for its feet at fallback: the terrain's own (loaded or modelled) or what lies over it (SasquatchAI.Levels), else a raycast for scenes without one.</summary>
        private float GroundY(float x, float z, float fallback)
        {
            if (_terrain != null) return FloorOnTheTerrain(x, z, fallback);
            return SampleGroundHeight(new Vector3(x, fallback, z), fallback);
        }

        private void UpdateMovement()
        {
            if (_player == null) return;

            // Its pace follows the steepness as a board's top speed does (decision 13), the gap
            // (it closes from far back and eases off close in) and the distance ridden
            // ChaseRules.Pace already follows the steepness and the gap
            float targetSpeed = _targetPace;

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
                LookAtTheLevels();
                Vector3 from = transform.position;
                Vector3 toPlayer = RunTo(from) - from;
                toPlayer.y = 0f;
                Vector3 direction = toPlayer.sqrMagnitude > 0.0001f ? toPlayer.normalized : Vector3.forward;
                float dt = Time.deltaTime;
                double courseZ = CourseZHere() + (double)direction.z * _currentSpeed * dt;
                Vector3 next = from + direction * _currentSpeed * dt;
                next.z = CourseOrigin.WorldZ(courseZ);
                HoldTheStep(from, ref next, ref courseZ);
                Vector3 look = from + direction * SasquatchLeap.Look;
                next.y = _leap.Tick(dt, from.y, GroundY(from.x, from.z, from.y), GroundY(next.x, next.z, from.y),
                    GroundY(look.x, look.z, from.y), _currentSpeed * dt);
                PlaceAt(next.x, next.y, courseZ);
                LookAtPlayerHorizontally();

                if (dt > 0f) _velocity = new Vector3((next.x - from.x) / dt, _leap.GroundRate, (next.z - from.z) / dt);
            }

            // Animation
            if (_animator != null)
            {
                _animator.SetFloat("Speed", _currentSpeed / ChaseRules.BaseAtSpawn);
            }
        }

        private void CheckCatch()
        {
            // Dazed, it cannot grab anyone; and a rider dropping into a crevasse is beyond its reach
            if (_stun.IsStunned || RiderIsFalling()) return;

            // A rescue lost to a wreck is over already: it ends with how far from the lodge they were
            Modes.RescueDirector rescue = Modes.RescueDirector.Instance;
            if (rescue != null && rescue.IsOn && rescue.Run.State == Modes.RescueState.Hurt) return;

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
            _isRepelled = false;    // nothing counts it down any more: it would swat at its head for good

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

        /// <summary>How long a snowball dazes it on this run's difficulty (s): what a throw gives Stun.</summary>
        public float StunSeconds => _tuning.StunSeconds;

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
            _stuck.Restart();
            _leap.Reset();
            _own = _want = RiverLevel.None;
            _mound = float.NaN;
            _gap = 0f;
            _targetPace = 0f;
            _repelTimer = 0f;

            // A run's chase cycle follows the course's seed, so the same seed gives the same respawns
            FindTerrain();
            _seed = _terrain != null ? _terrain.Seed : 1;
            _tuning = ChaseTuning.For(GameManager.Instance != null ? GameManager.Instance.CurrentDifficulty : Difficulty.Normal);
            _cycle = new ChaseCycle(_seed, _tuning);
            _lodge = new LodgeVisit(_tuning);
            _stun = new StunWindow(_tuning.StunRest);
            _anger.Clear();
            _currentDistance = float.MaxValue;   // nowhere near, until it spawns again
            Hush();
            gameObject.SetActive(false);
        }

        public void SetPlayerReference(Transform player)
        {
            _player = player;

            // Clear cached references so they get re-fetched
            _playerController = null;
            _playerCrash = null;
            _playerPhysics = null;
            _playerInput = null;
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
            if (Player.RoofDeck.TryGround(origin, 600f, _groundMask, out RaycastHit hit))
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

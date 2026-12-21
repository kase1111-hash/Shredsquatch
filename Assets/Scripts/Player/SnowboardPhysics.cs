using UnityEngine;
using Shredsquatch.Core;
using Shredsquatch.Terrain;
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

        // Glacier ice (GlacierLayout): how much the edges hold, and the way the board is really
        // going, which on ice trails the way it points
        private TerrainGenerator _terrain;
        private bool _terrainSought;
        private bool _groundIsTerrain;         // the collider under the ground ray is a terrain chunk
        private float _grip = 1f;
        private Vector3 _travel = Vector3.forward;   // flat, one long

        // Down a crevasse: no ground, no steering, no collisions, only the drop
        private bool _fallStopped;
        private bool _controllerOffForFall;

        // Air and landing (decision 3): a launch, a popped crest, how long off the snow, and whether the
        // controller stood on something at the end of its last move
        private bool _launched;               // ApplyJumpForce until touchdown
        private bool _poppedFlight;           // a crest threw the board off: falls at CrestPop.PopGravity
        private bool _settleOnBand = true;    // after a reset or a relocation the band grounds the rider at once
        private bool _supported;              // CollisionFlags.Below from the last Move
        private bool _leftSnowThisFrame;      // rolled or popped off this frame (not launched)

        // Top speed (decision 13) and the speed perks (decision 12)
        private float _gradeSmoothed;         // grade along the way of travel, smoothed (BoardSpeed.Smooth)
        private float _heldTop;               // m/s, BoardSpeed.HoldTop of the target
        private readonly float[] _speedScales = NewScales();
        private bool _swinging;               // a slow climb turning back toward the fall line

        private static float[] NewScales()
        {
            var scales = new float[System.Enum.GetValues(typeof(SpeedSource)).Length];
            for (int i = 0; i < scales.Length; i++) scales[i] = 1f;
            return scales;
        }

        private float Radius => _controller != null ? _controller.radius : 0.5f;
        private float Skin => _controller != null ? _controller.skinWidth : 0.08f;
        private float CruiseScale => _speedScales[(int)SpeedSource.GoldSkis];
        private float ScaleProduct()
        {
            float p = 1f;
            for (int i = 0; i < _speedScales.Length; i++) p *= _speedScales[i];
            return p;
        }

        // Public properties
        public float CurrentSpeed => _currentSpeed;
        public float CurrentSpeedKmh => _currentSpeed * 3.6f;
        /// <summary>
        /// On the snow. Riding, the ground band (the ray's reach) keeps the board down over every dip;
        /// from the air it is true only on touchdown (CrestPop.Touchdown); at speed a crest may set it
        /// false (a pop).
        /// </summary>
        public bool IsGrounded => _isGrounded;
        public bool IsInPowder => _isInPowder;
        public float LeanAngle => _currentLeanAngle;
        public Vector3 Velocity => _velocity;
        public float Gravity => _gravity;

        /// <summary>
        /// How fast (m/s) a grounded rider is pressed down into the slope to keep contact. While
        /// grounded it is part of Velocity's downward share, on top of the motion along the slope.
        /// </summary>
        public float GroundStickSpeed => _groundStickSpeed;

        /// <summary>True while still climbing after a jump (the ground ray is not consulted).</summary>
        public bool IsRising => _isJumping && _velocity.y > 0f;

        /// <summary>Collider under the ground ray; null when airborne or rising.</summary>
        public Collider GroundCollider { get; private set; }

        /// <summary>
        /// True while the ground under the ray is the mountain's own snow (a terrain chunk): not
        /// a box, a rail, a kicker or the invisible start box, and not the air.
        /// </summary>
        public bool GroundIsTerrain => _groundIsTerrain;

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

        /// <summary>How much the board's edges hold: 1 on snow, IceGrip.BareIceGrip on bare ice.</summary>
        public float Grip => _grip;

        /// <summary>
        /// True from the moment the rider drops into a crevasse (BeginCrevasseFall) until the
        /// next ResetMotion: no ground, no steering, no collisions.
        /// </summary>
        public bool InCrevasse { get; private set; }

        /// <summary>Seconds since the board left the snow (0 while on it). A launch starts it again at 0.</summary>
        public float AirTime { get; private set; }

        /// <summary>True from ApplyJumpForce (a jump, a lip, a rail's ollie) until the board is back on the snow.</summary>
        public bool Launched => _launched;

        /// <summary>True while a crest or a mogul has thrown the board off the snow (CrestPop), until it is back on it.</summary>
        public bool PoppedFlight => _poppedFlight && !_isGrounded;

        /// <summary>
        /// In the air for tricks: off the snow after any launch, or once off it for SpinRules.AirGrace
        /// (0.12 s), so rolling off a lip that would not launch, a drop, a cliff, a roller or a mogul's
        /// crest counts. Never in a crevasse or a wipeout.
        /// </summary>
        public bool InTrickAir => !_isGrounded && !InCrevasse && !MovementLocked && (_launched || AirTime >= SpinRules.AirGrace);

        /// <summary>
        /// The controller stood on something at the end of its last move (its Below flag), snow or
        /// not. With IsGrounded false, the rider is held up by something that is not snow.
        /// </summary>
        public bool Supported => _supported;

        /// <summary>
        /// What the ground ray counts as snow (0 sets Everything, as Awake does). Set by tests, and
        /// read by the open-snow search (OpenSnow).
        /// </summary>
        public LayerMask GroundMask { get => _groundMask; set => _groundMask = value.value == 0 ? (LayerMask)~0 : value; }

        /// <summary>The terrain the rider is on (SetTerrain's, or found once).</summary>
        public TerrainGenerator Terrain => FindTerrain();

        // Events
        public event System.Action OnCrash;
        public event System.Action OnEdgeCatch;
        public event System.Action<float> OnHeadingCorrected;   // degrees the heading was snapped by
        public event System.Action BeforeMove;     // after ground check + steering, before gravity and the move
        public event System.Action OnMotionReset;  // raised by ResetMotion (teleport, run start, recovery)
        public event System.Action OnRelocated;    // NotifyRelocated: put down elsewhere without a motion reset

        // The speed perks and the switch stance

        /// <summary>
        /// Sets one source's multiplier on the board's top speed. GoldSkis also scales the cruising
        /// speed an untucked board settles to; Nitro scales the top only. 1 is none. Clamped to
        /// 0.5-1.5, with NaN or infinity reading as 1. The sources multiply with each other and with
        /// the steepness gain, and together they are capped at BoardSpeed.MaxScale (1.5) times the
        /// base top speed (180 km/h). A rise takes effect at once; a fall lowers the top speed by at
        /// most BoardSpeed.TopFallKmh (10 km/h) per second, so a board above the new top slows
        /// smoothly. Kept through ResetMotion, crashes, recovery and relocation: only its caller
        /// changes it (PowerupManager clears both at a run start and at the menu). Cheap enough to
        /// call every frame.
        /// </summary>
        public void SetSpeedScale(SpeedSource source, float scale)
        {
            int i = (int)source;
            if (i < 0 || i >= _speedScales.Length) return;
            _speedScales[i] = BoardSpeed.ClampSource(scale);
            float target = BoardSpeed.Top(MaxSpeedMs, _gradeSmoothed, ScaleProduct());
            if (target > _heldTop) _heldTop = target;   // a rise counts this very frame (a kick from ApplyBoost holds)
        }

        /// <summary>The scale last set for that source (1 if never set).</summary>
        public float GetSpeedScale(SpeedSource source)
        {
            int i = (int)source;
            return i >= 0 && i < _speedScales.Length ? _speedScales[i] : 1f;
        }

        /// <summary>
        /// The top speed now, in km/h: the base (120) raised by the steepness ridden over, then by the
        /// speed scales (SetSpeedScale), capped at 180. The steepness term is BoardSpeed.TopScale of
        /// the grade along the way of travel, smoothed over about a second. It falls by at most
        /// 10 km/h per second. On ice the board may run up to IceGrip.TopSpeedOnIce times this.
        /// </summary>
        public float TopSpeedKmh => _heldTop * 3.6f;

        /// <summary>
        /// True while the rider rides switch (the other foot forward, drawn mirrored). A landing that
        /// faced uphill, which takes an odd number of half turns, toggles it. A run, a teleport and
        /// ResetMotion start regular; crashes and relocations keep it.
        /// </summary>
        public bool RidingSwitch { get; private set; }

        /// <summary>
        /// Raised with the new RidingSwitch each time it changes: on a landing, right after
        /// OnHeadingCorrected, with RidingSwitch already updated; on ResetMotion, before
        /// OnMotionReset.
        /// </summary>
        public event System.Action<bool> OnSwitchChanged;

        // The deep carve and the wipeout slide (workstream C). Until C lands these are stubs: no
        // carve is ever latched, nothing slides, and the events are never raised.

        /// <summary>The deep carve's share of the board, 0..1, after the ice's (0 on bare ice). Rises over 0.15 s from a press, falls over 0.35 s after an exit. Tracks, spray and the carve sound read it. Stub: 0.</summary>
        public float CarveDepth { get; private set; }

        /// <summary>+1 deep-carving on the right edge, -1 left, 0 none (includes the run-out). Stub: 0.</summary>
        public int DeepCarveSide { get; private set; }

        /// <summary>True while a deep carve is latched (not during the run-out). TouchControls passes it to TouchPad.Step. Stub: false.</summary>
        public bool DeepCarving { get; private set; }

        /// <summary>The stick to pose the rider by on the snow, -1..1: SteerInput, unless the deep carve's side x CarveDepth is larger in size, then that. Stub: SteerInput.</summary>
        public float CarveSteer => _input != null ? _input.SteerInput : 0f;

        /// <summary>The pull's stored turn, signed degrees (0..+-20): a hard ordinary carve held one way a while keeps pulling. Stub: 0.</summary>
        public float CarvePull { get; private set; }

        /// <summary>Why the last deep carve let go. Stub: None.</summary>
        public CarveEnd LastCarveEnd { get; private set; }

#pragma warning disable CS0067 // raised once the deep carve is in (workstream C)
        /// <summary>A deep carve was latched, or switched edge: side +1 right, -1 left. Not raised yet.</summary>
        public event System.Action<int> OnDeepCarveStart;

        /// <summary>A deep carve let go, or began its run-out. Not raised yet.</summary>
        public event System.Action<CarveEnd> OnDeepCarveEnd;
#pragma warning restore CS0067

        /// <summary>The ground's normal under the board (Vector3.up in the air or after a reset).</summary>
        public Vector3 GroundNormal => _isGrounded ? _groundNormal : Vector3.up;

        /// <summary>The board's speed (km/h) on the last grounded frame before the latest crash, for the tumble and slide it starts. Stub: 0.</summary>
        public float LastSpeedKmh { get; private set; }

        /// <summary>True while a wipeout slide moves the body. Stub: false.</summary>
        public bool WipeoutSliding { get; private set; }

        /// <summary>Multiplies the board's speed by factor (clamped 0..1; NaN reads 1). For a sketchy landing (LandingJudge.SketchySpeedFactor, 0.85). Stub: does nothing.</summary>
        public void ApplyLandingSlow(float factor)
        {
        }

        /// <summary>
        /// As TriggerCrash(impactPoint, impactSpeed), but the body slides on along slideDirection
        /// (flattened) at slideSpeed m/s while MovementLocked, until SetWipeoutSlide or
        /// StopWipeoutSlide change it; in the air it is carried ballistically under normal gravity.
        /// A zero direction or a speed of 0.05 m/s or less stops dead, as the 2-argument form always
        /// does. Raises OnCrash. Stub: stops dead (the 2-argument form).
        /// </summary>
        public void TriggerCrash(Vector3 impactPoint, float impactSpeed, Vector3 slideDirection, float slideSpeed)
        {
            TriggerCrash(impactPoint, impactSpeed);
        }

        /// <summary>
        /// While MovementLocked: the body slides along direction (flattened) at speedMs this frame,
        /// on the snow and, as a ballistic carry under normal gravity, in the air (a knock-off from a
        /// chair or a cable). CrashHandler calls it every frame of the tumble. A zero direction or a
        /// speed of 0.05 m/s or less stops it. Ignored when not locked. Stub: does nothing.
        /// </summary>
        public void SetWipeoutSlide(Vector3 direction, float speedMs)
        {
        }

        /// <summary>Stops the wipeout slide: speed 0. Stub: does nothing.</summary>
        public void StopWipeoutSlide()
        {
        }

        /// <summary>Back on the board at kmh (the 0-argument form is Constants.Speed.WipeoutRecovery, 30). Clears the slide and the carve. Stub: sets the speed only.</summary>
        public void SetSpeedAfterRecovery(float kmh)
        {
            _currentSpeed = kmh * KmhToMs;
        }

        /// <summary>
        /// As SetSpeedAfterRecovery(kmh), facing headingDeg (0 straight down the mountain, clamped to
        /// the heading limit +-80); the travel follows. Stub: sets the speed only.
        /// </summary>
        public void SetSpeedAfterRecovery(float kmh, float headingDeg)
        {
            SetSpeedAfterRecovery(kmh);
        }

        /// <summary>
        /// As SetSpeedAfterRecovery(kmh, headingDeg) with the heading of a world direction (flattened;
        /// a zero direction keeps the board's heading). CrashHandler restarts at
        /// Constants.Speed.CrashRestart this way. Stub: sets the speed only.
        /// </summary>
        public void SetSpeedAfterRecovery(float kmh, Vector3 heading)
        {
            SetSpeedAfterRecovery(kmh);
        }

        private float MaxSpeedMs => _maxSpeed * KmhToMs;

        private void Awake()
        {
            if (_controller == null) _controller = GetComponent<CharacterController>();
            if (_input == null) _input = GetComponent<PlayerInput>();

            // Default ground mask to Everything if not configured
            if (_groundMask == 0) _groundMask = ~0;
            _heldTop = MaxSpeedMs;
        }

        private void Update()
        {
            if (GameManager.Instance?.CurrentState != GameState.Playing)
                return;

            // Down a crevasse there is nothing to stand on or steer by: only the drop
            if (InCrevasse)
            {
                FallInCrevasse();
                return;
            }

            CheckGround();
            UpdateGrip();
            KeepHeadingDownhill();
            UpdateTopSpeed();

            if (!MovementLocked)
            {
                HandleMovement();
                HandleCarving();
                SwingToFallLine();
            }

            // Grounded state is fresh here, so ramp lips can launch the rider before this frame's move
            BeforeMove?.Invoke();

            ApplyGravity();
            MovePlayer();

            // Update max speed tracking
            GameManager.Instance?.UpdateMaxSpeed(CurrentSpeedKmh);
        }

        /// <summary>
        /// Riding, the ground band (the ray's reach) keeps the board on the snow over every dip. In the
        /// air the board is down only when it meets the snow (CrestPop.Touchdown), not a metre over it;
        /// and at speed a crest whose far side falls away faster than the board can follow throws it
        /// off (ShouldPop).
        /// </summary>
        private void CheckGround()
        {
            bool wasGrounded = _isGrounded;
            _leftSnowThisFrame = false;

            // While still rising from a jump, don't re-ground: the ray would catch the
            // slope we just left and cancel the jump on the very next frame.
            if (_isJumping)
            {
                if (_velocity.y > 0f)
                {
                    LeaveGround();
                    AirTime += Time.deltaTime;
                    return;
                }
                _isJumping = false;
            }

            // Trigger volumes (ramp zones, rails, coins) must never act as an invisible floor
            bool hitSnow = Physics.Raycast(transform.position + Vector3.up * 0.1f, Vector3.down, out RaycastHit hit,
                _groundCheckDistance + 0.1f, _groundMask, QueryTriggerInteraction.Ignore);

            bool grounded = false;
            if (hitSnow)
            {
                if (wasGrounded || _settleOnBand)
                {
                    // Riding (or just put down): the band keeps the board on the snow over every dip
                    grounded = true;
                }
                else
                {
                    // In the air: down only when the board meets the snow, not a metre over it
                    float gap = hit.distance - 0.1f;
                    float reach = CrestPop.TouchdownReach(Radius, Skin, hit.normal.y);
                    grounded = CrestPop.Touchdown(_supported, gap, reach, Vector3.Dot(_velocity, hit.normal));
                }
            }
            _settleOnBand = false;

            if (grounded)
            {
                _isGrounded = true;
                _groundNormal = hit.normal;

                // Check for powder (could be a tag or layer)
                _isInPowder = hit.collider.CompareTag("Powder");

                // Only look the box up when the surface underfoot changes
                if (hit.collider != GroundCollider)
                {
                    GroundCollider = hit.collider;
                    _groundSurface = hit.collider.GetComponentInParent<GrindSurface>();
                    _groundIsTerrain = hit.collider.GetComponent<TerrainChunk>() != null;
                }

                // A crest whose far side falls away faster than the board can follow throws it off
                if (wasGrounded && ShouldPop(hit))
                {
                    _poppedFlight = true;
                    LeaveGround();
                }
            }
            else
            {
                LeaveGround();
            }

            if (_isGrounded)
            {
                AirTime = 0f;
                _launched = false;
                _poppedFlight = false;
            }
            else
            {
                AirTime += Time.deltaTime;
            }

            UpdateBoxLock();
        }

        /// <summary>Off the snow. Rolled or popped off (not launched): the press into the snow is given back once in ApplyGravity.</summary>
        private void LeaveGround()
        {
            if (_isGrounded && !_isJumping) _leftSnowThisFrame = true;
            _isGrounded = false;
            _groundNormal = Vector3.up;
            ClearGroundSurface();
        }

        /// <summary>
        /// CrestPop's rule, from last frame's motion: fast, on the mountain's own snow, not on a box or in a
        /// wipeout; the face now under the board turns down from its motion (near test); and the snow
        /// CrestPop.Reach ahead lies more than CrestPop.FarLift under the path a popped board would fly
        /// (one more ray, only when the near test passes). No snow found ahead: no pop.
        /// </summary>
        private bool ShouldPop(RaycastHit hit)
        {
            if (!_groundIsTerrain || (_boxLocked && _lockedSurface != null) || MovementLocked) return false;
            if (!CrestPop.Fast(CurrentSpeedKmh)) return false;

            float vh = Mathf.Sqrt(_velocity.x * _velocity.x + _velocity.z * _velocity.z);
            if (vh < 0.5f) return false;
            float px = _velocity.x / vh, pz = _velocity.z / vh;
            float motionSlope = (_velocity.y + _groundStickSpeed) / vh;   // the press into the snow is not motion
            float faceSlope = -BoardSpeed.GradeAlong(px, pz, hit.normal.x, hit.normal.y, hit.normal.z);
            if (!CrestPop.Crossed(motionSlope, faceSlope)) return false;

            float rise = CrestPop.PathRise(motionSlope, vh, _gravity);
            float snowHere = hit.point.y;
            Vector3 ahead = transform.position + new Vector3(px, 0f, pz) * CrestPop.Reach;
            ahead.y = Mathf.Max(snowHere, snowHere + rise) + CrestPop.ProbeUp;
            if (!Physics.Raycast(ahead, Vector3.down, out RaycastHit far, CrestPop.ProbeUp + CrestPop.ProbeDown,
                _groundMask, QueryTriggerInteraction.Ignore)) return false;
            return CrestPop.Lifts(snowHere, rise, far.point.y);
        }

        private void ClearGroundSurface()
        {
            GroundCollider = null;
            _groundSurface = null;
            _groundIsTerrain = false;
            _boxLocked = false;
            _lockedSurface = null;
        }

        /// <summary>
        /// How icy it is underfoot. Only the mountain itself is ice: a box, a ramp or the air is
        /// not, so the board grips as on snow there.
        /// </summary>
        private void UpdateGrip()
        {
            IceAmount = _isGrounded && _groundIsTerrain ? SampleIce() : 0f;
            _grip = IceGrip.Grip(IceAmount);
        }

        private float SampleIce()
        {
            float z = transform.position.z;
            if (z < GlacierLayout.StartZ) return 0f;

            TerrainGenerator terrain = FindTerrain();
            if (terrain == null) return 0f;
            return (float)GlacierLayout.IceAmount(terrain.Seed, terrain.Features, z);
        }

        /// <summary>The terrain is looked for once (and again after a reset if it was missing).</summary>
        private TerrainGenerator FindTerrain()
        {
            if (_terrain == null && !_terrainSought)
            {
                _terrainSought = true;
                _terrain = FindAnyObjectByType<TerrainGenerator>();
            }
            return _terrain;
        }

        /// <summary>The terrain whose glacier the rider is on (SceneInitializer hands it over via CrevasseWatcher).</summary>
        public void SetTerrain(TerrainGenerator terrain)
        {
            _terrain = terrain;
            _terrainSought = terrain != null;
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
        /// Landing facing uphill means riding away switch, so turn the stance around (toggling
        /// RidingSwitch), then keep the heading within the downhill arc.
        /// </summary>
        private void KeepHeadingDownhill()
        {
            if (!_isGrounded) return;

            Vector3 euler = transform.eulerAngles;
            float yaw = Mathf.DeltaAngle(0f, euler.y);
            float heading = yaw;

            bool turnedRound = false;
            if (Mathf.Abs(heading) > 90f)
            {
                heading = Mathf.DeltaAngle(0f, heading + 180f);
                turnedRound = true;
            }

            heading = Mathf.Clamp(heading, -_maxHeadingAngle, _maxHeadingAngle);

            // Landed facing uphill (an odd number of half turns): now riding the other way round
            if (turnedRound) RidingSwitch = !RidingSwitch;

            if (!Mathf.Approximately(heading, yaw))
            {
                euler.y = heading;
                transform.eulerAngles = euler;
                OnHeadingCorrected?.Invoke(Mathf.DeltaAngle(yaw, heading));
            }

            if (turnedRound) OnSwitchChanged?.Invoke(RidingSwitch);
        }

        /// <summary>
        /// The top speed for this frame: the grade along the way of travel on the mountain's own snow,
        /// smoothed (it holds its value in the air, on boxes and decks), the speed scales, and the hold
        /// (rises at once, falls at most BoardSpeed.TopFallKmh per second).
        /// </summary>
        private void UpdateTopSpeed()
        {
            float dt = Time.deltaTime;
            if (_isGrounded && _groundIsTerrain)
            {
                Vector3 way = _grip < 1f ? _travel : transform.forward;
                float grade = BoardSpeed.GradeAlong(way.x, way.z, _groundNormal.x, _groundNormal.y, _groundNormal.z);
                _gradeSmoothed = BoardSpeed.Smooth(_gradeSmoothed, grade, dt);
            }
            _heldTop = BoardSpeed.HoldTop(_heldTop, BoardSpeed.Top(MaxSpeedMs, _gradeSmoothed, ScaleProduct()), dt);
        }

        private void HandleMovement()
        {
            if (!_isGrounded) return;

            // The slope's pull (steeper is faster), tuck, brake, powder drag, the top speed and the
            // drift back to cruising speed when not tucked. On ice the edges hold less: the slope
            // pulls harder, the brakes are weak and the board runs a little faster (IceGrip, which
            // BoardSpeed.Step calls as it is). On the mountain's snow the pull follows the grade
            // along the board, signed: angled across a slope it pulls less, and a climbing face slows
            // the board (BoardSpeed). Boxes, decks and the start box pull as they always have (the
            // deck's whole angle).
            float slopeAngle;
            if (_groundIsTerrain)
            {
                Vector3 way = _grip < 1f ? _travel : transform.forward;
                slopeAngle = BoardSpeed.SlopeAngle(BoardSpeed.GradeAlong(way.x, way.z, _groundNormal.x, _groundNormal.y, _groundNormal.z));
            }
            else
            {
                slopeAngle = Vector3.Angle(_groundNormal, Vector3.up);
            }
            _currentSpeed = BoardSpeed.Step(_currentSpeed, slopeAngle, _slopeAcceleration,
                _input.IsTucking, _tuckSpeedBonus, _input.IsBraking, _brakeStrength, _isInPowder,
                _heldTop, CruiseScale, Time.deltaTime, _grip);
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

            // Apply turn (RiderAnimator puts the board on edge from LeanAngle); lazier on ice
            float turnAmount = steerInput * IceGrip.Turn(_turnSpeed, _grip) * Time.deltaTime;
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
                    // An edge that barely bites on ice gives little back
                    _currentSpeed += IceGrip.CarveBoost(Constants.Speed.CarveBoost, _grip) * KmhToMs;
                    _carveBoostAccumulator = 0f;
                }
            }
            else
            {
                _carveBoostAccumulator = 0f;
            }
        }

        /// <summary>
        /// A slow board climbing a face for a while (a couloir wall) turns back down it, as a board on its
        /// edge slides round (BoardSpeed.Swinging/SwingSpeed). Only on the mountain's own snow, off boxes.
        /// </summary>
        private void SwingToFallLine()
        {
            if (!_isGrounded || !_groundIsTerrain || (_boxLocked && _lockedSurface != null))
            {
                _swinging = false;
                return;
            }
            float yaw = Mathf.DeltaAngle(0f, transform.eulerAngles.y);
            float fallYaw = Mathf.Atan2(_groundNormal.x, _groundNormal.z) * Mathf.Rad2Deg;
            float kmh = CurrentSpeedKmh;
            _swinging = BoardSpeed.Swinging(_swinging, _gradeSmoothed, kmh, yaw, fallYaw, _maxHeadingAngle);
            if (!_swinging) return;
            float newYaw = Mathf.MoveTowardsAngle(yaw, fallYaw, BoardSpeed.SwingSpeed(kmh) * Time.deltaTime);
            transform.Rotate(0f, Mathf.DeltaAngle(yaw, newYaw), 0f, Space.World);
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
                else if (_grip < 1f)
                {
                    // On ice the edges barely bite: the way the board is going swings round to
                    // the way it points only slowly, so turns slide wide. The speed is the board's.
                    Vector3 forward = transform.forward;
                    IceGrip.Swing(ref _travel.x, ref _travel.z, forward.x, forward.z, _grip, Time.deltaTime);
                    desired = new Vector3(_travel.x, 0f, _travel.z) * _currentSpeed;
                }

                _velocity = Vector3.ProjectOnPlane(desired, _groundNormal);
                _velocity.y -= _groundStickSpeed;
            }
            else
            {
                // Rolled or popped off the snow: the press into it is given back once (a launch sets its own rise)
                if (_leftSnowThisFrame) _velocity.y += _groundStickSpeed;

                // A crest's pop falls at CrestPop.PopGravity times gravity: moguls give hops, not flights
                float gravity = _poppedFlight ? _gravity * CrestPop.PopGravity : _gravity;
                _velocity.y -= gravity * Time.deltaTime;

                // Held up by something that is not snow (the ray misses, the controller stands on it): no fall builds up
                if (_supported && _velocity.y < -_groundStickSpeed) _velocity.y = -_groundStickSpeed;
            }

            TrackTravel();
        }

        /// <summary>
        /// Off the ice the board goes where it points, and in the air where it flies; that is
        /// where a slide starts from when it reaches (or lands on) the ice.
        /// </summary>
        private void TrackTravel()
        {
            if (_isGrounded)
            {
                if (_grip < 1f && !(_boxLocked && _lockedSurface != null)) return;
                Vector3 forward = transform.forward;
                SetTravel(forward.x, forward.z);
            }
            else
            {
                SetTravel(_velocity.x, _velocity.z);
            }
        }

        private void SetTravel(float x, float z)
        {
            // Too slow to say which way: keep the last direction
            float length = Mathf.Sqrt(x * x + z * z);
            if (length < 0.5f) return;
            _travel.x = x / length;
            _travel.y = 0f;
            _travel.z = z / length;
        }

        /// <summary>Down between the crevasse walls: gravity and the drift, nothing to hit, until the bottom.</summary>
        private void FallInCrevasse()
        {
            if (_fallStopped) return;

            _velocity.y -= _gravity * Time.deltaTime;
            transform.position += _velocity * Time.deltaTime;
        }

        /// <summary>
        /// The rider has dropped into a crevasse (CrevasseWatcher). From now until the next
        /// ResetMotion there is no ground, no steering and nothing to collide with, only the
        /// fall between the walls; drift is the little horizontal motion (m/s) kept on the way
        /// down. The CharacterController is switched off so the rim cannot catch the rider.
        /// </summary>
        public void BeginCrevasseFall(Vector3 drift)
        {
            if (InCrevasse) return;

            InCrevasse = true;
            _fallStopped = false;
            MovementLocked = true;

            _isGrounded = false;
            _isJumping = false;
            _launched = false;
            _poppedFlight = false;
            AirTime = 0f;
            _swinging = false;
            _isInPowder = false;
            _groundNormal = Vector3.up;
            ClearGroundSurface();
            IceAmount = 0f;
            _grip = 1f;

            _currentSpeed = 0f;
            _currentLeanAngle = 0f;
            _carveBoostAccumulator = 0f;
            ExternalVelocity = Vector3.zero;
            _velocity = new Vector3(drift.x, Mathf.Min(_velocity.y, 0f), drift.z);

            if (_controller != null && _controller.enabled)
            {
                _controller.enabled = false;
                _controllerOffForFall = true;
            }
        }

        /// <summary>The horizontal motion (m/s) on the way down; CrevasseWatcher keeps the rider between the walls.</summary>
        public void SetCrevasseDrift(Vector3 drift)
        {
            if (!InCrevasse || _fallStopped) return;
            _velocity.x = drift.x;
            _velocity.z = drift.z;
        }

        /// <summary>The bottom of the drop: the rider stops dead (and stays until the reset).</summary>
        public void StopCrevasseFall()
        {
            if (!InCrevasse) return;
            _fallStopped = true;
            _velocity = Vector3.zero;
        }

        private void EndCrevasseFall()
        {
            InCrevasse = false;
            _fallStopped = false;

            if (_controllerOffForFall)
            {
                _controllerOffForFall = false;
                if (_controller != null) _controller.enabled = true;
            }
        }

        private void MovePlayer()
        {
            Vector3 motion = (_velocity + ExternalVelocity) * Time.deltaTime;
            if (_controller != null && _controller.enabled)
            {
                _supported = (_controller.Move(motion) & CollisionFlags.Below) != 0;
            }
            else
            {
                transform.position += motion;
                _supported = false;
            }
        }

        public void ApplyJumpForce(float force)
        {
            _isGrounded = false;
            _isJumping = true;
            _launched = true;
            _poppedFlight = false;
            AirTime = 0f;
            _leftSnowThisFrame = false;

            // Leave at full heading speed (transform.forward is always horizontal): the slope-projected
            // grounded velocity lost cos^2 of the deck angle. Off ice the board leaves the way it
            // was sliding.
            Vector3 launch = _grip < 1f ? new Vector3(_travel.x, 0f, _travel.z) : transform.forward;
            _velocity = launch * _currentSpeed;
            _velocity.y = force;

            ClearGroundSurface();
        }

        /// <summary>
        /// Adds speedBoost (m/s) to the board's speed, never past BoardSpeed.MaxScale times the base top
        /// (180 km/h): at or above every scaled top, so a boost is never clipped below a top the rider
        /// may hold. Above the held top a boost eases back down at the stepping's rate.
        /// </summary>
        public void ApplyBoost(float speedBoost)
        {
            _currentSpeed = Mathf.Clamp(_currentSpeed + speedBoost, 0f, MaxSpeedMs * BoardSpeed.MaxScale);
        }

        public void TriggerCrash(Vector3 impactPoint, float impactSpeed)
        {
            _currentSpeed = 0;
            _velocity = Vector3.zero;
            _isJumping = false;
            _launched = false;
            _poppedFlight = false;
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
        /// Zero all motion state (used when the rider is teleported, e.g. at run start). The rider
        /// starts regular again. The speed scales and their caller are untouched: only the caller
        /// (PowerupManager) changes them.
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

            IceAmount = 0f;
            _grip = 1f;
            Vector3 forward = transform.forward;
            SetTravel(forward.x, forward.z);

            // Out of any crevasse (the teleport has already put the rider back on the slope)
            EndCrevasseFall();

            // A terrain that was missing is looked for again
            if (_terrain == null) _terrainSought = false;

            _launched = false;
            _poppedFlight = false;
            AirTime = 0f;
            _settleOnBand = true;
            _supported = false;
            _leftSnowThisFrame = false;
            _swinging = false;
            _gradeSmoothed = 0f;
            _heldTop = BoardSpeed.Top(MaxSpeedMs, 0f, ScaleProduct());   // the scales themselves are kept: only their caller changes them

            // A run (or a teleport) starts regular
            if (RidingSwitch)
            {
                RidingSwitch = false;
                OnSwitchChanged?.Invoke(false);
            }

            OnMotionReset?.Invoke();
        }

        /// <summary>
        /// The rider was put down elsewhere (PlayerController.RelocateTo). The physics forgets the
        /// ground, the air and the motion (speed 0) and settles onto the snow below on the next check.
        /// Unlike ResetMotion it keeps MovementLocked (a wipeout carries on), the switch, the speed
        /// scales, the held top and the crevasse state, and it raises OnRelocated, never OnMotionReset
        /// (whose listeners end wipeouts).
        /// </summary>
        public void NotifyRelocated()
        {
            _velocity = Vector3.zero;
            _currentSpeed = 0f;
            _currentLeanAngle = 0f;
            _carveBoostAccumulator = 0f;
            _isJumping = false;
            _isGrounded = false;
            _isInPowder = false;
            _groundNormal = Vector3.up;
            ClearGroundSurface();
            IceAmount = 0f;
            _grip = 1f;
            Vector3 forward = transform.forward;
            SetTravel(forward.x, forward.z);

            _launched = false;
            _poppedFlight = false;
            AirTime = 0f;
            _settleOnBand = true;
            _supported = false;
            _leftSnowThisFrame = false;
            _swinging = false;

            OnRelocated?.Invoke();
        }
    }
}

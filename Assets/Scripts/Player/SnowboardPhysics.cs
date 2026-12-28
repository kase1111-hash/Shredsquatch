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

        // How far (m) under a rider caught in the air the snow is looked for
        private const float CaughtReach = 120f;
        private Vector3 _face;              // the last upright face the board turned along (flat, toward the rider)...
        private int _faceFrame = -1;        // ...and when
        private float _bounceHeading;       // a fence bounce: the nose swings to this...
        private bool _bounceTurning;        // ...while this is on
        private Vector3 _shove;             // and the board is pushed this way (flat, m/s), dying over BounceFenceRules.PushSeconds
        private float _shoveTime = BounceFenceRules.PushSeconds;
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
        private bool _groundIsSigned;          // ...or a built deck that pulls like snow (SignedDeck)
        private bool _groundIsIceDeck;         // ...or a built deck of ice (IceDeck)
        private float _trackUntil;             // the board is in a track until then (HoldTrack)
        private SnowBeltDeck _belt;            // ...or a moving walkway's (SnowBeltRules), and how long the board has been on it
        private SnowTunnelBank _bank;          // ...or the bank of a snow tunnel, which turns the nose back down
        private float _beltTime;
        private float _beltShare;
        private float _grip = 1f;
        private Vector3 _travel = Vector3.forward;   // flat, one long

        // Down a crevasse: no ground, no steering, no collisions, only the drop
        private bool _fallStopped;
        private bool _controllerOffForFall;

        // Air and landing (decision 3): a launch, a popped crest, how long off the snow, and whether the
        // controller stood on something at the end of its last move
        private bool _launched;               // ApplyJumpForce until touchdown
        private float _launchFall;            // m/s the slope falls away under a launch that follows it (ApplyJumpForce)
        private bool _poppedFlight;           // a crest threw the board off: falls at CrestPop.PopGravity
        private bool _settleOnBand = true;    // after a reset or a relocation the band grounds the rider at once
        private GrindSurface _crossTo;        // thrown across onto this rail (HopAcross), until down...
        private float _crossSeconds;          // ...within this long of leaving the other
        private bool _supported;              // CollisionFlags.Below from the last Move
        private bool _leftSnowThisFrame;      // rolled or popped off this frame (not launched)

        // Top speed (decision 13) and the speed perks (decision 12)
        private float _gradeSmoothed;         // grade along the way of travel, smoothed (BoardSpeed.Smooth)
        private float _heldTop;               // m/s, BoardSpeed.HoldTop of the target
        private readonly float[] _speedScales = NewScales();
        private readonly CornerSwing _corner = new CornerSwing();   // the way out from between two things pushed on at once
        private bool _swinging;               // a slow climb turning back toward the fall line

        // The deep carve and the pull (CarveRules), and the wipeout slide (SetWipeoutSlide): while it
        // is on, the body slides along _slideDir at _currentSpeed, and only while MovementLocked
        private CarveState _carve;
        private RideProfile _ride = RideProfile.Board;
        private bool _startPush;               // getting away from a stand (RideProfile.Started)
        private float _steer;                 // the stick as the ride follows it (RideProfile.Steer)
        private bool _slideActive;
        private Vector3 _slideDir = Vector3.forward;   // flat, one long
        private bool _movementLocked;

        /// <summary>m/s: a wipeout slide this slow or slower stops dead.</summary>
        private const float SlideStopSpeed = 0.05f;

        /// <summary>Seconds after a launch in which touching the snow is only leaving it.</summary>
        private const float LaunchClear = 0.1f;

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
        /// <summary>
        /// The board's lean, degrees (+ = carving right): up to Constants.Carving.CarveMaxAngle (44)
        /// steering, up to CarveRules.DeepLeanMax (56) in a deep carve.
        /// </summary>
        public float LeanAngle => _currentLeanAngle;
        public Vector3 Velocity => _velocity;
        public float Gravity => _gravity;

        /// <summary>
        /// How fast (m/s) a grounded rider is pressed down into the slope to keep contact. While
        /// grounded it is part of Velocity's downward share, on top of the motion along the slope.
        /// </summary>
        public float GroundStickSpeed => _groundStickSpeed;

        /// <summary>
        /// True while still climbing away from the snow after a jump (the ground ray is not consulted).
        /// A small hop down a steep slope climbs off the slope while it falls with it (ApplyJumpForce).
        /// </summary>
        public bool IsRising => _isJumping && _velocity.y + _launchFall > 0f;

        /// <summary>
        /// How fast (m/s) the snow right under the board climbs along a launch from here, which leaves
        /// level at the board's speed; negative downhill, 0 off the snow.
        /// </summary>
        public float FaceRise
        {
            get
            {
                Vector3 way = LaunchWay;
                return _isGrounded ? -BoardSpeed.GradeAlong(way.x, way.z, _groundNormal.x, _groundNormal.y, _groundNormal.z) * _currentSpeed : 0f;
            }
        }

        /// <summary>
        /// How fast (m/s) the slope climbs along a launch from here (JumpRules.SlopeRise): negative
        /// downhill, 0 off the snow and off an edge. On the mountain it looks past the bump or the dip
        /// under the board, with one ray at the snow a hop would land on: read it once a launch.
        /// </summary>
        public float SlopeRise
        {
            get
            {
                float face = FaceRise;
                if (!_isGrounded || !_groundIsTerrain) return face;

                float average = -_gradeSmoothed * _currentSpeed;
                float reach = Mathf.Max(CrestPop.Reach, _currentSpeed * JumpRules.HopSeconds(_gravity));
                Vector3 from = transform.position + LaunchWay * reach + Vector3.up * reach;
                if (!Physics.Raycast(from, Vector3.down, out RaycastHit hit, 3f * reach, _groundMask, QueryTriggerInteraction.Ignore)
                    || hit.collider.GetComponent<TerrainChunk>() == null)
                {
                    return Mathf.Min(face, average);
                }
                float ahead = (hit.point.y - transform.position.y) / reach * _currentSpeed;
                return JumpRules.SlopeRise(face, average, ahead);
            }
        }

        // The way a launch leaves: where the board points, or on ice the way it is sliding
        private Vector3 LaunchWay => _grip < 1f ? new Vector3(_travel.x, 0f, _travel.z) : transform.forward;

        /// <summary>Collider under the ground ray; null when airborne or rising.</summary>
        public Collider GroundCollider { get; private set; }

        /// <summary>
        /// True while the ground under the ray is the mountain's own snow (a terrain chunk): not
        /// a box, a rail, a kicker or the invisible start box, and not the air.
        /// </summary>
        public bool GroundIsTerrain => _groundIsTerrain;

        /// <summary>True while the ground under the ray is a built deck that pulls like snow (SignedDeck).</summary>
        public bool GroundIsSigned => _groundIsSigned;

        /// <summary>True while the board rides on a snow belt.</summary>
        public bool OnBelt => _belt != null;

        /// <summary>How much of its push the belt underfoot gives, 0 (none, or no belt) to 1: less for a board that points across it, none while braking.</summary>
        public float BeltPush => _belt != null ? _beltShare : 0f;

        // The pull and the top speed follow the grade along the board, signed
        private bool PullsLikeSnow => _groundIsTerrain || _groundIsSigned;

        /// <summary>The park box the heading is locked to, or null when not riding one.</summary>
        public GrindSurface CurrentGrindSurface => _boxLocked ? _lockedSurface : null;

        /// <summary>
        /// While true (ragdoll / recovery) no acceleration or steering is applied, and any deep carve
        /// lets go. Gravity and ground contact keep running so the rider stays on the slope; a wipeout
        /// slide (SetWipeoutSlide) moves the body only while it is true. Setting it false ends the slide.
        /// </summary>
        public bool MovementLocked
        {
            get => _movementLocked;
            set
            {
                _movementLocked = value;
                _startPush = false;
                if (!value) _slideActive = false;
            }
        }

        /// <summary>
        /// Extra velocity (m/s) from outside the rider, added to every move: Storm Mode's wind.
        /// Whoever sets it must keep it current and zero it when done. Cleared by ResetMotion.
        /// </summary>
        public Vector3 ExternalVelocity { get; set; }

        /// <summary>
        /// Extra turn from outside the rider while steering on the snow, as a share of the board's turn
        /// at full steer just now (+ = right): Storm Mode's wind on the nose. Being a share, it always
        /// leaves the rest of the steering, on ice too. The board turns and does not lean: the lean
        /// follows the stick. Kept current and zeroed like ExternalVelocity.
        /// </summary>
        public float ExternalTurn { get; set; }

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
        /// crest counts. Never in a crevasse or a wipeout, nor while a second rail catches the rider (HopAcross).
        /// </summary>
        public bool InTrickAir => !_isGrounded && !InCrevasse && !MovementLocked && !Crossing && (_launched || AirTime >= SpinRules.AirGrace);

        /// <summary>Thrown across from one rail to the one beside it (HopAcross), and not down on it yet.</summary>
        public bool Crossing => _crossTo != null && !_isGrounded;

        /// <summary>
        /// The controller stood on something at the end of its last move (its Below flag), snow or
        /// not. With IsGrounded false, the rider is held up by something that is not snow.
        /// </summary>
        public bool Supported => _supported;

        /// <summary>How fast the rider was coming down (m/s, 0 or more) when the board last met the ground out of the air.</summary>
        public float TouchdownFall { get; private set; }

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
        /// speed an untucked board settles to; Nitro and Stomp scale the top only. 1 is none. Clamped to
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
            float target = TopNow();
            if (target > _heldTop) _heldTop = target;   // a rise counts this very frame (a kick from ApplyBoost holds)
        }

        /// <summary>The board is in the water of a hot spring, which takes its speed (HotSpringRules). HotSpringWatcher says so, and says when it is out.</summary>
        public bool InWater { get; set; }

        /// <summary>
        /// What is being ridden (RideSwitcher): the board unless told otherwise. A ride with no switch
        /// always faces ahead.
        /// </summary>
        public RideProfile Ride
        {
            get => _ride;
            set
            {
                bool other = value.IsSled != _ride.IsSled;
                if (other) EndCarve(CarveEnd.Cancelled, true);
                _ride = value;
                if (other) _heldTop = TopNow();
                _steer = 0f;
                SledPull = 0f;
                SledCap = float.PositiveInfinity;
                if (value.HasSwitch || !RidingSwitch) return;
                RidingSwitch = false;
                OnSwitchChanged?.Invoke(false);
            }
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

        // The deep carve (CarveRules) and the wipeout slide

        /// <summary>The deep carve's share of the board, 0..1, after the ice's (0 on bare ice). Rises over CarveRules.DepthIn from a press, falls over CarveRules.Linger once let go. Tracks, spray and the carve sound read it.</summary>
        public float CarveDepth => CarveRules.Share(in _carve, _grip);

        /// <summary>+1 deep-carving on the right edge, -1 left, 0 none (includes the run-out).</summary>
        public int DeepCarveSide => _carve.Side != 0 ? _carve.Side : (_carve.Linger > 0f ? _carve.LingerSide : 0);

        /// <summary>True while a deep carve is latched (not during the run-out). TouchControls passes it to TouchPad.Step.</summary>
        public bool DeepCarving => _carve.Side != 0;

        /// <summary>The stick to pose the rider by on the snow, -1..1: SteerInput, unless the deep carve's side x CarveDepth is larger in size, then that.</summary>
        public float CarveSteer
        {
            get
            {
                float steer = _input != null ? _input.SteerInput : 0f;
                float deep = DeepCarveSide * CarveDepth;
                return Mathf.Abs(deep) > Mathf.Abs(steer) ? deep : steer;
            }
        }

        /// <summary>The pull's stored turn, signed degrees (0..+-20): a hard ordinary carve held one way a while keeps pulling.</summary>
        public float CarvePull => _carve.Pull;

        /// <summary>Why the last deep carve let go (None after a reset or a relocation).</summary>
        public CarveEnd LastCarveEnd => _carve.LastEnd;

        /// <summary>A deep carve was latched, or switched edge: side +1 right, -1 left.</summary>
        public event System.Action<int> OnDeepCarveStart;

        /// <summary>A deep carve let go, or began its run-out: raised once per carve, with why.</summary>
        public event System.Action<CarveEnd> OnDeepCarveEnd;

        /// <summary>The ground's normal under the board (Vector3.up in the air or after a reset).</summary>
        public Vector3 GroundNormal => _isGrounded ? _groundNormal : Vector3.up;

        /// <summary>
        /// The board's speed (km/h) as the latest crash began, before TriggerCrash stopped it: on the
        /// snow its speed then, in the air the speed it left the snow with. For the tumble and slide it
        /// starts. A crash during a wipeout slide keeps the first crash's speed.
        /// </summary>
        public float LastSpeedKmh { get; private set; }

        /// <summary>True while a wipeout slide moves the body.</summary>
        public bool WipeoutSliding => _slideActive;

        /// <summary>Multiplies the board's speed by factor (clamped 0..1; NaN reads 1). For a sketchy landing (LandingJudge.SketchySpeedFactor, 0.85).</summary>
        public void ApplyLandingSlow(float factor)
        {
            float f = float.IsNaN(factor) ? 1f : Mathf.Clamp01(factor);
            _currentSpeed *= f;
            _velocity.x *= f;
            _velocity.z *= f;
        }

        /// <summary>
        /// As TriggerCrash(impactPoint, impactSpeed), but the body slides on along slideDirection
        /// (flattened) at slideSpeed m/s while MovementLocked, until SetWipeoutSlide or
        /// StopWipeoutSlide change it; in the air it is carried ballistically under normal gravity.
        /// A zero direction, a speed of 0.05 m/s or less, or a board that is not MovementLocked stops
        /// dead, as the 2-argument form always does. Lets any deep carve go. Raises OnCrash.
        /// </summary>
        public void TriggerCrash(Vector3 impactPoint, float impactSpeed, Vector3 slideDirection, float slideSpeed)
        {
            if (!_slideActive) LastSpeedKmh = CurrentSpeedKmh;
            EndCarve(CarveEnd.Cancelled, true);
            _isJumping = false;
            _launched = false;
            _poppedFlight = false;
            _crossTo = null;

            if (MovementLocked && TryFlat(slideDirection, out Vector3 dir) && slideSpeed > SlideStopSpeed)
            {
                // The velocity is kept: ApplyGravity rebuilds it along the slide this frame
                _slideActive = true;
                _slideDir = dir;
                _currentSpeed = Mathf.Min(slideSpeed, MaxSpeedMs * BoardSpeed.MaxScale);
            }
            else
            {
                _slideActive = false;
                _currentSpeed = 0f;
                _velocity = Vector3.zero;
            }
            OnCrash?.Invoke();
        }

        /// <summary>
        /// While MovementLocked: the body slides along direction (flattened) at speedMs this frame,
        /// on the snow and, as a ballistic carry under normal gravity, in the air (a knock-off from a
        /// chair or a cable). CrashHandler calls it every frame of the tumble. A zero or non-finite
        /// direction, or a speed of 0.05 m/s or less, stops it. The speed is capped at the board's
        /// highest (180 km/h). Ignored when not locked, so a stray call cannot steer a riding board.
        /// </summary>
        public void SetWipeoutSlide(Vector3 direction, float speedMs)
        {
            if (!MovementLocked) return;
            if (!TryFlat(direction, out Vector3 dir) || !(speedMs > SlideStopSpeed))
            {
                StopWipeoutSlide();
                return;
            }
            _slideActive = true;
            _slideDir = dir;
            _currentSpeed = Mathf.Min(speedMs, MaxSpeedMs * BoardSpeed.MaxScale);
        }

        /// <summary>Stops the wipeout slide: speed 0, and no more carry across the snow or the air. Ignored when not MovementLocked.</summary>
        public void StopWipeoutSlide()
        {
            if (!MovementLocked) return;
            _slideActive = false;
            _currentSpeed = 0f;
            _velocity.x = 0f;
            _velocity.z = 0f;
        }

        /// <summary>The 0-argument form at Constants.Speed.WipeoutRecovery (30 km/h): relocations and respawns.</summary>
        public void SetSpeedAfterRecovery()
        {
            SetSpeedAfterRecovery(Constants.Speed.WipeoutRecovery);
        }

        /// <summary>
        /// Back on the board at kmh (clamped to 0..180; NaN reads 0), going the way it faces. Clears
        /// the wipeout slide and the carve.
        /// </summary>
        public void SetSpeedAfterRecovery(float kmh)
        {
            _slideActive = false;
            EndCarve(CarveEnd.Cancelled, true);
            float speed = kmh * KmhToMs;
            if (!(speed > 0f)) speed = 0f;
            _currentSpeed = Mathf.Min(speed, MaxSpeedMs * BoardSpeed.MaxScale);
            Vector3 forward = transform.forward;
            SetTravel(forward.x, forward.z);
        }

        /// <summary>
        /// As SetSpeedAfterRecovery(kmh), facing headingDeg (0 straight down the mountain, clamped to
        /// the heading limit +-80; a non-finite heading keeps the board's); the travel follows. A
        /// turn raises OnHeadingCorrected, so the rider's pose glides round.
        /// </summary>
        public void SetSpeedAfterRecovery(float kmh, float headingDeg)
        {
            if (!float.IsNaN(headingDeg) && !float.IsInfinity(headingDeg))
            {
                Vector3 euler = transform.eulerAngles;
                float yaw = Mathf.DeltaAngle(0f, euler.y);
                float heading = Mathf.Clamp(Mathf.DeltaAngle(0f, headingDeg), -_maxHeadingAngle, _maxHeadingAngle);
                if (!Mathf.Approximately(heading, yaw))
                {
                    euler.y = heading;
                    transform.eulerAngles = euler;
                    OnHeadingCorrected?.Invoke(Mathf.DeltaAngle(yaw, heading));
                }
            }
            SetSpeedAfterRecovery(kmh);
        }

        /// <summary>
        /// As SetSpeedAfterRecovery(kmh, headingDeg) with the heading of a world direction (flattened;
        /// a zero direction keeps the board's heading). CrashHandler restarts at
        /// Constants.Speed.CrashRestart this way.
        /// </summary>
        public void SetSpeedAfterRecovery(float kmh, Vector3 heading)
        {
            if (TryFlat(heading, out Vector3 dir))
                SetSpeedAfterRecovery(kmh, Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg);
            else
                SetSpeedAfterRecovery(kmh);
        }

        /// <summary>A world direction made flat and one long; false for a zero or non-finite one.</summary>
        private static bool TryFlat(Vector3 direction, out Vector3 flat)
        {
            flat = new Vector3(direction.x, 0f, direction.z);
            float length = flat.magnitude;
            if (!(length > 1e-4f) || float.IsInfinity(length))
            {
                flat = Vector3.zero;
                return false;
            }
            flat /= length;
            return true;
        }

        /// <summary>A deep carve lets go at once (no run-out); OnDeepCarveEnd is raised if one was latched.</summary>
        private void EndCarve(CarveEnd why, bool clearPull)
        {
            bool latched = _carve.Side != 0;
            CarveRules.Release(ref _carve, why, clearPull);
            if (latched) OnDeepCarveEnd?.Invoke(why);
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
            GameManager game = GameManager.Instance;
            if (game?.CurrentState != GameState.Playing)
            {
                if (JustCaught(game)) ComeDown(Time.deltaTime);
                return;
            }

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
                TurnWithBelt();
                RideTunnelBank();
                SwingToFallLine();
            }
            else
            {
                // A wipeout (or a crevasse) lets any deep carve go and clears the pull
                EndCarve(CarveEnd.Cancelled, true);
                _beltTime = 0f;
                _beltShare = 0f;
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
                // A hop that follows the slope down may meet the snow early, where the slope flattens or a
                // mogul stands in the way: that is a landing, once it has had time to leave the snow at all
                bool met = _supported && _velocity.y <= 0f && AirTime > LaunchClear;
                if (IsRising && !met)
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

            // A cliff's face is a wall, not ground (boxes, decks and ramps are whatever angle they are)
            if (hitSnow && CrestPop.TooSteep(hit.normal.y) && hit.collider.GetComponent<TerrainChunk>() != null) hitSnow = false;
            if (hitSnow && hit.normal.y < WallRules.SoftUp && SoftWall.Is(hit.collider)) hitSnow = false;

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
                if (!wasGrounded) TouchdownFall = Mathf.Max(0f, -_velocity.y);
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
                    _groundIsSigned = !_groundIsTerrain && hit.collider.GetComponentInParent<SignedDeck>() != null;
                    _groundIsIceDeck = !_groundIsTerrain && hit.collider.GetComponentInParent<IceDeck>() != null;
                    _belt = _groundIsSigned ? hit.collider.GetComponentInParent<SnowBeltDeck>() : null;
                    _bank = _groundIsSigned ? hit.collider.GetComponent<SnowTunnelBank>() : null;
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
                _crossTo = null;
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
            if (!_groundIsTerrain || (_boxLocked && _lockedSurface != null) || MovementLocked || _ride.IsSled) return false;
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
            _groundIsSigned = false;
            _groundIsIceDeck = false;
            _belt = null;
            _bank = null;
            _boxLocked = false;
            _lockedSurface = null;
        }

        /// <summary>
        /// How icy it is underfoot: the mountain's own ice, or a built deck marked as ice (IceDeck). Any other
        /// box or ramp and the air are not, so the board grips as on snow there.
        /// </summary>
        private void UpdateGrip()
        {
            if (!_isGrounded) IceAmount = 0f;
            else if (_groundIsIceDeck) IceAmount = 1f;
            else IceAmount = _groundIsTerrain ? SampleIce() : 0f;
            _grip = _ride.Grip(IceGrip.Grip(IceAmount));
        }

        private float SampleIce()
        {
            double z = CourseOrigin.CourseZ(transform.position.z);
            if (z < GlacierLayout.StartZ) return 0f;

            TerrainGenerator terrain = FindTerrain();
            if (terrain == null) return 0f;
            return (float)GlacierLayout.IceUnderfoot(terrain.Seed, terrain.Features, transform.position.x, z);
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
            // A sled's runners go over a box as over snow
            if (_groundSurface == null || _ride.IsSled)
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
            // (a ride that has no switch hops round instead: the rider's pose sees to it)
            bool switched = turnedRound && _ride.HasSwitch;
            if (switched) RidingSwitch = !RidingSwitch;

            if (!Mathf.Approximately(heading, yaw))
            {
                euler.y = heading;
                transform.eulerAngles = euler;
                OnHeadingCorrected?.Invoke(Mathf.DeltaAngle(yaw, heading));
            }

            if (switched) OnSwitchChanged?.Invoke(RidingSwitch);
        }

        /// <summary>
        /// The top speed for this frame: the grade along the way of travel on the mountain's own snow and
        /// on signed decks, smoothed (it holds its value in the air, on boxes and other decks), the speed scales, and the hold
        /// (rises at once, falls at most BoardSpeed.TopFallKmh per second).
        /// </summary>
        private void UpdateTopSpeed()
        {
            float dt = Time.deltaTime;
            if (_isGrounded && PullsLikeSnow)
            {
                Vector3 way = _grip < 1f ? _travel : transform.forward;
                float grade = BoardSpeed.GradeAlong(way.x, way.z, _groundNormal.x, _groundNormal.y, _groundNormal.z);
                _gradeSmoothed = BoardSpeed.Smooth(_gradeSmoothed, grade, dt);
            }
            _heldTop = BoardSpeed.HoldTop(_heldTop, TopNow(), dt);
        }

        // The golden skis are on nobody's sled
        private float SledScale => ScaleProduct() / Mathf.Max(0.5f, CruiseScale);
        private float TopNow() => _ride.IsSled ? DogSledRules.Limit(SledScale) : BoardSpeed.Top(MaxSpeedMs, _gradeSmoothed, ScaleProduct());

        private void HandleMovement()
        {
            if (!_isGrounded) return;

            // The slope's pull (steeper is faster), tuck, brake, powder drag, the top speed and the
            // drift back to cruising speed when not tucked. On ice the edges hold less: the slope
            // pulls harder, the brakes are weak and the board runs a little faster (IceGrip, which
            // BoardSpeed.Step calls as it is). On the mountain's snow the pull follows the grade
            // along the board, signed: angled across a slope it pulls less, and a climbing face slows
            // the board (BoardSpeed); signed decks (roofs, their ramps) pull the same way. Boxes, other
            // decks and the start box pull as they always have (the deck's whole angle).
            float slopeAngle;
            if (PullsLikeSnow || _ride.IsSled)
            {
                Vector3 way = _grip < 1f ? _travel : transform.forward;
                slopeAngle = BoardSpeed.SlopeAngle(BoardSpeed.GradeAlong(way.x, way.z, _groundNormal.x, _groundNormal.y, _groundNormal.z));
            }
            else
            {
                slopeAngle = Vector3.Angle(_groundNormal, Vector3.up);
            }
            float before = _currentSpeed;
            if (_ride.IsSled)
            {
                _currentSpeed = DogSledRules.Step(before, slopeAngle, _input.IsTucking, _input.IsBraking, _steer, _isInPowder, _grip, SledScale, Time.deltaTime);
                if (_currentSpeed > SledCap) _currentSpeed = Mathf.Max(SledCap, before - SledCapBrake * Time.deltaTime);
                RideBelt(before);
                if (InWater) _currentSpeed = HotSpringRules.Speed(_currentSpeed, Time.deltaTime);
                return;
            }
            _currentSpeed = BoardSpeed.Step(_currentSpeed, slopeAngle, _slopeAcceleration,
                _input.IsTucking, _tuckSpeedBonus, _input.IsBraking, _brakeStrength, _isInPowder,
                _heldTop, CruiseScale, Time.deltaTime, _grip);
            // The bike gets away from a stand by itself, flat ground or not (on the board this does nothing)
            _currentSpeed = _ride.Started(ref _startPush, before, _currentSpeed, slopeAngle, _input.IsBraking, Time.deltaTime);
            RideBelt(before);
            if (InWater) _currentSpeed = HotSpringRules.Speed(_currentSpeed, Time.deltaTime);
        }

        /// <summary>A snow belt underfoot brings the board up to speed (SnowBeltRules); nowhere else does this do anything.</summary>
        private void RideBelt(float before)
        {
            if (_belt == null)
            {
                _beltTime = 0f;
                _beltShare = 0f;
                return;
            }
            bool easy = GameManager.Instance != null && GameManager.Instance.CurrentDifficulty == Difficulty.Easy;
            _beltShare = _input.IsBraking ? 0f : SnowBeltRules.Share(Mathf.DeltaAngle(transform.eulerAngles.y, _belt.AxisYaw), easy);
            _currentSpeed = SnowBeltRules.Speed(before, _currentSpeed, TopSpeedKmh, _beltShare, _beltTime, Time.deltaTime);
            _beltTime += Time.deltaTime;
        }

        /// <summary>A board that nobody steers comes round to the way the belt under it runs.</summary>
        private void TurnWithBelt()
        {
            if (_belt == null) return;
            float turn = SnowBeltRules.Turn(transform.eulerAngles.y, _belt.AxisYaw, _input.SteerInput, _carve.Side != 0, _beltShare, Time.deltaTime);
            if (turn != 0f) transform.Rotate(0f, turn, 0f, Space.World);
        }

        /// <summary>
        /// Steering on the snow (CarveRules): the plain steer, the deep carve a held bumper keeps and the
        /// pull of a long hard carve, all scaled away on the glacier's ice. On a box the heading
        /// follows the box. Off the snow the carve is held for a mogul hop and lets go after
        /// CarveRules.AirKeep.
        /// </summary>
        private void HandleCarving()
        {
            if (!_isGrounded)
            {
                bool latched = _carve.Side != 0;
                CarveRules.InTheAir(ref _carve, AirTime);
                if (latched && _carve.Side == 0) OnDeepCarveEnd?.Invoke(CarveEnd.Air);
                return;
            }

            if (_boxLocked && _lockedSurface != null)
            {
                EndCarve(CarveEnd.Cancelled, true);

                // On a box the heading follows the box axis; steer input only drives RailGrindController's balance game.
                float yaw = Mathf.DeltaAngle(0f, transform.eulerAngles.y);
                float newYaw = Mathf.MoveTowardsAngle(yaw, _lockedSurface.AxisYaw, Constants.Box.HeadingSnapRate * Time.deltaTime);
                transform.rotation = Quaternion.Euler(0f, newYaw, 0f);

                // Flatten off the edge; RiderAnimator sets the board's lean from LeanAngle
                _currentLeanAngle = Mathf.Lerp(_currentLeanAngle, 0f, Time.deltaTime * 5f);

                _carveBoostAccumulator = 0f;
                return;
            }

            float dt = Time.deltaTime;
            if (_ride.IsSled)
            {
                SteerSled(dt);
                return;
            }
            int sideBefore = _carve.Side;
            _steer = _ride.Steer(_steer, _input.SteerInput, dt);
            var frame = new CarveInput
            {
                Steer = _steer,
                Press = _input.BumperPressed,
                Hold = _input.CarveHeld,
                Braking = _input.IsBraking,
                SpeedKmh = CurrentSpeedKmh,
                Grip = _grip,
                Heading = Mathf.DeltaAngle(0f, transform.eulerAngles.y),
                MaxHeading = _maxHeadingAngle,
                TurnSpeed = _turnSpeed * _ride.TurnShare,
                TrimLess = _ride.TrimLess,
                Dt = dt
            };
            CarveStep step = CarveRules.Step(ref _carve, in frame);

            // Latched or switched edge; let go or began the run-out (raised once a carve)
            if (_carve.Side != 0 && _carve.Side != sideBefore) OnDeepCarveStart?.Invoke(_carve.Side);
            else if (sideBefore != 0 && _carve.Side == 0) OnDeepCarveEnd?.Invoke(_carve.LastEnd);

            // Lean and turn (RiderAnimator puts the board on edge from LeanAngle). With no deep carve
            // and no pull these are the plain steer's, lazier on ice, exactly as before.
            _currentLeanAngle = Mathf.Lerp(_currentLeanAngle, step.TargetLean, dt * step.LeanRate * _ride.LeanShare);
            transform.Rotate(0, step.Yaw, 0);
            if (ExternalTurn != 0f) transform.Rotate(0, ExternalTurn * IceGrip.Turn(frame.TurnSpeed, frame.Grip) * dt, 0);

            // A deep edge in the snow costs a little speed
            if (step.Scrub > 0f) _currentSpeed *= Mathf.Exp(-step.Scrub * dt);

            // A deep carve holds its edge (no edge catch, no carve boost) until its lean drains back
            bool held = CarveRules.HoldsEdge(in _carve, _currentLeanAngle);
            float absLean = Mathf.Abs(_currentLeanAngle);
            if (!held && absLean >= Constants.Carving.EdgeCatchAngle)
            {
                TriggerEdgeCatch();
                return;
            }

            // Apply carve boost (in the carve zone, up to and including max carve angle)
            if (!held && absLean >= Constants.Carving.CarveMinAngle && absLean <= Constants.Carving.CarveMaxAngle)
            {
                _carveBoostAccumulator += dt;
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
        /// A dogsled's bends: wide ones that it eases into, with no edge to set and none to catch. Its team pulls it a little to one side
        /// of what they see ahead (SledPull).
        /// </summary>
        private void SteerSled(float dt)
        {
            _steer = _ride.Steer(_steer, Mathf.Clamp(_input.SteerInput, -1f, 1f), dt);
            float heading = Mathf.DeltaAngle(0f, transform.eulerAngles.y);
            float turn = DogSledRules.Turn(Mathf.Clamp(_steer + SledPull + ExternalTurn, -1f, 1f), _currentSpeed, _grip, heading, _maxHeadingAngle, dt);
            if (turn != 0f) transform.Rotate(0f, turn, 0f, Space.World);
            float lean = dt > 0f ? DogSledRules.Lean(turn / dt, _currentSpeed) : 0f;
            _currentLeanAngle = Mathf.Lerp(_currentLeanAngle, lean, 1f - Mathf.Exp(-6f * dt));
            _carveBoostAccumulator = 0f;
        }

        /// <summary>
        /// What a dogsled's team does of its own accord, every frame that it is ridden (PlayerDogSled): -1 to 1 of full steer to go round
        /// something ahead, and no faster than this (m/s) past it; +Infinity for as fast as it goes.
        /// </summary>
        public float SledPull { get; set; }
        public float SledCap { get; set; } = float.PositiveInfinity;

        /// <summary>How hard a team that sees something in its way holds back (m/s per second).</summary>
        private const float SledCapBrake = 11f;

        /// <summary>On the bank of a snow tunnel the nose comes round and back down to the floor, as in a half pipe (SnowTunnelRide); nowhere else does this do anything.</summary>
        private void RideTunnelBank()
        {
            if (_bank == null || !_isGrounded) return;
            Vector3 way = _bank.WayAt(CourseOrigin.CourseZ(transform.position.z));
            float turn = SnowTunnelRide.Turn(Mathf.DeltaAngle(0f, transform.eulerAngles.y), _groundNormal.x, _groundNormal.y, _groundNormal.z,
                way.x, way.z, _currentSpeed, _gravity, Mathf.Abs(_input.SteerInput) > 0.2f, Time.deltaTime);
            if (turn != 0f) transform.Rotate(0f, turn, 0f, Space.World);
        }

        /// <summary>
        /// A slow board climbing a face for a while (a couloir wall) turns back down it, as a board on its
        /// edge slides round (BoardSpeed.Swinging/SwingSpeed). Only on the mountain's own snow and signed
        /// decks (a banked wall), off boxes.
        /// </summary>
        private void SwingToFallLine()
        {
            if (!_isGrounded || !PullsLikeSnow || (_boxLocked && _lockedSurface != null))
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

                if (_slideActive)
                {
                    // A wipeout slide: the body goes where CrashHandler says, at its speed over the
                    // ground. CrashHandler plans the slide in flat metres, so the flat part is kept
                    // whole and only tipped onto the slope; projecting it onto the slope would cut it
                    // by cos^2 of the grade, and CrashHandler's tracking would then lurch to catch up.
                    float upright = Mathf.Max(_groundNormal.y, 0.1f);
                    float sx = _slideDir.x * _currentSpeed, sz = _slideDir.z * _currentSpeed;
                    _velocity = new Vector3(sx, -(sx * _groundNormal.x + sz * _groundNormal.z) / upright, sz);
                    _velocity.y -= _groundStickSpeed;
                    TrackTravel();
                    return;
                }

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
                if (Time.time < _trackUntil && !_boxLocked) _velocity = AlongTrack(_velocity.magnitude);
                _velocity.y -= _groundStickSpeed;
            }
            else
            {
                // Rolled or popped off the snow: the press into it is given back once (a launch sets its own rise)
                if (_leftSnowThisFrame) _velocity.y += _groundStickSpeed;

                // A wipeout slide off a height (a chair, a cable) carries the body on, under normal gravity
                if (_slideActive)
                {
                    _velocity.x = _slideDir.x * _currentSpeed;
                    _velocity.z = _slideDir.z * _currentSpeed;
                }

                // A crest's pop falls at CrestPop.PopGravity times gravity: moguls give hops, not flights
                float gravity = _poppedFlight && !_slideActive ? _gravity * CrestPop.PopGravity : _gravity;
                _velocity.y -= gravity * Time.deltaTime;

                if (_crossTo != null) SteerAcross();

                // Held up by something that is not snow (the ray misses, the controller stands on it): no fall builds up
                if (_supported && _velocity.y < -_groundStickSpeed) _velocity.y = -_groundStickSpeed;
            }

            TrackTravel();
        }

        /// <summary>
        /// The board is in a track cut in the snow (a ski jump's): for a moment it goes just where it points, and does not slip down a
        /// slope that tips to one side. Called every frame that it is in one.
        /// </summary>
        public void HoldTrack() => _trackUntil = Time.time + 0.1f;

        private Vector3 AlongTrack(float speed)
        {
            Vector3 way = transform.forward;
            if (!TryFlat(way, out way)) return _velocity;
            way.y = -(way.x * _groundNormal.x + way.z * _groundNormal.z) / Mathf.Max(_groundNormal.y, 0.1f);
            return speed * way.normalized;
        }

        /// <summary>
        /// Off the ice the board goes where it points, and in the air where it flies; that is
        /// where a slide starts from when it reaches (or lands on) the ice.
        /// </summary>
        private void TrackTravel()
        {
            if (_isGrounded)
            {
                if (_slideActive)
                {
                    SetTravel(_slideDir.x, _slideDir.z);
                    return;
                }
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

        /// <summary>
        /// Off the lip of a gap too short, at this speed, to fall into (CrevasseWatcher): the board is no lower than
        /// height and comes down at no more than fall m/s, until it is on the snow across it. Nothing on the snow or in a wipeout.
        /// </summary>
        public void SkimOver(float height, float fall)
        {
            if (_isGrounded || InCrevasse || MovementLocked) return;
            if (_velocity.y < -fall) _velocity.y = -fall;
            float up = height - transform.position.y;
            if (up <= 0f) return;
            if (_controller != null && _controller.enabled) _controller.Move(new Vector3(0f, up, 0f));
            else transform.position += new Vector3(0f, up, 0f);
        }

        /// <summary>The run is over and the Sasquatch or the avalanche has the rider: what was in the air still comes down (it is watched from outside).</summary>
        internal static bool JustCaught(GameManager game) =>
            game != null && game.CurrentState == GameState.GameOver && (game.LastEndReason == RunEndReason.Caught || game.LastEndReason == RunEndReason.Buried);

        // From where the rider was caught straight down onto the snow, a rail's fence or a roof. Nothing is told of
        // it: the run and its last trick are over
        private void ComeDown(float dt)
        {
            if (_isGrounded || InCrevasse) return;

            Vector3 at = transform.position;
            if (!Physics.Raycast(at + Vector3.up * 0.1f, Vector3.down, out RaycastHit snow, CaughtReach, _groundMask, QueryTriggerInteraction.Ignore)) return;
            _velocity = new Vector3(0f, Mathf.Min(_velocity.y, 0f) - _gravity * dt, 0f);
            at.y += _velocity.y * dt;
            if (at.y <= snow.point.y)
            {
                at.y = snow.point.y;
                _velocity = Vector3.zero;
                _isGrounded = true;
            }
            transform.position = at;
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
            EndCarve(CarveEnd.Cancelled, true);
            MovementLocked = true;
            _slideActive = false;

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
            ExternalTurn = 0f;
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
            Vector3 motion = (_velocity + ExternalVelocity + StepBounce(Time.deltaTime)) * Time.deltaTime;
            if (_controller != null && _controller.enabled)
            {
                Vector3 from = transform.position;
                CollisionFlags touched = _controller.Move(motion);
                if (_faceFrame == Time.frameCount && WallRules.Swallowed(motion.x, motion.z,
                    transform.position.x - from.x, transform.position.z - from.z, _face.x, _face.z, out float alongX, out float alongZ))
                {
                    // Pressed into the crease between a face and the snow, the controller stops dead: once more, along it
                    touched |= _controller.Move(new Vector3(alongX, 0f, alongZ));
                }
                _supported = (touched & CollisionFlags.Below) != 0;

                // Head against a ceiling: the rise ends there, or the rider would hang under it until it ran out
                if ((touched & CollisionFlags.Above) != 0 && !_isGrounded && _velocity.y > 0f)
                {
                    _velocity.y = 0f;
                    _launchFall = 0f;
                }
            }
            else
            {
                transform.position += motion;
                _supported = false;
            }
        }

        /// <summary>A fence has just thrown the board off (BounceOff), or the rider slipped off a rail (Shove): the push has not died away yet.</summary>
        public bool IsBouncing => _shoveTime < BounceFenceRules.PushSeconds;

        /// <summary>
        /// The board bounces off a fence (BounceFenceRules): its nose swings quickly to heading (degrees from
        /// straight downhill) and it is pushed away at push m/s, which dies over a quarter second. In the air
        /// the flight itself is turned back from the fence. away: flat, one long. Costs no speed (CrashHandler
        /// sees to that). Nothing on a box or a rail, or in a wipeout.
        /// </summary>
        public void BounceOff(Vector3 away, float heading, float push)
        {
            if (MovementLocked || InCrevasse || _boxLocked || !TryFlat(away, out Vector3 n)) return;
            if (!_isGrounded)
            {
                BounceFenceRules.AirBounce(ref _velocity.x, ref _velocity.z, n.x, n.z);
                return;
            }

            _bounceHeading = heading;
            _bounceTurning = true;
            Shove(n, push);
            _face = n;
            _faceFrame = Time.frameCount;

            // On ice the board goes on the way it was sliding: that comes off the fence too
            if (_grip < 1f)
            {
                double yaw = heading * System.Math.PI / 180.0;
                _travel = new Vector3((float)System.Math.Sin(yaw), 0f, (float)System.Math.Cos(yaw));
            }
        }

        /// <summary>Pushed sideways at push m/s (flat; dying over a quarter second) whatever the board does: off a fence, or off a rail.</summary>
        public void Shove(Vector3 way, float push)
        {
            if (!TryFlat(way, out Vector3 n)) return;
            _shove = n * push;
            _shoveTime = 0f;
        }

        /// <summary>
        /// Slipped off a rail, a ledge or a cable: pushed off it at push m/s, the nose turned turn degrees away
        /// from it, keeping keep of the speed. way: flat, toward the side slipped to.
        /// </summary>
        public void SlipOff(Vector3 way, float push, float turn, float keep)
        {
            if (MovementLocked || InCrevasse || !TryFlat(way, out Vector3 n)) return;
            _currentSpeed *= Mathf.Clamp01(keep);
            Shove(n, push);
            _velocity += n * push;      // off a high one the fall itself drifts away; on the snow this is set anew

            float heading = Mathf.DeltaAngle(0f, transform.eulerAngles.y);
            float side = n.x * transform.forward.z - n.z * transform.forward.x >= 0f ? 1f : -1f;
            _bounceHeading = Mathf.Clamp(heading + side * turn, -_maxHeadingAngle, _maxHeadingAngle);
            _bounceTurning = true;
        }

        /// <summary>
        /// The top of a fence clipped: up at rise m/s and on across it at least at least m/s (across: flat, one
        /// long). No jump and no trick of its own: a hop goes on, a rider on the snow is lifted over.
        /// </summary>
        public void HopOver(Vector3 across, float rise, float least)
        {
            if (MovementLocked || InCrevasse || _boxLocked || !TryFlat(across, out Vector3 way)) return;
            if (_isGrounded)
            {
                _velocity = LaunchWay * _currentSpeed;
                AirTime = 0f;
            }
            float over = Vector3.Dot(_velocity, way);
            if (over < least) _velocity += way * (least - over);
            _velocity.y = Mathf.Max(rise, _velocity.y);
            _isGrounded = false;
            _isJumping = true;
            _launchFall = 0f;
            _supported = false;
            _leftSnowThisFrame = false;
            ClearGroundSurface();
        }

        /// <summary>
        /// Off one rail and onto the one beside it (TwinRailRules): a small hop on along the rails that comes down on
        /// to in seconds, climb metres higher than here (below 0 down a slope), at no cost of speed. No jump and no trick of
        /// its own. False, doing nothing, in a wipeout or a crevasse.
        /// </summary>
        public bool HopAcross(GrindSurface to, float climb, float seconds)
        {
            if (MovementLocked || InCrevasse || to == null) return false;
            EndCarve(CarveEnd.Air, true);
            EndBounce();
            _velocity = to.AxisFlat * _currentSpeed;
            _velocity.y = TwinRailRules.Rise(climb, seconds, _gravity);
            _launchFall = Mathf.Max(0f, -climb / Mathf.Max(seconds, 0.01f));
            _isGrounded = false;
            _isJumping = true;
            _launched = false;
            _supported = false;
            _poppedFlight = false;
            _leftSnowThisFrame = false;
            AirTime = 0f;
            _crossTo = to;
            _crossSeconds = seconds;
            ClearGroundSurface();
            return true;
        }

        // On the way across: along the rails at the board's speed, and sideways whatever is left to go in the time left,
        // this frame's (which AirTime counts already) with it
        private void SteerAcross()
        {
            float side = TwinRailRules.Sideways(-_crossTo.LateralOffset(transform.position), _crossSeconds * TwinRailRules.OverBy - AirTime + Time.deltaTime, Time.deltaTime);
            Vector3 flat = _crossTo.AxisFlat * _currentSpeed + _crossTo.RightFlat * side;
            _velocity.x = flat.x;
            _velocity.z = flat.z;
        }

        // This frame's share of a bounce: the nose swings on toward its new heading, and what is left of the push
        private Vector3 StepBounce(float dt)
        {
            if (_bounceTurning)
            {
                float yaw = Mathf.DeltaAngle(0f, transform.eulerAngles.y);
                float left = Mathf.DeltaAngle(yaw, _bounceHeading), most = BounceFenceRules.SwingRate * dt;
                if (!_isGrounded || _boxLocked || MovementLocked) _bounceTurning = false;
                else
                {
                    if (left != 0f) transform.Rotate(0f, Mathf.Clamp(left, -most, most), 0f, Space.World);
                    if (Mathf.Abs(left) <= most) _bounceTurning = false;
                }
            }

            if (!IsBouncing) return Vector3.zero;
            Vector3 push = MovementLocked || _boxLocked ? Vector3.zero : _shove * BounceFenceRules.PushLeft(_shoveTime);
            _shoveTime += dt;
            return push;
        }

        private void EndBounce()
        {
            _bounceTurning = false;
            _shoveTime = BounceFenceRules.PushSeconds;
        }

        /// <summary>
        /// Off the snow at force m/s upward, on along the board's way at its speed. slopeFall: how fast
        /// (m/s, 0 or more) the slope falls away along that way when the launch follows it down
        /// (JumpRules.FollowedFall), so that force may even be downward: the board rises off the slope
        /// until it falls faster than that.
        /// </summary>
        public void ApplyJumpForce(float force, float slopeFall = 0f)
        {
            // A take-off lets a deep carve go (and the pull), and ends any wipeout slide
            EndCarve(CarveEnd.Air, true);
            _slideActive = false;

            _isGrounded = false;
            _isJumping = true;
            _launched = true;
            _launchFall = Mathf.Max(0f, slopeFall);
            _supported = false;        // the last move stood on the snow; this one leaves it
            _poppedFlight = false;
            _crossTo = null;
            AirTime = 0f;
            _leftSnowThisFrame = false;

            // Leave at full heading speed (transform.forward is always horizontal): the slope-projected
            // grounded velocity lost cos^2 of the deck angle. Off ice the board leaves the way it
            // was sliding.
            _velocity = LaunchWay * _currentSpeed;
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

        /// <summary>
        /// The board pushes on a tree or a rock at a graze: the nose swings round to its open side
        /// (TreeBump), or out from between two of them (CornerSwing).
        /// away: from it to the rider. Nothing off the snow, on a box or in a wipeout's slide.
        /// </summary>
        public void SwingPast(Vector3 away)
        {
            if (!_isGrounded || _slideActive || _boxLocked) return;
            float heading = Mathf.DeltaAngle(0f, transform.eulerAngles.y);
            float turn = _corner.Touch(heading, away.x, away.z, Time.time)
                ? _corner.Turn(heading, TreeBump.SwingRate, Time.deltaTime)
                : TreeBump.Turn(heading, away.x, away.z, Time.deltaTime);
            if (turn != 0f) transform.Rotate(0f, turn, 0f, Space.World);
        }

        /// <summary>
        /// A rider in the air has met something that is only a graze (AirMercy): the flight carries them past
        /// its side rather than hanging on it. away: from it to the rider. Nothing on the snow or in a wipeout.
        /// </summary>
        public void GlancePast(Vector3 away)
        {
            if (_isGrounded || MovementLocked) return;
            AirMercy.Past(ref _velocity.x, ref _velocity.z, away.x, away.z);
        }

        /// <summary>
        /// Seconds until a board in the air meets what is under it, if that is within so many seconds;
        /// else +Infinity (0 on the snow). One ray straight down.
        /// </summary>
        public float TimeToSnow(float within)
        {
            if (_isGrounded) return 0f;
            float gravity = _poppedFlight ? _gravity * CrestPop.PopGravity : _gravity;

            // As far down as a fall and a 45 degree slope rising to meet it could close in that time
            float vh = Mathf.Sqrt(_velocity.x * _velocity.x + _velocity.z * _velocity.z);
            float reach = (Mathf.Max(0f, -_velocity.y) + vh + 0.5f * gravity * within) * within + 1f;
            if (!Physics.Raycast(transform.position + Vector3.up * 0.1f, Vector3.down, out RaycastHit hit, reach + 0.1f,
                _groundMask, QueryTriggerInteraction.Ignore)) return float.PositiveInfinity;

            float up = Mathf.Max(hit.normal.y, CrestPop.StandMinUp);
            float gap = hit.distance - 0.1f - CrestPop.TouchdownReach(Radius, Skin, up);
            float t = LandingSettle.TimeToSnow(gap, -Vector3.Dot(_velocity, hit.normal) / up, gravity);
            return t <= within ? t : float.PositiveInfinity;
        }

        /// <summary>
        /// The board pushes on a LodgeWall: its nose swings round to run along it (WallRules.Turn), and in
        /// the air the share of the flight into the wall is dropped, so the rider falls down beside it
        /// instead of hanging on it. normal: the wall's, toward the rider. open: from the wall's middle
        /// toward where it was hit. Costs no speed (CrashHandler sees to that). Nothing in a wipeout.
        /// </summary>
        public void SlideAlongWall(Vector3 normal, Vector3 open)
        {
            if (MovementLocked || !TryFlat(normal, out Vector3 n)) return;

            if (!_isGrounded)
            {
                float into = WallRules.Into(_velocity.x, _velocity.z, n.x, n.z);
                _velocity.x += n.x * into;
                _velocity.z += n.z * into;
                return;
            }
            if (_boxLocked) return;

            float heading = Mathf.DeltaAngle(0f, transform.eulerAngles.y);
            TurnAlongFace(heading, n, WallRules.Turn(heading, n.x, n.z, open.x, open.z, Time.deltaTime));
        }

        /// <summary>
        /// The rider meets a soft wall (SoftWall): on the snow the nose swings round to run along it, as along any wall, and
        /// the board keeps its speed; in the air the flight banks along it (WallRules.Bank) and a rise ends under it. normal:
        /// the wall's, toward the rider. open: as SlideAlongWall. Nothing in a wipeout.
        /// </summary>
        public void SlideAlongSoftWall(Vector3 normal, Vector3 open)
        {
            if (MovementLocked) return;
            if (_isGrounded)
            {
                if (normal.y > -WallRules.FaceUp) SlideAlongWall(normal, open);
                return;
            }
            float rise = _velocity.y;
            if (WallRules.Bank(ref _velocity.x, ref _velocity.y, ref _velocity.z, normal.x, normal.y, normal.z)
                && normal.y < 0f && rise > 0f && _velocity.y <= 0f) _launchFall = 0f;
        }

        /// <summary>
        /// The board pushes on an upright face of built ground (a terrace, a kerb, the side of a deck): its nose
        /// swings round to run along it, the way CrashHandler found open (WallRules.OpenWay). normal: the
        /// face's, toward the rider. Only while riding: nothing in the air, on a box or in a wipeout, so
        /// landings on an edge and boxes ridden onto are as they were.
        /// </summary>
        public void SlideAlongFace(Vector3 normal, int way)
        {
            if (MovementLocked || !_isGrounded || _boxLocked || _slideActive || !TryFlat(normal, out Vector3 n)) return;
            float heading = Mathf.DeltaAngle(0f, transform.eulerAngles.y);
            TurnAlongFace(heading, n, WallRules.TurnAlong(heading, n.x, n.z, way, Time.deltaTime));
        }

        // Turns the nose by turn, or out of the corner when a second face shuts that way (CornerSwing)
        private void TurnAlongFace(float heading, Vector3 n, float turn)
        {
            _face = n;
            _faceFrame = Time.frameCount;
            if (_corner.Touch(heading, n.x, n.z, Time.time)) turn = _corner.Turn(heading, WallRules.SwingRate, Time.deltaTime);
            if (turn != 0f) transform.Rotate(0f, turn, 0f, Space.World);

            // On ice the board goes on the way it was sliding: that turns along the wall too
            float sliding = WallRules.Into(_travel.x, _travel.z, n.x, n.z);
            if (_grip < 1f && sliding > 0f && TryFlat(_travel + n * sliding, out Vector3 along)) _travel = along;
        }

        /// <summary>Stopped dead (a tree, a rock): speed 0, any deep carve let go. Raises OnCrash.</summary>
        public void TriggerCrash(Vector3 impactPoint, float impactSpeed)
        {
            TriggerCrash(impactPoint, impactSpeed, Vector3.zero, 0f);
        }

        private void TriggerEdgeCatch()
        {
            EndCarve(CarveEnd.Cancelled, true);
            _currentSpeed *= 0.5f;
            _currentLeanAngle = 0;
            OnEdgeCatch?.Invoke();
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
            ExternalTurn = 0f;
            _trackUntil = 0f;
            ClearGroundSurface();
            _carve = default;            // no carve and no pull, and no events: everything starts afresh
            _slideActive = false;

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
            _crossTo = null;
            AirTime = 0f;
            _settleOnBand = true;
            _supported = false;
            _leftSnowThisFrame = false;
            _corner.Reset();
            EndBounce();
            _swinging = false;
            _gradeSmoothed = 0f;
            _heldTop = _ride.IsSled ? TopNow() : BoardSpeed.Top(MaxSpeedMs, 0f, ScaleProduct());   // the scales themselves are kept: only their caller changes them

            // A run (or a teleport) starts regular
            _steer = 0f;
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
            _carve = default;            // put down elsewhere: no carve, no pull, no slide
            _slideActive = false;

            _launched = false;
            _poppedFlight = false;
            _crossTo = null;
            AirTime = 0f;
            _settleOnBand = true;
            _supported = false;
            _leftSnowThisFrame = false;
            _corner.Reset();
            EndBounce();
            _swinging = false;

            OnRelocated?.Invoke();
        }
    }
}

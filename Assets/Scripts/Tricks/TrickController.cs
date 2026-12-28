using UnityEngine;
using System.Collections.Generic;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Powerups;

namespace Shredsquatch.Tricks
{
    public class TrickController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PlayerInput _input;
        [SerializeField] private JumpController _jumpController;
        private PowerupManager _powerups;
        private SnowboardPhysics _physics;
        private CrashHandler _crash;                 // may be null (a rider built without one)

        [Header("Settings")]
        [SerializeField] private float _spinSpeed = SpinRules.SpinRate;   // degrees a second; the prefab and the scene hold 270 too
        [SerializeField] private float _flipSpeed = FlipRules.FlipRate;   // degrees a second; the prefab and the scene hold 300 too

        // Current trick state
        private ActiveTrick _currentTrick = new ActiveTrick();
        private bool _isAirborne;
        private float _airStartTime;
        private FlipState _flip;                     // this air's flip and rodeo
        private FlipGuard _guard;                    // the take-off guard, armed at each air's start
        private TakeoffPresses _presses;             // since when each direction has been held
        private float _jumpLetGoAt = float.NegativeInfinity;   // when the jump button last came up
        private LandingSettle _settle;               // Easy: this air's rider brought round upright before the snow
        private StyleMeter _style;                   // how smoothly this air has been turned
        private bool _fullSpinSeen;                  // the air became a full spin air: its yaw is judged
        private bool _grindAtAirStart;               // a grind was on as the air began (a rail ollie): not a grind taking it
        private float _endedSpin;                    // degrees spun in the last air, and when it ended (SpinIntoGrind)
        private float _airEndedAt = float.NegativeInfinity;
        private float _swayTime = LandingJudge.SwaySeconds;   // seconds since a sketchy landing
        private int _swaySide = 1;

        // Any air is trick air (decision 3)
        private RailGrindController _railGrind;
        private GameManager _manager;     // whose runs' starts are listened to
        private bool _jumpAir;            // this air began with OnJump (a jump or a lip launch): pays BasicJump
        private bool _steerSpinGuard;     // steer already held as the air began: it spins only once let go
        private TrickType _paidSpin;      // what the last landing paid, for its name
        private int _paidFlips;
        private bool _paidRodeo;
        private GrabType _paidGrab;
        private bool Grinding => _railGrind != null && _railGrind.IsGrinding;

        // The longest a jump let go waits (s): for a kicker's lip or, in a mogul hop, for the snow
        private const float LongestJumpWait = 0.6f;

        // Combo tracking (ComboRules)
        private ComboState _combo;
        private readonly MoveMemory _recent = new MoveMemory();   // the run's last few, for the marks down

        // Events
        public event System.Action<string, int> OnTrickCompleted;   // name, points
        public event System.Action<int> OnComboUpdated;             // combo count
        public event System.Action<int> OnComboEnded;               // total points
        public event System.Action<GrabType> OnGrabStarted;         // the grab that will score this jump

        /// <summary>
        /// Raised once per landing of an air this controller tracked (a jump, a lip, a free air), at
        /// the touchdown (JumpController.OnLand), or when a grind takes a jump or free air (then
        /// Judged false, Clean). Order in one landing: OnLanded, then OnTrickCompleted (if Points &gt;
        /// 0), then OnComboUpdated (only for a link). For a crash: OnComboEnded (if a combo was on),
        /// then OnLanded (Crash, Points 0), then the wipeout's own events. Not raised for an air that
        /// ended unpaid (a wipeout in the air, a crevasse, a relocation).
        /// </summary>
        public event System.Action<LandingResult> OnLanded;

        // Properties
        public int ComboCount => _combo.Count;
        public bool IsPerformingTrick => _currentTrick.Grab != GrabType.None || _flip.Phase != FlipPhase.None || Mathf.Abs(_currentTrick.Rotation) > 0f;
        /// <summary>
        /// In the air for tricks: spins, grabs, flips and rodeos count. It starts with OnJump (a jump or
        /// a lip), or with SnowboardPhysics.InTrickAir for any other air (a free air). It ends at the
        /// landing or a grind that takes it (which lands it, not judged), or unpaid in a wipeout, a
        /// crevasse or a relocation (SnowboardPhysics.OnRelocated: the combo is left to its chain
        /// window, unlike ResetMotion, which ends it).
        /// </summary>
        public bool IsAirborne => _isAirborne;
        /// <summary>Turning a flip or a rodeo, or finishing one to the next upright; false once upright again.</summary>
        public bool IsFlipping => _isAirborne && _flip.Turning;
        /// <summary>This air's flip in degrees, + forward, any size (a whole number of turns is upright); 0 on the snow.</summary>
        public float FlipRotation => _flip.Pitch;

        /// <summary>
        /// The grab being held right now (the first grab of the jump is the one that scores).
        /// </summary>
        public GrabType HeldGrab =>
            _isAirborne && _input != null && _currentTrick.Grab != GrabType.None
            && _input.GrabInput == (int)_currentTrick.Grab
                ? _currentTrick.Grab
                : GrabType.None;

        /// <summary>
        /// How fast the rider is being spun this frame, -1 (left) to 1 (right) of full spin speed; 0 on
        /// the ground, and 0 while a rodeo turns. It is the mouse and the touch stick
        /// (PlayerInput.SpinInput) or the steer, whichever is pushed harder; a steer held as the air
        /// began counts only once let go. For RiderAnimator in place of SpinInput.
        /// </summary>
        public float SpinRate { get; private set; }

        /// <summary>The last landing's grade; Clean before any and after a motion reset.</summary>
        public LandingGrade LastGrade { get; private set; }

        /// <summary>
        /// Degrees of rig roll for the sway after a sketchy landing (or a refused landing crash):
        /// LandingJudge.SwayRoll(t, side), |value| &lt;= 12, 0 after 0.8 s and at rest. World-side
        /// sign (+ to the rider's right as they face). RiderAnimator feeds it to RiderPoseInput.SwayRoll.
        /// </summary>
        public float SwayRoll { get; private set; }

        /// <summary>Seconds of the stomp's speed boost left (LandingJudge.StompSeconds at a stomp, counting down; 0 when none).</summary>
        public float StompBoostRemaining { get; private set; }

        /// <summary>The air now on, or the last one, began with the jump button let go: a direction pushed for it turns the rider at once (PressClock). TouchPad's guard asks too.</summary>
        public bool JumpWasLetGo { get; private set; }

        /// <summary>That jump left a rail or a box, where the steer is the balance (PressClock.FreshOffRail).</summary>
        public bool JumpWasOffRail { get; private set; }

        /// <summary>In the air, with a rodeo (a bumper flip) started this air.</summary>
        public bool IsRodeo => _isAirborne && _flip.IsRodeo;

        private void Awake()
        {
            if (_input == null) _input = GetComponent<PlayerInput>();
            if (_jumpController == null) _jumpController = GetComponent<JumpController>();
            _powerups = GetComponent<PowerupManager>();
            _physics = GetComponent<SnowboardPhysics>();
            _railGrind = GetComponent<RailGrindController>();
            _crash = GetComponent<CrashHandler>();
        }

        /// <summary>A disabled rider keeps no stomp boost on the board.</summary>
        private void OnDisable()
        {
            ClearStompBoost();
        }

        private void Start()
        {
            if (_jumpController != null)
            {
                _jumpController.OnJump += OnJumpStarted;
                _jumpController.OnLand += OnLandingInternal;
            }

            if (_physics != null)
            {
                _physics.OnMotionReset += HandleMotionReset;
                _physics.OnRelocated += HandleRelocated;
            }

            _manager = GameManager.Instance;
            if (_manager != null) _manager.OnRunStarted += HandleRunStarted;
        }

        private void OnDestroy()
        {
            if (_jumpController != null)
            {
                _jumpController.OnJump -= OnJumpStarted;
                _jumpController.OnLand -= OnLandingInternal;
            }

            if (_physics != null)
            {
                _physics.OnMotionReset -= HandleMotionReset;
                _physics.OnRelocated -= HandleRelocated;
            }

            if (_manager != null) _manager.OnRunStarted -= HandleRunStarted;
        }

        /// <summary>
        /// Teleport, run start or recovery: a jump, a held grab or a combo from before must not
        /// score on the first landing afterwards (restarting mid-air used to do exactly that).
        /// </summary>
        private void HandleMotionReset()
        {
            _isAirborne = false;
            _currentTrick.Reset();
            _flip = default;
            _settle = default;
            _style = default;
            _guard = default;
            JumpWasLetGo = false;
            _fullSpinSeen = false;
            _grindAtAirStart = false;
            _jumpAir = false;
            _steerSpinGuard = false;
            SpinRate = 0f;
            ClearStompBoost();
            _swayTime = LandingJudge.SwaySeconds;
            SwayRoll = 0f;
            LastGrade = LandingGrade.Clean;
            EndCombo(false);
        }

        /// <summary>Put down elsewhere (PlayerController.RelocateTo): whatever air the rider was in is over and pays nothing.</summary>
        private void HandleRelocated()
        {
            EndAirUnpaid();
            _jumpAir = false;
            _steerSpinGuard = false;
            _guard = default;
        }

        private void Update()
        {
            if (GameManager.Instance?.CurrentState != GameState.Playing)
                return;

            TickFeel(Time.deltaTime);   // the stomp boost's clock and the sway
            if (_input != null)
            {
                _presses.Feed(_input.FlipAxis, _input.EdgeLeftHeld, _input.EdgeRightHeld, _input.SteerInput, Time.time);
                if (_input.JumpReleased) _jumpLetGoAt = Time.time;
            }

            // On a dogsled the air is only air: nothing turns the rider, and nothing pays
            if (Ride.IsSled)
            {
                if (_isAirborne) EndAirUnpaid();
                if (_combo.Count > 0) EndCombo(true);
                SpinRate = 0f;
                return;
            }

            // Falling into a crevasse: no landing will come, so the jump is over and input can't spin the view
            if (_physics != null && _physics.InCrevasse)
            {
                if (_isAirborne)
                {
                    _isAirborne = false;
                    _currentTrick.Reset();
                    _flip = default;
                    _settle = default;
                    _style = default;
                }
                SpinRate = 0f;
                return;
            }

            // On a rail or a box, or over it in a hop that may land back on it, the combo waits
            if (OntoGrind() || (_railGrind != null && _railGrind.IsHopHeld)) ComboRules.Hold(ref _combo, Time.time);

            // Any air is trick air once it has lasted SpinRules.AirGrace or began with a launch (decision 3);
            // a jump or a lip has already started it through OnJump
            if (!_isAirborne && _physics != null && _physics.InTrickAir && !Grinding) BeginFreeAir();

            if (_isAirborne)
            {
                if (_physics != null && _physics.MovementLocked)
                {
                    EndAirUnpaid();                                   // a wipeout takes the air: nothing pays
                }
                else if (Grinding && !_grindAtAirStart)
                {
                    FinishAir(Time.time - _airStartTime, true);      // a grind took the air: it lands onto it, not judged
                }
                else
                {
                    if (!Grinding) _grindAtAirStart = false;
                    if (FullSpinAir) _fullSpinSeen = true;
                    if (!SettleForLanding())
                    {
                        float yaw = _currentTrick.Rotation, pitch = _flip.Pitch;
                        ProcessFlipInput();    // first: a rodeo holds the stick's spin
                        ProcessSpinInput();
                        _style.Feed(Time.deltaTime, _currentTrick.Rotation - yaw, _flip.Pitch - pitch, SpinSpeed, FlipSpeed);
                    }
                    else _style.Rest(Time.deltaTime);
                    ProcessGrabInput();
                }
            }
            else
            {
                SpinRate = 0f;

                // No jump or rail inside the chain window: the combo is over. Ending it here (rather than
                // silently at the next landing) lets the HUD and the coin magnet stop on time.
                if (ComboRules.Lapsed(_combo, Time.time)) EndCombo(true);
            }
        }

        /// <summary>An air that began without OnJump: off a lip that would not launch, a drop, a cliff, a roller, a mogul or a rail's ollie.</summary>
        private void BeginFreeAir()
        {
            _isAirborne = true;
            _jumpAir = false;
            _airStartTime = Time.time - _physics.AirTime;
            _currentTrick.Reset();
            _currentTrick.StartTime = _airStartTime;
            _flip = default;
            _settle = default;
            _style = default;
            JumpWasLetGo = false;
            ArmGuards();
            _fullSpinSeen = FullSpinAir;
            _grindAtAirStart = Grinding;   // false here (a free air begins only off a grind); kept for symmetry
        }

        /// <summary>The air is over and pays nothing (a wipeout, a relocation).</summary>
        private void EndAirUnpaid()
        {
            _isAirborne = false;
            SpinRate = 0f;
            _currentTrick.Reset();
            _flip = default;
            _settle = default;
            _style = default;
        }

        private void OnJumpStarted(float estimatedAirtime)
        {
            if (Ride.IsSled) return;

            _isAirborne = true;
            _jumpAir = true;
            _airStartTime = Time.time;
            _currentTrick.Reset();
            _currentTrick.StartTime = Time.time;

            // W held to tuck, S to brake or a bumper held to carve as the board leaves are the flip and
            // rodeo controls in the air: a direction already held counts only once let go and pushed again,
            // unless it was pushed for this very jump
            _flip = default;
            _settle = default;
            _style = default;
            JumpWasLetGo = LetGo();
            ArmGuards();
            _fullSpinSeen = true;
            _grindAtAirStart = Grinding;   // a rail ollie: the grind it leaves is not one that takes the air
        }

        /// <summary>
        /// The air begins: a flip direction, a bumper (FlipGuard) or a steer already held waits to be let go. After
        /// a jump that was let go, the ones pushed together with it are let through (TakeoffPresses); an air
        /// nobody jumped into (a lip, a mogul, a drop) lets none through.
        /// </summary>
        private void ArmGuards()
        {
            if (_input == null) { _guard = default; _steerSpinGuard = false; return; }
            _guard.Arm(_input.FlipAxis, _input.EdgeLeftHeld, _input.EdgeRightHeld);
            _steerSpinGuard = Mathf.Abs(_input.SteerInput) > SpinRules.SteerPush;
            JumpWasOffRail = JumpWasLetGo && Grinding;
            if (!JumpWasLetGo) return;
            _presses.Free(ref _guard, Time.time, _jumpLetGoAt);
            if (_presses.SteerFresh(_input.SteerInput, Time.time, _jumpLetGoAt, JumpWasOffRail)) _steerSpinGuard = false;
        }

        /// <summary>Whether this launch (JumpController.OnJump) came from the jump button let go: now, or before a wait for the lip or the snow.</summary>
        private bool LetGo()
        {
            if (_input == null || _jumpController == null || _jumpController.LastLaunchWasAuto) return false;
            if (_input.JumpReleased) _jumpLetGoAt = Time.time;   // this frame's, whoever runs first
            // Held through a lip that throws by itself: nothing was let go. A kicker's jump always was
            if (_input.JumpHeld && _jumpController.LastTakeoff == TakeoffGrade.None) return false;
            return Time.time - _jumpLetGoAt <= LongestJumpWait;
        }

        /// <summary>On Easy a trick is always landed (Difficulties.TricksCannotWreck).</summary>
        private static bool AlwaysLands =>
            GameManager.Instance != null && Difficulties.TricksCannotWreck(GameManager.Instance.CurrentDifficulty);

        /// <summary>
        /// Easy: over the last moments before the snow the rider is brought round upright and square
        /// (LandingSettle), and the controls stop turning them. True while it does. Something flown over
        /// (a rock, a roof) may start it and then fall away: the controls come back. A mogul's hop has
        /// nothing to settle, and its steering is left alone.
        /// </summary>
        private bool SettleForLanding()
        {
            if (_physics == null || !_fullSpinSeen || Grinding || !AlwaysLands) return false;

            float left = _physics.TimeToSnow(LandingSettle.Seconds);
            if (left > LandingSettle.Seconds)
            {
                _settle = default;
                return false;
            }
            if (!_settle.On) _settle.Begin(_flip, _currentTrick.Rotation, SpinRate * SpinSpeed, FlipSpeed, _fullSpinSeen, left);
            SpinRate = 0f;

            _flip.Pitch = LandingSettle.Step(_flip.Pitch, _settle.PitchTarget, left, Time.deltaTime);
            if (_flip.Turning && _flip.Pitch == _settle.PitchTarget) _flip.Phase = FlipPhase.Upright;
            TurnRoot(LandingSettle.Step(_currentTrick.Rotation, _settle.YawTarget, left, Time.deltaTime) - _currentTrick.Rotation);
            return true;
        }

        /// <summary>
        /// Easy, at the touchdown: whatever turn is left is made at once (onto a grind only counted: the
        /// board lines itself up with it), so the rider rides off square and the trick counts as settled.
        /// </summary>
        private void FinishSettling(bool ontoGrind)
        {
            if (!_settle.On) _settle.Begin(_flip, _currentTrick.Rotation, 0f, FlipSpeed, _fullSpinSeen, 0f);
            _flip.Pitch = _settle.PitchTarget;
            if (ontoGrind) _currentTrick.Rotation = _settle.YawTarget;
            else TurnRoot(_settle.YawTarget - _currentTrick.Rotation);
        }

        // What is ridden: the board without physics (tests)
        private RideProfile Ride => _physics != null ? _physics.Ride : RideProfile.Board;
        private float SpinSpeed => _spinSpeed * Ride.SpinShare;
        private float FlipSpeed => _flipSpeed * Ride.FlipShare;

        /// <summary>Turns the root by yaw degrees and counts them in the air's rotation; the physics' velocity does not turn.</summary>
        private void TurnRoot(float yaw)
        {
            if (yaw == 0f) return;
            _currentTrick.Rotation += yaw;
            transform.Rotate(0f, yaw, 0f);
        }

        private void ProcessSpinInput()
        {
            // A rodeo has a yaw of its own and brings itself round onto a half turn: the stick adds no spin to it
            float stick = ReadSpinRate();        // always, so a let-go clears the steer's guard
            SpinRate = _flip.IsRodeo && _flip.Turning ? 0f : stick;
            if (Mathf.Abs(SpinRate) > SpinRules.DeadZone) TurnRoot(SpinRate * SpinSpeed * Time.deltaTime);
        }

        /// <summary>
        /// In the air for full-speed steer and mouse spins: a jump or a launch off a lip at once, any other
        /// air once it has lasted SpinRules.SteerAirGrace. In a shorter free air (a mogul hop, a crest pop)
        /// the steer turns the rider at the carve rate and the mouse keeps looking round.
        /// </summary>
        public bool FullSpinAir => _isAirborne && (_jumpAir
            || (_physics != null && SpinRules.FullSteerSpin(_physics.Launched, _physics.AirTime)));

        /// <summary>
        /// The mouse (and the touch stick, through SpinInput) or the steer, whichever is pushed harder. A
        /// steer held as the air began waits to be let go (SpinRules.SteerRelease). On the touch controls the
        /// stick's steer already reaches SpinInput in the air through TouchPad, with its own guard.
        /// </summary>
        private float ReadSpinRate()
        {
            if (_input == null) return 0f;
            float steer = _input.SteerInput;
            if (_steerSpinGuard && Mathf.Abs(steer) < SpinRules.SteerRelease) _steerSpinGuard = false;

            // A short free air (a mogul hop) only turns the rider at the carve rate; on the touch controls
            // the stick reaches SpinInput once the air is a full spin air (TouchControls), and steers before
            bool full = FullSpinAir;
            float steerSpin = _steerSpinGuard || (ControlScheme.Touch && full) ? 0f : steer * (full ? 1f : SpinRules.HopSteerShare);
            return SpinRules.Strongest(_input.SpinInput, steerSpin);
        }

        private void ProcessGrabInput()
        {
            int grabInput = _input.GrabInput;

            if (grabInput > 0 && _currentTrick.Grab == GrabType.None)
            {
                // Start grab
                _currentTrick.Grab = (GrabType)grabInput;
                _currentTrick.GrabStartTime = Time.time - _airStartTime;
                RunStats run = GameManager.Instance != null ? GameManager.Instance.LiveRun : null;
                if (run != null) run.Grabs++;
                OnGrabStarted?.Invoke(_currentTrick.Grab);
            }
            else if (grabInput > 0 && _currentTrick.Grab == (GrabType)grabInput)
            {
                // Continue holding grab
                _currentTrick.GrabHoldDuration = Time.time - _airStartTime - _currentTrick.GrabStartTime;
            }
            else if (grabInput == 0 && _currentTrick.Grab != GrabType.None)
            {
                // Released grab (but we track it was held)
            }
        }

        /// <summary>
        /// Flips and rodeos in any full spin air (FlipRules): a fresh push up or down, or a bumper (Q/E),
        /// turns the rider; let go, the turn finishes to the next upright. A rodeo's yaw turns the root like
        /// a spin and counts in the air's rotation, which the landing judge reads.
        /// </summary>
        private void ProcessFlipInput()
        {
            if (_input == null) return;
            int push = _guard.Push(_input.FlipAxis);                              // always, so a let-go clears the guard
            int rodeo = _guard.Rodeo(_input.EdgeLeftHeld, _input.EdgeRightHeld);
            if (!FullSpinAir) { push = 0; rodeo = 0; }                            // a mogul hop never flips
            // Only a rodeo asks how near the snow is, as only a rodeo is hurried (one ray a frame)
            float left = _flip.IsRodeo && _flip.Turning && _physics != null ? _physics.TimeToSnow(FlipRules.HurryWithin) : float.PositiveInfinity;
            TurnRoot(FlipRules.Step(ref _flip, push, rodeo, _currentTrick.Rotation, Time.deltaTime, FlipSpeed, left));
        }

        private void OnLandingInternal(float airTime, bool wasClean)
        {
            // wasClean is JumpController's old check, kept for its listeners; the grade is LandingJudge's
            if (!_isAirborne) return;
            FinishAir(airTime, OntoGrind());
        }

        /// <summary>Onto a box deck (the box lock), or while a rail, bench, ledge or cable grind holds the board: not judged.</summary>
        private bool OntoGrind() => Grinding || (_physics != null && _physics.CurrentGrindSurface != null);

        /// <summary>Degrees the rider had spun (0 or more) in the air that a grind starting now ends or has just ended; 0 when there was none.</summary>
        public float SpinIntoGrind
        {
            get
            {
                if (_isAirborne) return Mathf.Abs(_currentTrick.Rotation);
                return Time.time - _airEndedAt < 0.1f ? _endedSpin : 0f;
            }
        }

        /// <summary>
        /// The air is over at a touchdown or a grind: judge it (LandingJudge), pay it (the bonus for a smooth
        /// one (StyleMeter), then the grade, the combo, the Golden Board and the coins), step the combo
        /// (ComboRules) and give the landing its feel.
        /// </summary>
        private void FinishAir(float airTime, bool ontoGrind)
        {
            _isAirborne = false;
            SpinRate = 0f;
            _endedSpin = Mathf.Abs(_currentTrick.Rotation);
            _airEndedAt = Time.time;

            // On Easy the trick that counts is the one the rider was brought round to; the grade is still for
            // where they were heading alone
            bool easy = AlwaysLands;
            if (easy) FinishSettling(ontoGrind);
            float judgedYaw = easy ? _settle.YawAlone : _currentTrick.Rotation;
            float judgedPitch = easy ? _settle.PitchAlone : _flip.Pitch;
            _settle = default;

            int flips = FlipRules.Flips(_flip.Pitch);
            bool rodeo = _flip.IsRodeo && flips >= 1;

            int total = CalculateTrickScore(airTime, flips, rodeo, out int move, out float repeat);
            bool isTrick = _paidSpin != TrickType.None || _paidGrab != GrabType.None || _paidFlips >= 1;

            LandingResult result = LandingJudge.Judge(judgedYaw, judgedPitch, _fullSpinSeen, ontoGrind, isTrick, easy, Ride.CleanLimit, Ride.SketchyLimit);
            result.AirTime = airTime;
            result.Repeat = isTrick ? repeat : 0f;
            result.Smooth = _style.Smooth(airTime, flips, OwnHalfTurns(airTime, rodeo), result.Grade);
            RunStats run = GameManager.Instance != null ? GameManager.Instance.LiveRun : null;
            run?.RecordAir(airTime);

            if (result.Grade == LandingGrade.Crash)
            {
                float signedYaw = _fullSpinSeen ? LandingJudge.SignedYawError(_currentTrick.Rotation) : 0f;
                LandingCrash(result, signedYaw, LandingJudge.SignedTilt(_flip.Pitch));
                _currentTrick.Reset();
                _flip = default;
                _style = default;
                return;
            }

            int landed = isTrick
                ? LandingJudge.Pay(result.Smooth ? StyleMeter.Pay(total) : total, result.Grade, Constants.Score.CleanLandBonus, repeat)
                : (_jumpAir && airTime >= 0.3f ? LandingJudge.PayPlain(Constants.Score.BasicJump, result.Grade) : 0);

            string trickName = BuildTrickName();
            int before = _combo.Count;
            ComboStep step = landed > 0 ? ComboRules.Land(ref _combo, isTrick, move, _airStartTime, Time.time) : ComboStep.None;
            if (step == ComboStep.Started && before > 0) OnComboEnded?.Invoke(before);   // the old one lapsed in the air
            if (step != ComboStep.None) _recent.Add(move);

            // The combo multiplier for links only (a plain air pays at x1), then the Golden Board's x2
            // while it lasts and the coin bonus's x2 once the run has earned it
            float multiplier = step != ComboStep.None ? ComboRules.Multiplier(_combo.Count) : 1f;
            if (_powerups != null) multiplier *= _powerups.TrickMultiplier;
            if (GameManager.Instance != null) multiplier *= GameManager.Instance.CurrentRun.CoinTrickMultiplier;
            int finalPoints = Mathf.RoundToInt(landed * multiplier);
            int smoothPoints = result.Smooth
                ? finalPoints - Mathf.RoundToInt(LandingJudge.Pay(total, result.Grade, Constants.Score.CleanLandBonus, repeat) * multiplier) : 0;

            ApplyLandingFeel(result);

            result.Points = finalPoints;
            LastGrade = result.Grade;
            OnLanded?.Invoke(result);

            if (finalPoints > 0)
            {
                OnTrickCompleted?.Invoke(trickName, finalPoints);
                if (step != ComboStep.None) OnComboUpdated?.Invoke(_combo.Count);

                GameManager.Instance?.AddTrickScore(finalPoints, _combo.Count);

                // Trigger feedback (screen shake + haptics)
                if (GameFeedback.Instance != null)
                {
                    GameFeedback.Instance.TriggerTrickLand(finalPoints);
                }
            }
            Note(new LastTrick
            {
                Kind = isTrick ? LastTrickKind.Air : LastTrickKind.PlainAir, Name = trickName, Points = finalPoints, SmoothPoints = smoothPoints,
                Grade = result.Grade, Multiplier = multiplier, ComboCount = _combo.Count, Repeat = result.Repeat, AirTime = airTime, Turned = Turned
            });

            _currentTrick.Reset();
            _flip = default;
            _style = default;
        }

        /// <summary>
        /// Landed past SketchyLimit: nothing pays, the combo and the stomp boost end, and the rider wipes
        /// out (CrashHandler.LandingCrash, with the signed errors: yaw + clockwise from above, tilt +
        /// nose down). Refused (still invincible from the last get-up, already down, or no CrashHandler):
        /// it costs the sketchy slow and sway, never a free pass.
        /// </summary>
        private void LandingCrash(LandingResult result, float signedYaw, float signedTilt)
        {
            result.Points = 0;
            LastGrade = LandingGrade.Crash;
            EndCombo(false);
            ClearStompBoost();
            OnLanded?.Invoke(result);

            Vector3 travel = Vector3.zero;
            if (_physics != null) travel = new Vector3(_physics.Velocity.x, 0f, _physics.Velocity.z);
            if (travel.sqrMagnitude < 1e-6f) travel = new Vector3(transform.forward.x, 0f, transform.forward.z);

            bool down = _crash != null && _crash.LandingCrash(travel, signedYaw, signedTilt);
            if (!down) StartSketchyFeel(result.Side);
            Note(new LastTrick { Kind = LastTrickKind.Bail, Name = BuildTrickName(), Grade = LandingGrade.Crash, Multiplier = 1f, AirTime = result.AirTime, Turned = Turned });
        }

        /// <summary>What was landed, ground or lost last.</summary>
        public LastTrick Last { get; private set; }

        /// <summary>A landing or a grind has been paid and its points are in the run's score; or a landing went wrong.</summary>
        public event System.Action<LastTrick> OnTrickScored;

        /// <summary>
        /// A grind has been paid (RailGrindController, which scores its own): once the points are in the run's
        /// score. A fall off a long line that kept its metres counts as well; one that paid nothing does not.
        /// </summary>
        public void NoteGrind(string what, int points, float multiplier, int comboCount = 0, float repeat = 1f)
        {
            if (points <= 0) return;
            Note(new LastTrick
            {
                Kind = LastTrickKind.Grind, Name = what, Points = points, Grade = LandingGrade.Clean, Multiplier = multiplier, ComboCount = comboCount, Repeat = repeat
            });
        }

        /// <summary>
        /// A grind ridden to its end is about to be paid (RailGrindController): from GrindPay.LinkMetres on it is a
        /// link of the combo like a trick. Long or short it stands among the last few moves like one, so that cutting
        /// a rail short is no way round being marked down. What it is to be paid with.
        /// </summary>
        public GrindLink LinkGrind(RailType type, float metres)
        {
            // The combo has waited for it (Update): its window is open unless there is none
            float now = Time.time;
            int move = TrickMove.Grind(type);
            int before = _combo.Count;
            float repeat = ComboRules.RepeatFactor(_recent.Count(move), !ComboRules.Chains(_combo, now));
            _recent.Add(move);
            if (!(metres >= GrindPay.LinkMetres)) return new GrindLink { Combo = 1f, Repeat = repeat };

            if (ComboRules.Land(ref _combo, true, move, now, now) == ComboStep.Started && before > 0) OnComboEnded?.Invoke(before);
            OnComboUpdated?.Invoke(_combo.Count);
            return new GrindLink { Combo = ComboRules.Multiplier(_combo.Count), Repeat = repeat, Count = _combo.Count };
        }

        /// <summary>A new run has no last trick yet, and nothing to repeat. The serial counts on, so that nobody who waits for a landing takes an old one for it.</summary>
        private void HandleRunStarted()
        {
            Last = new LastTrick { Serial = Last.Serial };
            _recent.Clear();
        }

        // The landing paid a spin, a flip or a rodeo
        private bool Turned => _paidSpin != TrickType.None || _paidFlips >= 1;

        /// <summary>The half turns of spin the landing pays that were the rider's own: a rodeo brings a turn with it, and only what was spun on top of that is.</summary>
        private int OwnHalfTurns(float airTime, bool rodeo)
        {
            if (!rodeo) return _paidSpin != TrickType.None ? SpinRules.PaidTier(_currentTrick.Rotation, airTime) : 0;
            return SpinRules.TierFor(_settle.On ? _settle.OwnYaw : _currentTrick.Rotation - _flip.RodeoYaw);
        }

        private void Note(LastTrick trick)
        {
            trick.Serial = Last.Serial + 1;
            Last = trick;
            OnTrickScored?.Invoke(trick);
        }

        /// <summary>Sketchy: slower and a sway. Stomp (a trick only): the short speed boost.</summary>
        private void ApplyLandingFeel(LandingResult result)
        {
            if (result.Grade == LandingGrade.Sketchy) StartSketchyFeel(result.Side);
            else if (result.Grade == LandingGrade.Stomp && result.IsTrick) StartStompBoost();
        }

        private void StartSketchyFeel(int side)
        {
            if (_physics != null) _physics.ApplyLandingSlow(LandingJudge.SketchySpeedFactor);
            _swayTime = 0f;
            _swaySide = side < 0 ? -1 : 1;
        }

        /// <summary>A stomp: the top speed lifted (SpeedSource.Stomp) and a kick, for LandingJudge.StompSeconds. A new stomp starts it again.</summary>
        private void StartStompBoost()
        {
            StompBoostRemaining = LandingJudge.StompSeconds;
            if (_physics == null) return;
            _physics.SetSpeedScale(SpeedSource.Stomp, LandingJudge.StompScale);   // first, so the kick is not clipped to the old top
            _physics.ApplyBoost(LandingJudge.StompKickKmh / 3.6f);
        }

        private void ClearStompBoost()
        {
            StompBoostRemaining = 0f;
            if (_physics != null) _physics.SetSpeedScale(SpeedSource.Stomp, 1f);
        }

        /// <summary>Per frame: the stomp boost eases out (LandingJudge.StompScaleAt) and ends at any wipeout; the sway dies away.</summary>
        private void TickFeel(float dt)
        {
            if (StompBoostRemaining > 0f)
            {
                if (_physics != null && _physics.MovementLocked)
                {
                    ClearStompBoost();   // a wipeout from anything (a tree, a knockdown, a landing) ends it at once
                }
                else
                {
                    StompBoostRemaining = Mathf.Max(0f, StompBoostRemaining - dt);
                    if (_physics != null) _physics.SetSpeedScale(SpeedSource.Stomp, LandingJudge.StompScaleAt(StompBoostRemaining));
                }
            }

            if (_swayTime < LandingJudge.SwaySeconds)
            {
                _swayTime += dt;
                SwayRoll = LandingJudge.SwayRoll(_swayTime, _swaySide);
            }
            else SwayRoll = 0f;
        }

        // The trick's points before its landing, marked down as a whole when the move has been done over and over
        private int CalculateTrickScore(float airTime, int flips, bool rodeo, out int move, out float repeat)
        {
            // Spin: the best tier the airtime met (a 540 with 1.2 s of air pays a 360); a rodeo's degrees
            // carry all of its yaw, so it pays no spin of its own
            int tier = rodeo ? 0 : SpinRules.PaidTier(_currentTrick.Rotation, airTime);
            _paidSpin = SpinTrickForTier(tier);

            // Grab (timing-based): in an air that began without a launch only with SpinRules.MinFreeGrabAir of air
            _paidGrab = _currentTrick.Grab != GrabType.None && (_jumpAir || airTime >= SpinRules.MinFreeGrabAir)
                ? _currentTrick.Grab : GrabType.None;
            bool grab = _paidGrab != GrabType.None;
            int grabPoints = grab ? TrickPay.GrabPoints(_currentTrick.GrabStartTime, _currentTrick.GrabHoldDuration) : 0;

            // Flip or rodeo: every whole turn counts (FlipRules)
            _paidFlips = flips;
            _paidRodeo = rodeo;

            // A trick from an air that began past the window starts a new combo
            move = TrickMove.Air(tier, flips, rodeo, grab);
            repeat = ComboRules.RepeatFactor(_recent.Count(move), !ComboRules.Chains(_combo, _airStartTime));

            // The landing's grade and bonus, and a plain jump's points, are FinishAir's
            return TrickPay.Total(tier, flips, rodeo, FlipRules.HalfTurns(_currentTrick.Rotation), grabPoints, repeat);
        }

        /// <summary>The spin trick of a tier of half turns (SpinRules.TierFor): 1 is the 180 ... 6 the 1080.</summary>
        private static TrickType SpinTrickForTier(int tier) => tier switch
        {
            1 => TrickType.Spin180, 2 => TrickType.Spin360, 3 => TrickType.Spin540,
            4 => TrickType.Spin720, 5 => TrickType.Spin900, 6 => TrickType.Spin1080,
            _ => TrickType.None
        };

        /// <summary>The name of what the landing paid (CalculateTrickScore), spin, flip or rodeo, grab ("360 Back Flip Indy", "Backside Rodeo 360 Indy"): "Air" when only the jump paid.</summary>
        private string BuildTrickName()
        {
            List<string> parts = new List<string>();

            // Spin
            if (_paidSpin != TrickType.None)
            {
                var def = TrickDatabase.GetDefinition(_paidSpin);
                if (def != null) parts.Add(def.Name);
            }

            // Flip or rodeo (read before FinishAir resets the flip)
            if (_paidRodeo) parts.Add(FlipRules.RodeoName(_paidFlips, _flip.RodeoSide, FlipRules.HalfTurns(_currentTrick.Rotation)));
            else if (_paidFlips >= 1) parts.Add(FlipRules.FlipName(_paidFlips, _flip.Direction));

            // Grab
            if (_paidGrab != GrabType.None)
            {
                parts.Add(TrickDatabase.GetGrabName(_paidGrab, Ride.Kind));
            }

            return parts.Count > 0 ? string.Join(" ", parts) : "Air";
        }

        /// <summary>The combo is over; the moves remembered for the marks down stay.</summary>
        public void EndCombo(bool wasClean)
        {
            if (_combo.Count > 0)
            {
                OnComboEnded?.Invoke(_combo.Count);
            }
            _combo = default;
        }
    }
}

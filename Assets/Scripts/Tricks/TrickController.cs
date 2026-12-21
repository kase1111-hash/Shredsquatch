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

        [Header("Settings")]
        [SerializeField] private float _spinSpeed = 360f;
        [SerializeField] private float _flipSpeed = 360f;

        // Current trick state
        private ActiveTrick _currentTrick = new ActiveTrick();
        private bool _isAirborne;
        private float _airStartTime;
        private bool _launchedFromRamp; // Cache ramp state at jump start for flip eligibility
        private bool _flipForwardBlocked;   // W (or stick up) already held at a no-button lip launch
        private bool _flipBackwardBlocked;  // S (or stick down) already held at a no-button lip launch

        // Any air is trick air (decision 3)
        private RailGrindController _railGrind;
        private bool _jumpAir;            // this air began with OnJump (a jump or a lip launch): pays BasicJump, flips from a ramp
        private bool _steerSpinGuard;     // steer already held as the air began: it spins only once let go
        private TrickType _paidSpin;      // what the last landing paid, for its name
        private TrickType _paidFlip;
        private GrabType _paidGrab;
        private bool Grinding => _railGrind != null && _railGrind.IsGrinding;

        // Combo tracking
        private List<TrickType> _comboTricks = new List<TrickType>();
        private int _comboCount;
        private float _lastLandTime;
        private Dictionary<TrickType, int> _trickRepeatCount = new Dictionary<TrickType, int>();

        // Events
        public event System.Action<string, int> OnTrickCompleted;   // name, points
        public event System.Action<int> OnComboUpdated;             // combo count
        public event System.Action<int> OnComboEnded;               // total points
        public event System.Action<GrabType> OnGrabStarted;         // the grab that will score this jump

#pragma warning disable CS0067 // raised once the landing judge is in (workstream B)
        /// <summary>
        /// Raised once per landing of an air this controller tracked (a jump, a lip, a free air), at
        /// the touchdown (JumpController.OnLand), or when a grind takes a jump or free air (then
        /// Judged false, Clean). Order in one landing: OnLanded, then OnTrickCompleted (if Points &gt;
        /// 0), then OnComboUpdated (only for a link). For a crash: OnComboEnded (if a combo was on),
        /// then OnLanded (Crash, Points 0), then the wipeout's own events. Not raised for an air that
        /// ended unpaid. Not raised yet.
        /// </summary>
        public event System.Action<LandingResult> OnLanded;
#pragma warning restore CS0067

        // Properties
        public int ComboCount => _comboCount;
        public bool IsPerformingTrick => _currentTrick.Type != TrickType.None || _currentTrick.Grab != GrabType.None;
        /// <summary>
        /// In the air for tricks: spins, grabs and (from ramps) flips count. It starts with OnJump (a
        /// jump or a lip), or with SnowboardPhysics.InTrickAir for any other air (a free air). It ends at
        /// the landing, or unpaid in a wipeout, a crevasse, a grind that took over a free air, or a
        /// relocation (SnowboardPhysics.OnRelocated: the combo is left to its chain window, unlike
        /// ResetMotion, which ends it).
        /// </summary>
        public bool IsAirborne => _isAirborne;
        public bool IsFlipping => _isAirborne && _currentTrick.IsFlipping;
        public float FlipRotation => _currentTrick.FlipRotation;   // degrees, + = frontflip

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
        /// the ground. It is Q/E, the bumpers and the mouse (PlayerInput.SpinInput) or the steer,
        /// whichever is pushed harder; a steer held as the air began counts only once let go. For
        /// RiderAnimator in place of SpinInput.
        /// </summary>
        public float SpinRate { get; private set; }

        /// <summary>The last landing's grade; Clean before any and after a motion reset. Not judged yet: Clean.</summary>
        public LandingGrade LastGrade { get; private set; }

        /// <summary>
        /// Degrees of rig roll for the sway after a sketchy landing (or a refused landing crash):
        /// LandingJudge.SwayRoll(t, side), |value| &lt;= 12, 0 after 0.8 s and at rest. World-side
        /// sign (+ to the rider's right as they face). RiderAnimator feeds it to RiderPoseInput.SwayRoll.
        /// Not judged yet: 0.
        /// </summary>
        public float SwayRoll { get; private set; }

        /// <summary>Seconds of the stomp's speed boost left (LandingJudge.StompSeconds at a stomp, counting down; 0 when none). Not judged yet: 0.</summary>
        public float StompBoostRemaining { get; private set; }

        /// <summary>In the air, with a rodeo (a bumper flip) started this air. Not yet: false.</summary>
        public bool IsRodeo { get; private set; }

        private void Awake()
        {
            if (_input == null) _input = GetComponent<PlayerInput>();
            if (_jumpController == null) _jumpController = GetComponent<JumpController>();
            _powerups = GetComponent<PowerupManager>();
            _physics = GetComponent<SnowboardPhysics>();
            _railGrind = GetComponent<RailGrindController>();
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
        }

        /// <summary>
        /// Teleport, run start or recovery: a jump, a held grab or a combo from before must not
        /// score on the first landing afterwards (restarting mid-air used to do exactly that).
        /// </summary>
        private void HandleMotionReset()
        {
            _isAirborne = false;
            _currentTrick.Reset();
            _flipForwardBlocked = false;
            _flipBackwardBlocked = false;
            _jumpAir = false;
            _steerSpinGuard = false;
            SpinRate = 0f;
            EndCombo(false);
        }

        /// <summary>Put down elsewhere (PlayerController.RelocateTo): whatever air the rider was in is over and pays nothing.</summary>
        private void HandleRelocated()
        {
            EndAirUnpaid();
            _jumpAir = false;
            _steerSpinGuard = false;
            _flipForwardBlocked = false;
            _flipBackwardBlocked = false;
        }

        private void Update()
        {
            if (GameManager.Instance?.CurrentState != GameState.Playing)
                return;

            // Falling into a crevasse: no landing will come, so the jump is over and input can't spin the view
            if (_physics != null && _physics.InCrevasse)
            {
                if (_isAirborne)
                {
                    _isAirborne = false;
                    _currentTrick.Reset();
                }
                SpinRate = 0f;
                return;
            }

            // Any air is trick air once it has lasted SpinRules.AirGrace or began with a launch (decision 3);
            // a jump or a lip has already started it through OnJump
            if (!_isAirborne && _physics != null && _physics.InTrickAir && !Grinding) BeginFreeAir();

            if (_isAirborne)
            {
                // A wipeout takes the air away, and a grind takes a free air: nothing from it scores
                if ((_physics != null && _physics.MovementLocked) || (!_jumpAir && Grinding))
                {
                    EndAirUnpaid();
                }
                else
                {
                    ProcessSpinInput();
                    ProcessGrabInput();
                    ProcessFlipInput();
                    UpdateTrickProgress();
                }
            }
            else
            {
                SpinRate = 0f;

                // No jump inside the chain window: the combo is over. Ending it here (rather than
                // silently at the next landing) lets the HUD and the coin magnet stop on time.
                if (_comboCount > 0 && Time.time - _lastLandTime > Constants.Combo.ChainWindow) EndCombo(true);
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
            _launchedFromRamp = false;                       // flips stay off ramps
            _flipForwardBlocked = _flipBackwardBlocked = false;
            _steerSpinGuard = _input != null && Mathf.Abs(_input.SteerInput) > SpinRules.SteerPush;
        }

        /// <summary>The air is over and pays nothing (a wipeout, a grind that took a free air, a relocation).</summary>
        private void EndAirUnpaid()
        {
            _isAirborne = false;
            SpinRate = 0f;
            _currentTrick.Reset();
        }

        private void OnJumpStarted(float estimatedAirtime)
        {
            _isAirborne = true;
            _jumpAir = true;
            _airStartTime = Time.time;
            _currentTrick.Reset();
            _currentTrick.StartTime = Time.time;
            // Cache ramp state at jump start since JumpController resets it immediately
            _launchedFromRamp = _jumpController != null &&
                                _jumpController.CurrentRamp != JumpController.RampType.None;

            // Lips pop the rider with no jump press, often while W is still held to tuck or S to
            // brake, and those are the flip keys. A direction already held then only counts once
            // it has been let go and pressed again (JumpController treats a lip launch with jump
            // involved as the deliberate W+Jump, so nothing is blocked)
            bool auto = _jumpController != null && _jumpController.LastLaunchWasAuto;
            _flipForwardBlocked = auto && _input.FlipForwardHeld;
            _flipBackwardBlocked = auto && _input.FlipBackwardHeld;

            // The touch pad's take-off guard for the steer: a steer held as the board leaves waits to be let go
            _steerSpinGuard = _input != null && Mathf.Abs(_input.SteerInput) > SpinRules.SteerPush;
        }

        private void ProcessSpinInput()
        {
            SpinRate = ReadSpinRate();
            if (Mathf.Abs(SpinRate) > SpinRules.DeadZone)
            {
                float spinAmount = SpinRate * _spinSpeed * Time.deltaTime;
                _currentTrick.Rotation += spinAmount;
                transform.Rotate(0, spinAmount, 0);   // the root turns; the physics' velocity does not
            }
        }

        /// <summary>
        /// In the air for full-speed steer and mouse spins: a jump or a launch off a lip at once, any other
        /// air once it has lasted SpinRules.SteerAirGrace. In a shorter free air (a mogul hop, a crest pop)
        /// the steer turns the rider at the carve rate and the mouse keeps looking round.
        /// </summary>
        public bool FullSpinAir => _isAirborne && (_jumpAir
            || (_physics != null && SpinRules.FullSteerSpin(_physics.Launched, _physics.AirTime)));

        /// <summary>
        /// Q/E, the bumpers and (in the air) the mouse, or the steer, whichever is pushed harder. A steer
        /// held as the air began waits to be let go (SpinRules.SteerRelease). On the touch controls the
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

        private void ProcessFlipInput()
        {
            if (_currentTrick.IsFlipping) return;

            // Can only flip if launched from a ramp (use cached value since ramp is reset after jump)
            if (!_launchedFromRamp) return;

            // A blocked direction frees up once its key or stick is actually let go
            if (_flipForwardBlocked && !_input.FlipForwardHeld) _flipForwardBlocked = false;
            if (_flipBackwardBlocked && !_input.FlipBackwardHeld) _flipBackwardBlocked = false;

            bool forward = _input.FlipForward && !_flipForwardBlocked;
            bool backward = _input.FlipBackward && !_flipBackwardBlocked;

            if (forward || backward)
            {
                _currentTrick.IsFlipping = true;
                // Committed for the rest of the jump: letting go of W must not turn a
                // frontflip into a backflip
                _currentTrick.FlipDirection = forward ? 1f : -1f;
            }
        }

        private void UpdateTrickProgress()
        {
            if (_currentTrick.IsFlipping)
            {
                // RiderAnimator rotates the rider's body and view by FlipRotation
                _currentTrick.FlipRotation += _currentTrick.FlipDirection * _flipSpeed * Time.deltaTime;
            }
        }

        private void OnLandingInternal(float airTime, bool wasClean)
        {
            if (!_isAirborne) return;

            _isAirborne = false;
            SpinRate = 0f;

            // Calculate and award points
            int totalPoints = CalculateTrickScore(airTime, wasClean);

            if (totalPoints > 0)
            {
                // Check combo chain: window is measured from last landing to next JUMP start,
                // not landing-to-landing, so use the air start time for the window check.
                // Landing-to-landing would be impossible to chain since airtime alone exceeds
                // the chain window for any meaningful trick.
                if (_airStartTime - _lastLandTime <= Constants.Combo.ChainWindow && _comboCount > 0)
                {
                    _comboCount++;
                }
                else
                {
                    // New combo
                    _comboCount = 1;
                    _trickRepeatCount.Clear();
                }

                // Apply combo multiplier, the Golden Board's x2 while it lasts, and the coin
                // bonus's x2 once the run has earned it
                float multiplier = GetComboMultiplier(_comboCount);
                if (_powerups != null) multiplier *= _powerups.TrickMultiplier;
                if (GameManager.Instance != null) multiplier *= GameManager.Instance.CurrentRun.CoinTrickMultiplier;
                int finalPoints = Mathf.RoundToInt(totalPoints * multiplier);

                // Report to game
                string trickName = BuildTrickName();
                OnTrickCompleted?.Invoke(trickName, finalPoints);
                OnComboUpdated?.Invoke(_comboCount);

                GameManager.Instance?.AddTrickScore(finalPoints, _comboCount);

                // Trigger feedback (screen shake + haptics)
                if (GameFeedback.Instance != null)
                {
                    GameFeedback.Instance.TriggerTrickLand(finalPoints);
                }

                _lastLandTime = Time.time;
            }

            _currentTrick.Reset();
        }

        private int CalculateTrickScore(float airTime, bool wasClean)
        {
            int total = 0;

            // Spin: the best tier the airtime met (a 540 with 1.2 s of air pays a 360)
            _paidSpin = SpinTrickForTier(SpinRules.PaidTier(_currentTrick.Rotation, airTime));
            if (_paidSpin != TrickType.None)
            {
                var def = TrickDatabase.GetDefinition(_paidSpin);
                if (def != null) total += ApplyRepetitionPenalty(_paidSpin, def.BasePoints);
            }

            // Grab (timing-based): in an air that began without a launch only with SpinRules.MinFreeGrabAir of air
            _paidGrab = _currentTrick.Grab != GrabType.None && (_jumpAir || airTime >= SpinRules.MinFreeGrabAir)
                ? _currentTrick.Grab : GrabType.None;
            if (_paidGrab != GrabType.None)
                total += CalculateGrabPoints(_currentTrick.GrabStartTime, _currentTrick.GrabHoldDuration);

            // Flip (ramp launches only, as before)
            _paidFlip = _currentTrick.IsFlipping ? GetFlipTrickFromRotation(_currentTrick.FlipRotation) : TrickType.None;
            if (_paidFlip != TrickType.None)
            {
                var def = TrickDatabase.GetDefinition(_paidFlip);
                if (def != null) total += def.BasePoints;
            }

            // Style bonuses, then the clean land bonus
            total = ApplyStyleBonuses(total, _paidSpin, _paidGrab, _paidFlip != TrickType.None);
            if (wasClean && total > 0) total += Constants.Score.CleanLandBonus;

            // A plain jump still pays; a plain hop off a crest or an edge does not
            if (total == 0 && _jumpAir && airTime >= 0.3f) total = Constants.Score.BasicJump;
            return total;
        }

        /// <summary>The spin trick of a tier of half turns (SpinRules.TierFor): 1 is the 180 ... 6 the 1080.</summary>
        private static TrickType SpinTrickForTier(int tier) => tier switch
        {
            1 => TrickType.Spin180, 2 => TrickType.Spin360, 3 => TrickType.Spin540,
            4 => TrickType.Spin720, 5 => TrickType.Spin900, 6 => TrickType.Spin1080,
            _ => TrickType.None
        };

        private int CalculateGrabPoints(float grabStartTime, float holdDuration)
        {
            // Base points from timing
            int basePoints;
            if (grabStartTime >= 1.0f) basePoints = 600;      // Expert (late grab)
            else if (grabStartTime >= 0.6f) basePoints = 450; // Skilled
            else if (grabStartTime >= 0.3f) basePoints = 300; // Standard
            else basePoints = 150;                            // Panic grab

            // Hold bonus: +50 per 0.5s, max 2s
            float clampedHold = Mathf.Min(holdDuration, 2f);
            int holdBonus = Mathf.FloorToInt(clampedHold / 0.5f) * 50;

            return basePoints + holdBonus;
        }

        private TrickType GetFlipTrickFromRotation(float rotation)
        {
            float absRotation = Mathf.Abs(rotation);

            if (absRotation >= 720 - 45) return rotation > 0 ? TrickType.DoubleFront : TrickType.DoubleBack;
            if (absRotation >= 360 - 45) return rotation > 0 ? TrickType.Frontflip : TrickType.Backflip;

            return TrickType.None;
        }

        private int ApplyRepetitionPenalty(TrickType trick, int basePoints)
        {
            if (!_trickRepeatCount.ContainsKey(trick))
            {
                _trickRepeatCount[trick] = 0;
            }

            _trickRepeatCount[trick]++;
            int repeatCount = _trickRepeatCount[trick];

            float multiplier = repeatCount switch
            {
                1 => 1.0f,
                2 => 1.0f,
                3 => Constants.Combo.RepeatPenalty50,
                4 => Constants.Combo.RepeatPenalty25,
                _ => Constants.Combo.RepeatPenaltyMin
            };

            return Mathf.RoundToInt(basePoints * multiplier);
        }

        private int ApplyStyleBonuses(int total, TrickType spin, GrabType grab, bool flipped)
        {
            float multiplier = 1f;

            bool hasSpin = spin != TrickType.None;
            bool hasGrab = grab != GrabType.None;

            // Flip + Spin + Grab = x3
            if (flipped && hasSpin && hasGrab)
            {
                multiplier = 3f;
            }
            // Flip + Spin = x2
            else if (flipped && hasSpin)
            {
                multiplier = 2f;
            }
            // Spin + Grab = x1.5
            else if (hasSpin && hasGrab)
            {
                multiplier = 1.5f;
            }

            return Mathf.RoundToInt(total * multiplier);
        }

        private float GetComboMultiplier(int comboLength)
        {
            return comboLength switch
            {
                1 => 1.0f,
                2 => 1.5f,
                3 => 2.0f,
                4 => 2.5f,
                _ => Constants.Combo.MaxMultiplier
            };
        }

        /// <summary>The name of what the landing paid (CalculateTrickScore), spin, flip, grab: "Air" when only the jump paid.</summary>
        private string BuildTrickName()
        {
            List<string> parts = new List<string>();

            // Spin
            if (_paidSpin != TrickType.None)
            {
                var def = TrickDatabase.GetDefinition(_paidSpin);
                if (def != null) parts.Add(def.Name);
            }

            // Flip
            if (_paidFlip != TrickType.None)
            {
                var def = TrickDatabase.GetDefinition(_paidFlip);
                if (def != null) parts.Add(def.Name);
            }

            // Grab
            if (_paidGrab != GrabType.None)
            {
                parts.Add(TrickDatabase.GetGrabName(_paidGrab));
            }

            return parts.Count > 0 ? string.Join(" ", parts) : "Air";
        }

        public void EndCombo(bool wasClean)
        {
            if (_comboCount > 0)
            {
                OnComboEnded?.Invoke(_comboCount);
            }
            _comboCount = 0;
            _comboTricks.Clear();
            _trickRepeatCount.Clear();
        }
    }
}

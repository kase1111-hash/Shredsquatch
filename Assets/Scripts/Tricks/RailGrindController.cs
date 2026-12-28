using UnityEngine;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Powerups;

namespace Shredsquatch.Tricks
{
    public class RailGrindController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private SnowboardPhysics _physics;
        [SerializeField] private PlayerInput _input;
        [SerializeField] private TrickController _trickController;

        [Header("Grind Settings")]
        [SerializeField] private float _balanceDecayRate = 0.5f;
        [SerializeField] private float _balanceSensitivity = 2f;
        [SerializeField] private float _maxWobble = 1f;
        [SerializeField] private float _ollieForce = 8f;

        // Rail progress from which jumping off pays the ollie bonus
        private const float PerfectDismountProgress = 0.9f;

        // State
        private bool _isGrinding;
        private RailType _currentRailType;
        private float _grindDuration;
        private float _grindDistance;        // Meters traveled on rail
        private readonly GrindBalance _balance = new GrindBalance();   // Easy
        private readonly GrindTilt _tilt = new GrindTilt();            // the others
        private readonly GrindWarning _warning = new GrindWarning();
        private bool _tilts;                 // this grind rides by _tilt
        private Difficulty _difficulty;      // the run's, as the grind started
        private float _yawBefore;            // the heading the rider last had off any deck
        private GrindSurface _kinkLine;      // the piece whose knots are being passed...
        private float _kinkAlong;            // ...and how far along it the last look was
        private GrindSurface _aheadLine;     // the piece whose knots have been looked at ahead of the board...
        private float _aheadSeen;            // ...how far along it...
        private float _aheadSeenNext;        // ...and how far along the piece after it
        private float _lineAhead;            // metres of the line still ahead where the grind began
        private CrashHandler _crash;
        private int _grindScore;
        private int _farScore;               // the part of _grindScore the combo does not multiply (GrindPay)
        private float _entryRotation;        // For spin-on bonus
        private bool _isHoldingGrab;
        private Transform _currentRail;
        private float _railProgress;         // 0 to 1 along rail
        private float _scoreRemainder;       // Fractional points carried between frames
        private bool _grabAwarded;           // Grab bonus pays once per grind

        private PowerupManager _powerups;

        // Park boxes (ridden on top; contact comes from SnowboardPhysics' box lock)
        private JumpController _jumpController;
        private bool _isBoxGrind;
        private GrindSurface _boxSurface;
        private GrindSurface _bailedSurface; // Box just fallen off; no re-grind until the rider leaves it
        private float _offBoxTimer;
        private float _boxEntryProgress;     // Deck progress where the slide began

        // Grind lines (GrindSurface.IsLine)
        private GrindLineGate _lineGate;
        private int _lineCap;                // Most per-metre points this grind pays; 0 = no cap
        private int _lineEarned;             // Per-metre points paid this grind, against the cap
        private GrindSurface _lastLine;
        private float _lastLineLeftAt = float.NegativeInfinity;

        // A hop off a grouped or high line keeps the grind for a re-snap: the score, timer and cap wait
        // here (with _isGrinding false) until the rider lands back on the line or the hold runs out
        private bool _hopHeld;
        private int _hopNoted;          // the last trick's serial as it began
        private bool _payingHop;
        private float _heldSince;
        private float _heldOffFor;           // Seconds grounded off the line while held
        private bool _heldAirborne;          // The hop has left the deck (a re-snap needs that first)

        // The rail beside this one (GrindSurface.Twin): a hop across onto it is a held hop that the fall made
        private bool _crossing;
        private int _crossSide;              // the way it goes, +1 right
        private int _caughtGroup;            // the pair of rails (LineGroup) the catches are counted for...
        private int _caught;                 // ...how many there have been...
        private float _sinceCaught;          // ...and the seconds ridden since the last

        // From one rail to another (GrindPay.IsTransfer): how this grind is being left, and what the last one left was
        private float _jumpedOffAt = -1f;    // when the rider jumped off it; under 0 when they have not
        private Transform _leftRail;         // the rail the last grind was jumped off, null when it ended another way
        private GrindSurface _leftLine;
        private float _leftAt;
        private bool _snowSinceJump;         // the board has been down on the snow since the jump
        private bool _isTransfer;            // the grind now on is one

        private string _grindName;           // what is ridden, for TrickController.Last

        // Properties
        public bool IsGrinding => _isGrinding;
        public bool IsBoxGrinding => _isGrinding && _isBoxGrind;
        /// <summary>-1 to 1: how far over the rider is, + to the left; steering right (+) brings it back. They come off at either end.</summary>
        public float Balance => _tilts ? _tilt.Value : _balance.Value;
        public float GrindDuration => _grindDuration;
        public RailType CurrentRailType => _currentRailType;

        /// <summary>0 while the rider keeps correcting; 1 at the moment they fall off for not doing so (GrindBalance.Risk, GrindTilt.Risk).</summary>
        public float IdleFallProgress => !_isGrinding ? 0f : _tilts ? _tilt.Risk : _balance.Risk(Constants.Rail.BalanceDecayTime);

        /// <summary>Which way to push to stay on, once it is getting late: +1 right, -1 left, 0 while there is no hurry.</summary>
        public int PushSide => !_isGrinding || Mathf.Abs(Balance) < GrindTilt.HelpFrom ? 0 : Balance > 0f ? 1 : -1;

        /// <summary>About to come off (GrindTilt.Teetering): steer the PushSide now. Never on Easy.</summary>
        public bool Teetering => _isGrinding && _tilts && _tilt.Teetering;

        /// <summary>What is left of the warning while Teetering, 1 to 0 (GrindTilt.WarnLeft); 1 otherwise.</summary>
        public float WarnLeft => Teetering ? _tilt.WarnLeft : 1f;

        /// <summary>The side the last failed grind tipped off to, -1 left, +1 right; 0 when it was no tilt that ended it. Set before OnGrindFail.</summary>
        public int LastFallSide { get; private set; }

        /// <summary>A knock of the warning: raised over and over while Teetering, faster as it runs out. What is left of it, 1 to 0.</summary>
        public event System.Action<float> OnTeeterKnock;

        /// <summary>A sharp bend is coming in GrindWarning.BendNotice seconds: its degrees.</summary>
        public event System.Action<float> OnBendAhead;

        /// <summary>The wind across the rail, -1..1, + pushes to the rider's right, 0 in calm. All but Easy (GrindTilt.Wind). Whoever makes the weather sets it every frame.</summary>
        public float WindLean { get; set; }

        /// <summary>On a snow bike: a little steadier on a rail and slower to put right (GrindTilt.BikeGrowth, BikeSteer), and heavier against a fence.</summary>
        public bool OnBike { get; set; }

        // A dogsled's runners grind nothing: a rail is a bump, or nothing at all
        private bool OnSled => _physics != null && _physics.Ride.IsSled;

        /// <summary>
        /// A long rail ridden from its uphill end to its last metre in one grind (hops that land back on it
        /// count): its whole length (m). Raised just before OnGrindComplete, whose points hold the bonus.
        /// </summary>
        public event System.Action<float> OnWholeRail;

        /// <summary>Fallen off one rail and caught by the one beside it (TwinRailRules): raised on landing there, the points for it paid.</summary>
        public event System.Action<int> OnSecondRail;

        /// <summary>
        /// What the last failed grind paid: the metres ridden of a long line (GrindSurface.IsLongLine),
        /// without its bonuses or any multiplier; 0 for anything shorter. Set before OnGrindFail.
        /// </summary>
        public int LastFailPoints { get; private set; }

        /// <summary>The last completed grind was jumped to from another rail, and paid twice. Set before OnGrindComplete.</summary>
        public bool LastWasTransfer { get; private set; }

        /// <summary>The last completed grind was marked down as the same move again (ComboRules.RepeatFactor). Set before OnGrindComplete.</summary>
        public bool LastWasMarkedDown { get; private set; }

        // Events
        public event System.Action<int> OnGrindComplete;         // points
        public event System.Action<float> OnGrindDistanceComplete; // meters
        public event System.Action<string> OnGrindStart;         // rail name
        public event System.Action OnGrindFail;

        /// <summary>The box or grind line being ridden on top of; null otherwise (tag-rail grinds included).</summary>
        public GrindSurface CurrentSurface => _isGrinding && _isBoxGrind ? _boxSurface : null;

        /// <summary>Riding a grind line (GrindSurface.IsLine): IsBoxGrinding is also true, so the pose is the box pose.</summary>
        public bool IsLineGrinding
        {
            get
            {
                GrindSurface surface = CurrentSurface;
                return surface != null && surface.IsLine;
            }
        }

        /// <summary>Riding a high grind line (a lift cable).</summary>
        public bool IsHighGrinding => IsLineGrinding && CurrentSurface.High;

        /// <summary>The grind line last ridden (kept after it ends, for the lifts' hop and knock checks); null when none.</summary>
        public GrindSurface LastLine => _lastLine != null ? _lastLine : null;

        /// <summary>Seconds since the rider left LastLine (0 while on it; +Infinity when there is none).</summary>
        public float SinceLeftLine
        {
            get
            {
                if (IsLineGrinding) return 0f;
                if (LastLine == null) return float.PositiveInfinity;
                return Time.time - _lastLineLeftAt;
            }
        }

        /// <summary>
        /// A hop off a grouped or high line is held for a re-snap: landing back on that line, its
        /// GrindSurface.Next or a line of its LineGroup within GrindLineRules.HopTime (and within
        /// ResnapTime of touching the snow) carries the same grind on.
        /// </summary>
        public bool IsHopHeld => _hopHeld;

        /// <summary>A grind line ended without paying (balance fail, KnockOff, crash, reset): the deck closes and the rider drops to the snow.</summary>
        public event System.Action<GrindSurface> OnLineDropped;

        /// <summary>
        /// Knock the rider off the grind line they are on (a lift chair, a car): the grind fails
        /// (OnGrindFail, no points but the metres ridden of a long line), the deck closes and the
        /// rider drops to the snow. False, doing nothing, when not on a line.
        /// </summary>
        public bool KnockOff()
        {
            if (!IsLineGrinding) return false;
            EndGrind(false);
            return true;
        }

        private void Awake()
        {
            if (_physics == null) _physics = GetComponent<SnowboardPhysics>();
            if (_input == null) _input = GetComponent<PlayerInput>();
            if (_trickController == null) _trickController = GetComponent<TrickController>();
            _jumpController = GetComponent<JumpController>();
            _powerups = GetComponent<PowerupManager>();
            _crash = GetComponent<CrashHandler>();
            _lineGate = GetComponent<GrindLineGate>();
            if (_lineGate == null) _lineGate = gameObject.AddComponent<GrindLineGate>();
        }

        private void Start()
        {
            if (_jumpController != null)
            {
                _jumpController.OnJump += HandleJump;
            }

            if (_physics != null)
            {
                // A grind never survives a crash, teleport, run reset or recovery
                _physics.OnCrash += CancelGrind;
                _physics.OnMotionReset += CancelGrind;
            }
        }

        private void OnDestroy()
        {
            if (_jumpController != null)
            {
                _jumpController.OnJump -= HandleJump;
            }

            if (_physics != null)
            {
                _physics.OnCrash -= CancelGrind;
                _physics.OnMotionReset -= CancelGrind;
            }
        }

        private void Update()
        {
            GameState? state = GameManager.Instance?.CurrentState;
            if (state != GameState.Playing)
            {
                // Game over, menu or no manager: don't carry a stale grind into the next run
                if ((_isGrinding || _hopHeld) && state != GameState.Paused) CancelGrind();
                return;
            }

            if (OnSled)
            {
                if (_isGrinding || _hopHeld) CancelGrind();
                return;
            }

            UpdateHeldHop();
            WatchForSnow();
            if (_physics != null && _physics.CurrentGrindSurface == null) _yawBefore = transform.eulerAngles.y;
            UpdateBoxContact();
            if (!_isGrinding) return;

            UpdateGrind();
            UpdateBalance();
            CheckGrindEnd();
        }

        public void StartGrind(Transform rail, RailType type, float entryRotation = 0f)
        {
            StartGrind(rail, type, entryRotation, null);
        }

        // line: the box or line ridden on top of, null for a tag rail
        private void StartGrind(Transform rail, RailType type, float entryRotation, GrindSurface line)
        {
            // A held hop that ends on something else pays out first
            if (_hopHeld) ResolveHeldHop();

            bool sameLine = line != null && _leftLine != null
                ? line == _leftLine || line.CarriesOnTo(_leftLine) || _leftLine.CarriesOnTo(line)
                : rail == _leftRail;
            _isTransfer = GrindPay.IsTransfer(_leftRail != null, sameLine, Time.time - _leftAt, _snowSinceJump);
            _leftRail = null;
            _leftLine = null;
            _jumpedOffAt = -1f;

            _isGrinding = true;
            _currentRail = rail;
            _currentRailType = type;
            _grindDuration = 0f;
            _grindDistance = 0f;
            _grindScore = 0;
            _farScore = 0;
            StartBalance(type, line, entryRotation);
            _entryRotation = entryRotation;
            _railProgress = 0f;
            _isBoxGrind = false;
            _boxSurface = null;
            _offBoxTimer = 0f;
            _boxEntryProgress = 0f;
            _scoreRemainder = 0f;
            _grabAwarded = false;
            _lineCap = 0;
            _lineEarned = 0;

            // Apply spin entry bonus
            if (Mathf.Abs(entryRotation) >= 180f)
            {
                _grindScore += Constants.Score.RailSpinEntry;
            }

            _grindName = line != null && !string.IsNullOrEmpty(line.DisplayName) ? line.DisplayName : GetRailName(type);
            OnGrindStart?.Invoke(_grindName);
        }

        // Easy balances as it always has (GrindBalance); the others tilt (GrindTilt)
        private void StartBalance(RailType type, GrindSurface line, float spun)
        {
            GameManager manager = GameManager.Instance;
            _difficulty = manager != null ? manager.CurrentDifficulty : Difficulty.Normal;
            _tilts = GrindTilt.Applies(_difficulty);
            _kinkLine = null;
            _aheadLine = null;
            _warning.Reset();
            LastFallSide = 0;
            _lineAhead = 0f;
            if (_caughtGroup != 0 && (line == null || line.LineGroup != _caughtGroup)) _caughtGroup = 0;
            if (!_tilts)
            {
                _balance.Start(line != null && line.IsLongLine);
                return;
            }

            GrindTilt.Feel feel = GrindTilt.FeelOf(_difficulty);
            float across = line != null ? line.LateralOffset(transform.position) : 0f;
            float turned = line != null ? Mathf.DeltaAngle(line.AxisYaw, _yawBefore) : 0f;
            float start = GrindTilt.StartTilt(across, turned, Mathf.Abs(spun) >= 180f, OnBike, feel);
            _tilt.Start(feel, GrindTilt.ScaleOf(type, line != null && line.High), start, Random.value, Random.value, Random.value);
        }

        /// <summary>
        /// Start a box slide when the rider is locked onto a box deck, and end it a moment
        /// after they leave it.
        /// </summary>
        private void UpdateBoxContact()
        {
            // Non-null only while SnowboardPhysics holds the heading lock on a box
            GrindSurface surface = _physics != null ? _physics.CurrentGrindSurface : null;
            if (_bailedSurface != null && surface != _bailedSurface) _bailedSurface = null;

            bool onDeck = surface != null && surface.IsOnDeck(transform.position);

            if (!_isGrinding)
            {
                // A ragdolling rider (edge catch on the lead-in) can slide onto the deck: that is no slide
                if (onDeck && surface != _bailedSurface && !_physics.MovementLocked)
                {
                    // Back on the line hopped off (or the next one, or one of its group): the same grind
                    if (_hopHeld && _heldAirborne && _boxSurface != null
                        && (surface == _boxSurface || _boxSurface.CarriesOnTo(surface)))
                    {
                        _hopHeld = false;
                        _isGrinding = true;
                        _jumpedOffAt = -1f;
                        _kinkLine = null;
                        _aheadLine = null;
                        if (!_crossing) _tilt.Landed();
                        CarryOnTo(surface);
                        if (_crossing) LandAcross(surface);
                        return;
                    }

                    StartGrind(surface.transform, surface.Type, _trickController != null ? _trickController.SpinIntoGrind : 0f, surface);
                    _isBoxGrind = true;
                    _boxSurface = surface;
                    _boxEntryProgress = surface.GetProgress(transform.position);
                    _lineCap = surface.IsLine ? GrindLineRules.Cap(surface.Type, surface.PointsCap) : 0;
                    _lineEarned = 0;
                    if (surface.IsLine)
                    {
                        _lastLine = surface;
                        _lineAhead = MetresAhead(surface, _boxEntryProgress);
                    }
                }
                return;
            }

            if (!_isBoxGrind) return;

            if (onDeck && surface == _boxSurface)
            {
                _offBoxTimer = 0f;
            }
            else if (onDeck && _boxSurface != null && _boxSurface.CarriesOnTo(surface))
            {
                // The line runs on into the next one (or a line of its group): same trick, score and timer
                CarryOnTo(surface);
            }
            else
            {
                _offBoxTimer += Time.deltaTime;
                if (_offBoxTimer > ExitGrace(_boxSurface))
                {
                    EndBoxGrind(false);
                }
            }
        }

        // Metres of a line from here to its end, over all the pieces still to come
        private static float MetresAhead(GrindSurface line, float progress)
        {
            const int MostPieces = 64;
            float metres = line.LineLength * (1f - progress);
            GrindSurface next = line.Next;
            for (int i = 0; next != null && i < MostPieces; i++)
            {
                metres += next.LineLength;
                next = next.Next;
            }
            return metres;
        }

        /// <summary>Seconds off the deck before a slide ends: chained and grouped lines wait for a re-snap.</summary>
        private static float ExitGrace(GrindSurface surface)
        {
            if (surface != null && surface.IsLine && (surface.Next != null || surface.LineGroup != 0))
            {
                return GrindLineRules.ResnapTime;
            }
            return Constants.Box.ExitGrace;
        }

        /// <summary>Carry the grind on to a line that continues the one ridden, keeping its score, timer and cap.</summary>
        private void CarryOnTo(GrindSurface surface)
        {
            // Cleared on a chain means entered near the start of the first line and left near the end of the last
            _boxEntryProgress = _boxEntryProgress <= 1f - GrindLineRules.ClearShare ? 0f : 1f;
            _railProgress = 0f;
            _boxSurface = surface;
            _currentRail = surface.transform;
            _isBoxGrind = true;
            _offBoxTimer = 0f;
            _lastLine = surface;
        }

        /// <summary>A held hop pays out when it runs out: in the air too long, or on the snow past the re-snap time.</summary>
        private void UpdateHeldHop()
        {
            if (!_hopHeld) return;

            if (_boxSurface == null)
            {
                ResolveHeldHop();
                return;
            }

            if (_physics != null && !_physics.IsGrounded) _heldAirborne = true;
            bool grounded = _physics != null && _physics.IsGrounded && _physics.CurrentGrindSurface == null;
            _heldOffFor = grounded ? _heldOffFor + Time.deltaTime : 0f;

            if (Time.time - _heldSince > GrindLineRules.HopTime || _heldOffFor > GrindLineRules.ResnapTime)
            {
                ResolveHeldHop();
            }
        }

        /// <summary>The board back on the snow after a jump off a rail (not in the very moment of the jump).</summary>
        private void WatchForSnow()
        {
            if (_snowSinceJump || _isGrinding || _physics == null) return;
            float jumped = _jumpedOffAt >= 0f ? _jumpedOffAt : _leftAt;
            if (Time.time - jumped > 0.1f && _physics.IsGrounded && _physics.CurrentGrindSurface == null) _snowSinceJump = true;
        }

        // The rider has jumped off what they are grinding
        private void NoteJumpOff()
        {
            _jumpedOffAt = Time.time;
            _snowSinceJump = false;
        }

        /// <summary>Pay a held hop as a jump off the line.</summary>
        private void ResolveHeldHop()
        {
            if (!_hopHeld) return;
            _hopHeld = false;
            _heldOffFor = 0f;
            _isGrinding = true;
            if (_crossing)
            {
                // The other rail was missed after all: a fall like any other
                _crossing = false;
                EndGrind(false);
                return;
            }
            _payingHop = true;
            EndBoxGrind(true);
            _payingHop = false;
        }

        private void UpdateGrind()
        {
            _grindDuration += Time.deltaTime;
            _sinceCaught += Time.deltaTime;

            // A box slide only counts deck travel: the exit-grace frames after leaving the deck would
            // otherwise let a one-frame touch at speed pass the minimum slide distance and score
            if (_isBoxGrind && _offBoxTimer > 0f) return;

            // Track distance traveled (speed in m/s * time)
            _grindDistance += _physics.CurrentSpeed * Time.deltaTime;

            // Lines pay per metre ridden; boxes and tag rails per second. Long grinds pay more
            // (x1.33 after 2 s, x2 after 5 s).
            float rate = IsLineGrinding
                ? GrindLineRules.PointsPerMetre(_currentRailType) * _physics.CurrentSpeed
                : GetRailPointsPerSecond(_currentRailType);

            // Carry the fraction between frames so no points are lost to per-frame rounding
            _scoreRemainder += rate * GrindLineRules.DurationScale(_grindDuration) * Time.deltaTime;
            int wholePoints = Mathf.FloorToInt(_scoreRemainder);
            _scoreRemainder -= wholePoints;

            // A line's cap holds its per-metre points only; the spin, grab, ollie and clear bonuses are not capped
            if (_lineCap > 0) wholePoints = Mathf.Min(wholePoints, _lineCap - _lineEarned);
            _lineEarned += wholePoints;
            _grindScore += wholePoints;
            if (_grindDistance > GrindPay.ComboMetres) _farScore += wholePoints;

            // Check for grab while grinding (the bonus pays once per grind)
            if (_input.GrabInput > 0)
            {
                if (!_isHoldingGrab)
                {
                    _isHoldingGrab = true;
                    if (!_grabAwarded)
                    {
                        _grindScore += Constants.Score.RailGrabBonus;
                        _grabAwarded = true;
                    }
                }
            }
            else
            {
                _isHoldingGrab = false;
            }

            // Speed while grinding
            UpdateGrindSpeed();

            // Move along rail
            UpdateRailPosition();
        }

        private void UpdateBalance()
        {
            if (_tilts)
            {
                UpdateTilt();
                return;
            }

            // Player input affects balance
            float balanceInput = _input.SteerInput;

            // Boxes, benches and ledges are wider than rails, so balancing on them is more forgiving;
            // thin rails and cables keep the rail sensitivity even when ridden as lines
            float sensitivity = _isBoxGrind && (!IsLineGrinding || GrindLineRules.BoxLike(_currentRailType))
                ? Constants.Box.BalanceSensitivity
                : _balanceSensitivity;

            // The rules, a long line's slow lean included, are GrindBalance's
            if (_balance.Step(balanceInput, Time.deltaTime, sensitivity, _balanceDecayRate, Time.time,
                Constants.Rail.BalanceDecayTime, _maxWobble))
            {
                if (!CrossOver(_balance.Value, _input.SteerInput)) EndGrind(false);
            }
        }

        // All but Easy: the tilt, thrown about by the rail's own bends
        private void UpdateTilt()
        {
            // Rolling off the end: whatever the tilt, there is nothing left to fall off
            if (_isBoxGrind && _offBoxTimer > 0f) return;

            if (IsLineGrinding)
            {
                float along = _boxSurface.transform.InverseTransformPoint(transform.position).z;
                PassKnots(_boxSurface, along);
                LookAhead(_boxSurface, along);
            }
            if (_tilt.Step(_input.SteerInput, _physics.CurrentSpeedKmh, Time.deltaTime, _isHoldingGrab, OnBike, WindLean))
            {
                FallOff();
                return;
            }

            if (_warning.Step(_tilt.Teetering, _tilt.WarnLeft, Time.deltaTime))
            {
                Rumble(0.15f, 0.35f, 0.1f);
                OnTeeterKnock?.Invoke(_tilt.WarnLeft);
            }
        }

        // Felt in the hands as well, where there is something to feel it with
        private static void Rumble(float low, float high, float seconds)
        {
            if (GameFeedback.Instance != null) GameFeedback.Instance.TriggerRumble(low, high, seconds);
        }

        /// <summary>Every bend passed since the last frame throws the rider: the dips and humps of a piece, and the join to the next.</summary>
        private void PassKnots(GrindSurface line, float along)
        {
            Vector3[] points = line.LocalPoints;
            if (points == null || points.Length < 2) return;
            if (_kinkLine != line)
            {
                if (_kinkLine != null && _kinkLine.Next == line && _kinkLine.LocalPoints != null)
                {
                    Vector3[] before = _kinkLine.LocalPoints;
                    Kink(Mathf.DeltaAngle(_kinkLine.AxisYaw, line.AxisYaw), PitchOf(points, 0) - PitchOf(before, before.Length - 2));
                    _kinkAlong = 0f;
                }
                else
                {
                    _kinkAlong = along;
                }
                _kinkLine = line;
            }
            for (int i = 1; i < points.Length - 1; i++)
            {
                if (points[i].z > _kinkAlong && points[i].z <= along) Kink(0f, PitchOf(points, i) - PitchOf(points, i - 1));
            }
            _kinkAlong = Mathf.Max(_kinkAlong, along);
        }

        private void Kink(float turn, float dip)
        {
            _tilt.Kink(turn, dip);
            if (Mathf.Abs(turn) + Mathf.Abs(dip) >= GrindWarning.SharpBend) Rumble(0.3f, 0.1f, 0.08f);
        }

        /// <summary>
        /// The bends the board will be on in a moment, on this piece, at the join and on the next: the sharp
        /// ones are told, each of them once.
        /// </summary>
        private void LookAhead(GrindSurface line, float along)
        {
            Vector3[] points = line.LocalPoints;
            if (points == null || points.Length < 2) return;
            if (_aheadLine != line)
            {
                bool rodeOn = _aheadLine != null && _aheadLine.Next == line;
                _aheadSeen = rodeOn ? _aheadSeenNext : along;
                _aheadSeenNext = 0f;
                _aheadLine = line;
            }

            float reach = along + GrindWarning.NoticeMetres(_physics.CurrentSpeedKmh), end = points[points.Length - 1].z;
            float sharpest = SharpestBend(points, _aheadSeen, reach);
            Vector3[] on = line.Next != null ? line.Next.LocalPoints : null;
            if (on != null && on.Length >= 2 && reach >= end)
            {
                if (_aheadSeen < end)
                {
                    float join = Mathf.Abs(Mathf.DeltaAngle(line.AxisYaw, line.Next.AxisYaw)) + Mathf.Abs(PitchOf(on, 0) - PitchOf(points, points.Length - 2));
                    sharpest = Mathf.Max(sharpest, join);
                }
                sharpest = Mathf.Max(sharpest, SharpestBend(on, _aheadSeenNext, reach - end));
                _aheadSeenNext = Mathf.Max(_aheadSeenNext, reach - end);
            }
            _aheadSeen = Mathf.Max(_aheadSeen, reach);
            if (sharpest >= GrindWarning.SharpBend) OnBendAhead?.Invoke(sharpest);
        }

        // The sharpest dip or hump (degrees) of a piece between two places along it, its ends left out
        private static float SharpestBend(Vector3[] points, float from, float to)
        {
            float sharpest = 0f;
            for (int i = 1; i < points.Length - 1; i++)
            {
                if (points[i].z > from && points[i].z <= to) sharpest = Mathf.Max(sharpest, Mathf.Abs(PitchOf(points, i) - PitchOf(points, i - 1)));
            }
            return sharpest;
        }

        // How steeply (degrees) the stretch from point i to the next climbs
        private static float PitchOf(Vector3[] points, int i)
        {
            Vector3 d = points[i + 1] - points[i];
            return Mathf.Atan2(d.y, d.z) * Mathf.Rad2Deg;
        }

        /// <summary>
        /// Tilted too far: off to that side (GrindFallRules). Off a rail or a ledge the rider slips down
        /// beside it and rides on; on Hard and Extreme one who had let it go wrecks. Off a box, whose deck is broad and
        /// solid, only the slide's points are gone.
        /// </summary>
        private void FallOff()
        {
            if (CrossOver(_tilt.Value, _tilt.Steering)) return;

            GrindSurface line = CurrentSurface;
            bool onLine = line != null && line.IsLine;
            bool high = onLine && line.High;
            float kmh = _physics.CurrentSpeedKmh;
            Vector3 right = line != null ? line.RightFlat : transform.right;
            Vector3 way = right * GrindFallRules.Side(_tilt.Value);
            bool wreck = !GrindLineRules.BoxLike(_currentRailType)
                && GrindFallRules.Wrecks(_difficulty, _tilt.Value, _tilt.Steering, kmh);
            LastFallSide = GrindFallRules.Side(_tilt.Value);

            EndGrind(false);
            if (wreck && _crash != null && _crash.Knockdown(transform.position - way, kmh, way)) return;
            if (onLine) _physics.SlipOff(way, high ? GrindFallRules.HighSlipPush : GrindFallRules.SlipPush, GrindFallRules.SlipTurn, GrindFallRules.SlipSpeed);
        }

        /// <summary>
        /// A fall toward the rail beside this one: across onto it (TwinRailRules, SnowboardPhysics.HopAcross), the grind
        /// held as over a hop until the board is down there. False, with nothing done, when there is none on that side, it
        /// ends too soon or the chances in this pair are used up: then it is a fall like any other.
        /// </summary>
        private bool CrossOver(float tilt, float steering)
        {
            GrindSurface line = CurrentSurface;
            if (line == null || line.Twin == null || _physics.MovementLocked) return false;
            Vector3 at = transform.position;
            int side = GrindFallRules.Side(tilt);
            if (!TwinRailRules.Toward(side, -line.Twin.LateralOffset(at))) return false;

            // Where the hop comes down: that far on, on whichever piece of the other rail is there
            float seconds = TwinRailRules.Seconds(_physics.Gravity);
            Vector3 down = at + line.AxisFlat * (_physics.CurrentSpeed * seconds);
            GrindSurface to = line.Twin;
            while (to.Next != null && to.GetProgress(down) >= 1f) to = to.Next;

            if (line.LineGroup != _caughtGroup)
            {
                _caughtGroup = line.LineGroup;
                _caught = 0;
                _sinceCaught = 0f;
            }
            TwinRailRules.Chance chance = TwinRailRules.Of(_difficulty);
            float left = MetresAhead(to, to.GetProgress(down));
            if (!TwinRailRules.Catches(in chance, _caught, _sinceCaught, tilt, steering, left)) return false;
            if (!_physics.HopAcross(to, to.LineHeightAt(down) - line.LineHeightAt(at), seconds)) return false;

            _caught++;
            _sinceCaught = 0f;
            _crossing = true;
            _crossSide = side;
            HoldHop(line);
            Rumble(0.4f, 0.2f, 0.15f);
            return true;
        }

        /// <summary>Down on the other rail: the balance starts anew, still over the way the rider came, and the catch pays.</summary>
        private void LandAcross(GrindSurface surface)
        {
            _crossing = false;
            _warning.Reset();
            if (_tilts)
            {
                TwinRailRules.Chance chance = TwinRailRules.Of(_difficulty);
                _tilt.Start(GrindTilt.FeelOf(_difficulty), GrindTilt.ScaleOf(surface.Type, surface.High),
                    TwinRailRules.LandingTilt(in chance, _crossSide), Random.value, Random.value, Random.value);
            }
            else
            {
                _balance.Start(surface.IsLongLine);
            }
            Rumble(0.5f, 0.3f, 0.12f);
            GameManager.Instance?.AddBonusScore(TwinRailRules.Points, ScoreSource.SecondRail);
            RideFeats.Raise(RideFeat.SecondRail);
            OnSecondRail?.Invoke(TwinRailRules.Points);
            NoteTrick("Second Rail", TwinRailRules.Points, 1f);
        }

        private void UpdateGrindSpeed()
        {
            // Accelerate while grinding (up to max)
            float currentSpeedKmh = _physics.CurrentSpeedKmh;
            float accelerationKmh = Constants.Rail.AccelerationRate * Time.deltaTime;

            // Metal barriers accelerate faster
            if (_currentRailType == RailType.MetalBarrier)
            {
                accelerationKmh *= 2f;
            }

            float targetSpeedKmh = Mathf.Min(
                currentSpeedKmh + accelerationKmh,
                Constants.Rail.MaxGrindSpeed
            );

            // Apply the speed boost (convert km/h delta to m/s)
            float speedDeltaKmh = targetSpeedKmh - currentSpeedKmh;
            if (speedDeltaKmh > 0)
            {
                _physics.ApplyBoost(speedDeltaKmh / 3.6f);
            }
        }

        private void UpdateRailPosition()
        {
            if (_isBoxGrind)
            {
                // Real progress along the deck; UpdateBoxContact decides when the slide ends
                if (_boxSurface != null && _offBoxTimer <= 0f)
                {
                    _railProgress = Mathf.Max(_railProgress, _boxSurface.GetProgress(transform.position));
                }
                return;
            }

            if (_currentRail == null) return;

            // Move player along rail
            // This is simplified - real implementation would follow rail spline
            _railProgress += _physics.CurrentSpeed * Time.deltaTime / 50f; // Normalize by rail length

            if (_railProgress >= 1f)
            {
                // Reached end of rail
                EndGrind(true);
            }
        }

        private void CheckGrindEnd()
        {
            // JumpController handles jumping off a box (see HandleJump)
            if (_isBoxGrind) return;

            // Jump off rail
            if (_input.JumpPressed)
            {
                NoteJumpOff();

                // Check if ollie at end for bonus
                bool perfectDismount = _railProgress >= PerfectDismountProgress;

                if (perfectDismount)
                {
                    _grindScore += Constants.Score.RailOllieBonus;
                }

                EndGrind(true, true);
            }
        }

        private void HandleJump(float estimatedAirTime)
        {
            if (!_isGrinding) return;
            NoteJumpOff();

            if (_isBoxGrind)
            {
                // A hop off a grouped or high line (over a lift chair) waits for a re-snap
                GrindSurface line = CurrentSurface;
                if (line != null && line.IsLine && (line.LineGroup != 0 || line.High)
                    && _jumpController != null && !_jumpController.LastLaunchWasAuto)
                {
                    HoldHop(line);
                    return;
                }

                EndBoxGrind(true);
            }
            else
            {
                // A lip popped the rider off mid-rail, or a charge held onto the rail was released
                // (a fresh press is handled in CheckGrindEnd). A jump the player made still earns
                // the dismount bonus. jumped: false, since JumpController already launched.
                if (_jumpController != null && !_jumpController.LastLaunchWasAuto
                    && _railProgress >= PerfectDismountProgress)
                {
                    _grindScore += Constants.Score.RailOllieBonus;
                }

                EndGrind(true);
            }
        }

        // Off the line for a moment: the grind waits for the rider to land back on it, or on one of its group
        private void HoldHop(GrindSurface line)
        {
            _isGrinding = false;
            _hopHeld = true;
            _hopNoted = _trickController != null ? _trickController.Last.Serial : 0;
            _heldSince = Time.time;
            _heldOffFor = 0f;
            _heldAirborne = false;
            _offBoxTimer = 0f;
            _lastLine = line;
            _lastLineLeftAt = Time.time;
        }

        /// <summary>
        /// Finish a box slide that was ridden off the end or side, or ollied off.
        /// </summary>
        private void EndBoxGrind(bool viaJump)
        {
            if (!_isGrinding || !_isBoxGrind) return;

            // Clipping a corner is not a slide (and riding off it is no drop)
            if (_grindDistance < Constants.Box.MinSlideDistance)
            {
                ClearGrind();
                return;
            }

            // Pays for riding on near the start and off near the end, not for a landing near the far end.
            // Each end is judged on its own: both are snapped to whole frames, so their difference can fall
            // short of ClearProgress on a full ride at low frame rates.
            bool cleared = IsLineGrinding
                ? GrindLineRules.Cleared(_boxEntryProgress, _railProgress)
                : _boxEntryProgress <= 1f - Constants.Box.ClearProgress && _railProgress >= Constants.Box.ClearProgress;
            if (cleared)
            {
                _grindScore += Constants.Box.ClearBonus;
            }

            if (viaJump && _railProgress >= Constants.Box.OllieProgress)
            {
                _grindScore += Constants.Score.RailOllieBonus;
            }

            // A long rail ridden from end to end; a lift's cable has no end worth the name
            if (IsLineGrinding && !_boxSurface.High && _boxSurface.Next == null
                && GrindLineRules.WholeRail(_lineAhead, _boxSurface.GroupLength, _railProgress))
            {
                int whole = GrindLineRules.WholeRailBonus(_boxSurface.GroupLength);
                _grindScore += whole;
                _farScore += whole;
                _grindName = "Whole Rail";
                OnWholeRail?.Invoke(_boxSurface.GroupLength);
            }

            // jumped: false, so no ApplyJumpForce here; JumpController already launched
            EndGrind(true);
        }

        public void EndGrind(bool success, bool jumped = false)
        {
            if (!_isGrinding) return;

            bool onLine = IsLineGrinding;
            GrindSurface line = _boxSurface;
            if (onLine)
            {
                _lastLine = line;
                _lastLineLeftAt = Time.time;
            }

            // Falling off a box blocks an instant re-grind of the same box
            if (!success && _isBoxGrind) _bailedSurface = _boxSurface;

            _isGrinding = false;

            if (success)
            {
                // Log pile launch bonus
                if (_currentRailType == RailType.LogPile && jumped)
                {
                    _physics.ApplyJumpForce(_ollieForce * 1.5f); // Extra height
                }
                else if (jumped)
                {
                    _physics.ApplyJumpForce(_ollieForce);
                }

                // A link of the combo like any trick, but for a short one; twice for one jumped to from another rail
                GrindLink link = _trickController != null
                    ? _trickController.LinkGrind(_currentRailType, _grindDistance)
                    : new GrindLink { Combo = 1f, Repeat = 1f };
                LastWasTransfer = _isTransfer;
                LastWasMarkedDown = link.Repeat < 1f;
                if (_isTransfer) _grindName = "Rail to Rail";

                // The Golden Board and the coin bonus double grind points like any other trick
                float multiplier = _powerups != null ? _powerups.TrickMultiplier : 1f;
                if (GameManager.Instance != null) multiplier *= GameManager.Instance.CurrentRun.CoinTrickMultiplier;
                if (_isTransfer) multiplier *= Constants.Score.RailTransferMultiplier;
                _grindScore = GrindPay.Points(_grindScore - _farScore, _farScore, link.Combo, multiplier * link.Repeat);
                NoteLeft(line);

                OnGrindComplete?.Invoke(_grindScore);
                OnGrindDistanceComplete?.Invoke(_grindDistance);
                GameManager.Instance?.LiveRun?.RecordGrind(_grindDistance);

                // Add to game score
                GameManager.Instance?.AddTrickScore(_grindScore, Mathf.Max(1, link.Count), ScoreSource.Grind);
                NoteTrick(_grindName, _grindScore, multiplier * link.Combo, link.Count, link.Repeat);
            }
            else
            {
                // A failed line closes its deck so the rider drops to the snow
                if (onLine)
                {
                    _lineGate.Drop(line);
                    OnLineDropped?.Invoke(line);
                }

                // The metres of a long line are kept, without its bonuses or any multiplier, and
                // without counting as a trick landed
                LastFailPoints = onLine && line.IsLongLine ? _lineEarned : 0;
                if (LastFailPoints > 0)
                {
                    OnGrindDistanceComplete?.Invoke(_grindDistance);
                    GameManager.Instance?.LiveRun?.RecordGrindMetres(_grindDistance);
                    GameManager.Instance?.AddBonusScore(LastFailPoints, ScoreSource.Grind);
                    NoteTrick(_grindName, LastFailPoints, 1f);
                }
                OnGrindFail?.Invoke();
            }

            _currentRail = null;
            _grindScore = 0;
            _farScore = 0;
            _jumpedOffAt = -1f;
            _isBoxGrind = false;
            _boxSurface = null;
            _scoreRemainder = 0f;
            _lineCap = 0;
            _lineEarned = 0;
        }

        // Paid: the next rail may be a transfer from this one, if it was jumped off
        private void NoteLeft(GrindSurface line)
        {
            if (_jumpedOffAt < 0f) return;
            _leftRail = _currentRail;
            _leftLine = _isBoxGrind ? line : null;
            _leftAt = _jumpedOffAt;
        }

        // Paid and in the run's score: the last trick now (TrickController.Last), unless this is a hop off a line paid
        // late and what was done off it has been landed since
        private void NoteTrick(string what, int points, float multiplier, int comboCount = 0, float repeat = 1f)
        {
            if (_trickController == null) return;
            LastTrick last = _trickController.Last;
            if (_payingHop && last.Serial > _hopNoted && (last.Kind == LastTrickKind.Air || last.Kind == LastTrickKind.Bail)) return;
            _trickController.NoteGrind(what, points, multiplier, comboCount, repeat);
        }

        /// <summary>
        /// End any grind silently: no score and no grind events (crash, teleport, run reset, game
        /// over). A grind line (or a hop held over one) closes its deck and raises OnLineDropped.
        /// </summary>
        public void CancelGrind()
        {
            bool onLine = (_isGrinding || _hopHeld) && _isBoxGrind && _boxSurface != null && _boxSurface.IsLine;
            if (onLine)
            {
                GrindSurface line = _boxSurface;
                _lastLine = line;
                _lastLineLeftAt = Time.time;
                _lineGate.Drop(line);
                OnLineDropped?.Invoke(line);
            }
            ClearGrind();
            _caughtGroup = 0;
            _leftRail = null;
            _leftLine = null;
        }

        /// <summary>Forget the grind: no score and no events.</summary>
        private void ClearGrind()
        {
            _hopHeld = false;
            _crossing = false;
            _heldOffFor = 0f;
            _isGrinding = false;
            _isBoxGrind = false;
            _boxSurface = null;
            _currentRail = null;
            _grindScore = 0;
            _farScore = 0;
            _jumpedOffAt = -1f;
            _scoreRemainder = 0f;
            _isHoldingGrab = false;
            _lineCap = 0;
            _lineEarned = 0;
        }

        private int GetRailPointsPerSecond(RailType type)
        {
            return type switch
            {
                RailType.FallenPine => 150,
                RailType.FenceRail => 200,
                RailType.LogPile => 250,
                RailType.MetalBarrier => 300,
                RailType.CabinRidge => 350,
                RailType.PipeRail => 400,
                RailType.ChairliftCable => 300, // Variable 200-400
                RailType.FunBox => Constants.Box.FunBoxPointsPerSecond,
                RailType.FlatBox => Constants.Box.FlatBoxPointsPerSecond,
                RailType.DownBox => Constants.Box.DownBoxPointsPerSecond,
                _ => 150
            };
        }

        private string GetRailName(RailType type)
        {
            return type switch
            {
                RailType.FallenPine => "Fallen Pine",
                RailType.FenceRail => "Fence Rail",
                RailType.LogPile => "Log Pile",
                RailType.MetalBarrier => "Metal Barrier",
                RailType.CabinRidge => "Cabin Ridge",
                RailType.PipeRail => "Pipe Rail",
                RailType.ChairliftCable => "Chairlift Cable",
                RailType.FunBox => "Fun Box",
                RailType.FlatBox => "Flat Box",
                RailType.DownBox => "Down Box",
                RailType.Bench => "Bench",
                RailType.Ledge => "Ledge",
                RailType.Cable => "Lift Cable",
                _ => "Rail"
            };
        }

        // Called by rail colliders
        private void OnTriggerEnter(Collider other)
        {
            if (_isGrinding || OnSled) return;
            if (!other.CompareTag("Rail")) return;

            // Determine rail type
            RailType type = RailType.FenceRail; // Default

            if (other.name.Contains("Pine")) type = RailType.FallenPine;
            else if (other.name.Contains("Fence")) type = RailType.FenceRail;
            else if (other.name.Contains("Log")) type = RailType.LogPile;
            else if (other.name.Contains("Metal") || other.name.Contains("Barrier")) type = RailType.MetalBarrier;
            else if (other.name.Contains("Cabin")) type = RailType.CabinRidge;
            else if (other.name.Contains("Pipe")) type = RailType.PipeRail;
            else if (other.name.Contains("Chair") || other.name.Contains("Cable")) type = RailType.ChairliftCable;

            // Check entry angle/distance
            float distFromCenter = Vector3.Distance(
                transform.position,
                other.ClosestPoint(transform.position)
            );

            if (distFromCenter <= Constants.Rail.EntryTolerance)
            {
                StartGrind(other.transform, type);
            }
        }
    }
}

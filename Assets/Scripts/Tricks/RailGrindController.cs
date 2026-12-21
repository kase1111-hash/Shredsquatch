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
        private float _balance;              // -1 to 1
        private float _wobbleTimer;
        private int _grindScore;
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

        // Properties
        public bool IsGrinding => _isGrinding;
        public bool IsBoxGrinding => _isGrinding && _isBoxGrind;
        public float Balance => _balance;
        public float GrindDuration => _grindDuration;
        public RailType CurrentRailType => _currentRailType;

        /// <summary>0 while the rider keeps correcting; 1 at the moment they fall off for not doing so.</summary>
        public float IdleFallProgress => _isGrinding ? Mathf.Clamp01(_wobbleTimer / Constants.Rail.BalanceDecayTime) : 0f;

        // Events
        public event System.Action<int> OnGrindComplete;         // points
        public event System.Action<float> OnGrindDistanceComplete; // meters
        public event System.Action<string> OnGrindStart;         // rail name
        public event System.Action OnGrindFail;

        // Grind lines (workstream D). Until D lands these are stubs: no line is ever ridden.

        /// <summary>The box or grind line being ridden on top of; null otherwise (tag-rail grinds included). Stub: null.</summary>
        public GrindSurface CurrentSurface => null;

        /// <summary>Riding a grind line (GrindSurface.IsLine): IsBoxGrinding is also true, so the pose is the box pose. Stub: false.</summary>
        public bool IsLineGrinding => false;

        /// <summary>Riding a high grind line (a lift cable). Stub: false.</summary>
        public bool IsHighGrinding => false;

        /// <summary>The grind line last ridden (kept after it ends, for the lifts' hop and knock checks); null when none. Stub: null.</summary>
        public GrindSurface LastLine => null;

        /// <summary>Seconds since the rider left LastLine (0 while on it; +Infinity when there is none). Stub: +Infinity.</summary>
        public float SinceLeftLine => float.PositiveInfinity;

#pragma warning disable CS0067 // raised once grind lines are in (workstream D)
        /// <summary>A grind line ended without paying (balance fail, KnockOff, crash, reset): the deck closes and the rider drops to the snow. Not raised yet.</summary>
        public event System.Action<GrindSurface> OnLineDropped;
#pragma warning restore CS0067

        /// <summary>
        /// Knock the rider off the grind line they are on (a lift chair, a car): the grind fails
        /// (OnGrindFail, no points), the deck closes and the rider drops to the snow. False, doing
        /// nothing, when not on a line. Stub: false.
        /// </summary>
        public bool KnockOff()
        {
            return false;
        }

        private void Awake()
        {
            if (_physics == null) _physics = GetComponent<SnowboardPhysics>();
            if (_input == null) _input = GetComponent<PlayerInput>();
            if (_trickController == null) _trickController = GetComponent<TrickController>();
            _jumpController = GetComponent<JumpController>();
            _powerups = GetComponent<PowerupManager>();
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
                if (_isGrinding && state != GameState.Paused) CancelGrind();
                return;
            }

            UpdateBoxContact();
            if (!_isGrinding) return;

            UpdateGrind();
            UpdateBalance();
            CheckGrindEnd();
        }

        public void StartGrind(Transform rail, RailType type, float entryRotation = 0f)
        {
            _isGrinding = true;
            _currentRail = rail;
            _currentRailType = type;
            _grindDuration = 0f;
            _grindDistance = 0f;
            _grindScore = 0;
            _balance = 0f;
            _wobbleTimer = 0f;
            _entryRotation = entryRotation;
            _railProgress = 0f;
            _isBoxGrind = false;
            _boxSurface = null;
            _offBoxTimer = 0f;
            _boxEntryProgress = 0f;
            _scoreRemainder = 0f;
            _grabAwarded = false;

            // Apply spin entry bonus
            if (Mathf.Abs(entryRotation) >= 180f)
            {
                _grindScore += Constants.Score.RailSpinEntry;
            }

            OnGrindStart?.Invoke(GetRailName(type));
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
                    StartGrind(surface.transform, surface.Type);
                    _isBoxGrind = true;
                    _boxSurface = surface;
                    _boxEntryProgress = surface.GetProgress(transform.position);
                }
                return;
            }

            if (!_isBoxGrind) return;

            if (onDeck && surface == _boxSurface)
            {
                _offBoxTimer = 0f;
            }
            else
            {
                _offBoxTimer += Time.deltaTime;
                if (_offBoxTimer > Constants.Box.ExitGrace)
                {
                    EndBoxGrind(false);
                }
            }
        }

        private void UpdateGrind()
        {
            _grindDuration += Time.deltaTime;

            // A box slide only counts deck travel: the exit-grace frames after leaving the deck would
            // otherwise let a one-frame touch at speed pass the minimum slide distance and score
            if (_isBoxGrind && _offBoxTimer > 0f) return;

            // Track distance traveled (speed in m/s * time)
            _grindDistance += _physics.CurrentSpeed * Time.deltaTime;

            // Points per second based on rail type
            float pointsPerSec = GetRailPointsPerSecond(_currentRailType);

            // Bonus for long grinds
            if (_grindDuration > 5f)
            {
                pointsPerSec *= 2f; // Double for 5+ seconds
            }
            else if (_grindDuration > 2f)
            {
                pointsPerSec *= 1.33f; // +33% for 2-5 seconds
            }

            // Carry the fraction between frames so no points are lost to per-frame rounding
            _scoreRemainder += pointsPerSec * Time.deltaTime;
            int wholePoints = Mathf.FloorToInt(_scoreRemainder);
            _grindScore += wholePoints;
            _scoreRemainder -= wholePoints;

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
            // Player input affects balance
            float balanceInput = _input.SteerInput;

            // Boxes are wider than rails, so balancing on them is more forgiving
            float sensitivity = _isBoxGrind ? Constants.Box.BalanceSensitivity : _balanceSensitivity;

            if (Mathf.Abs(balanceInput) > 0.1f)
            {
                // Counteract wobble with input
                _balance -= balanceInput * sensitivity * Time.deltaTime;
                _wobbleTimer = 0f;
            }
            else
            {
                // No input = gradual wobble increase
                _wobbleTimer += Time.deltaTime;

                if (_wobbleTimer > Constants.Rail.BalanceDecayTime)
                {
                    // Fall off
                    EndGrind(false);
                    return;
                }

                // Wobble back and forth
                float wobbleSpeed = 1f + _wobbleTimer;
                _balance += Mathf.Sin(Time.time * wobbleSpeed) * _balanceDecayRate * Time.deltaTime;
            }

            _balance = Mathf.Clamp(_balance, -_maxWobble, _maxWobble);

            // Fall off if too unbalanced
            if (Mathf.Abs(_balance) >= _maxWobble)
            {
                EndGrind(false);
            }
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

            if (_isBoxGrind)
            {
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

        /// <summary>
        /// Finish a box slide that was ridden off the end or side, or ollied off.
        /// </summary>
        private void EndBoxGrind(bool viaJump)
        {
            if (!_isGrinding || !_isBoxGrind) return;

            // Clipping a corner is not a slide
            if (_grindDistance < Constants.Box.MinSlideDistance)
            {
                CancelGrind();
                return;
            }

            // Pays for riding on near the start and off near the end, not for a landing near the far end.
            // Each end is judged on its own: both are snapped to whole frames, so their difference can fall
            // short of ClearProgress on a full ride at low frame rates.
            if (_boxEntryProgress <= 1f - Constants.Box.ClearProgress && _railProgress >= Constants.Box.ClearProgress)
            {
                _grindScore += Constants.Box.ClearBonus;
            }

            if (viaJump && _railProgress >= Constants.Box.OllieProgress)
            {
                _grindScore += Constants.Score.RailOllieBonus;
            }

            // jumped: false, so no ApplyJumpForce here; JumpController already launched
            EndGrind(true);
        }

        public void EndGrind(bool success, bool jumped = false)
        {
            if (!_isGrinding) return;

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

                // The Golden Board and the coin bonus double grind points like any other trick
                float multiplier = _powerups != null ? _powerups.TrickMultiplier : 1f;
                if (GameManager.Instance != null) multiplier *= GameManager.Instance.CurrentRun.CoinTrickMultiplier;
                if (multiplier != 1f)
                {
                    _grindScore = Mathf.RoundToInt(_grindScore * multiplier);
                }

                OnGrindComplete?.Invoke(_grindScore);
                OnGrindDistanceComplete?.Invoke(_grindDistance);

                // Add to game score
                GameManager.Instance?.AddTrickScore(_grindScore, 1);
            }
            else
            {
                OnGrindFail?.Invoke();
            }

            _currentRail = null;
            _grindScore = 0;
            _isBoxGrind = false;
            _boxSurface = null;
            _scoreRemainder = 0f;
        }

        /// <summary>
        /// End any grind silently: no score and no events (crash, teleport, run reset, game over).
        /// </summary>
        public void CancelGrind()
        {
            _isGrinding = false;
            _isBoxGrind = false;
            _boxSurface = null;
            _currentRail = null;
            _grindScore = 0;
            _scoreRemainder = 0f;
            _isHoldingGrab = false;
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
            if (_isGrinding) return;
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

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

        // Properties
        public int ComboCount => _comboCount;
        public bool IsPerformingTrick => _currentTrick.Type != TrickType.None || _currentTrick.Grab != GrabType.None;
        public bool IsAirborne => _isAirborne;   // launched and not yet landed: spins, grabs and flips count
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
        /// How fast the rider is being spun this frame, from -1 to 1 of full spin speed; 0 on the
        /// ground. This stub passes the spin input (PlayerInput.SpinInput) through; the full version
        /// also counts steer spins.
        /// </summary>
        public float SpinRate => _isAirborne && _input != null ? _input.SpinInput : 0f;

        private void Awake()
        {
            if (_input == null) _input = GetComponent<PlayerInput>();
            if (_jumpController == null) _jumpController = GetComponent<JumpController>();
            _powerups = GetComponent<PowerupManager>();
            _physics = GetComponent<SnowboardPhysics>();
        }

        private void Start()
        {
            if (_jumpController != null)
            {
                _jumpController.OnJump += OnJumpStarted;
                _jumpController.OnLand += OnLandingInternal;
            }

            if (_physics != null) _physics.OnMotionReset += HandleMotionReset;
        }

        private void OnDestroy()
        {
            if (_jumpController != null)
            {
                _jumpController.OnJump -= OnJumpStarted;
                _jumpController.OnLand -= OnLandingInternal;
            }

            if (_physics != null) _physics.OnMotionReset -= HandleMotionReset;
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
            EndCombo(false);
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
                return;
            }

            if (_isAirborne)
            {
                ProcessSpinInput();
                ProcessGrabInput();
                ProcessFlipInput();
                UpdateTrickProgress();
            }
            else if (_comboCount > 0 && Time.time - _lastLandTime > Constants.Combo.ChainWindow)
            {
                // No jump inside the chain window: the combo is over. Ending it here (rather than
                // silently at the next landing) lets the HUD and the coin magnet stop on time.
                EndCombo(true);
            }
        }

        private void OnJumpStarted(float estimatedAirtime)
        {
            _isAirborne = true;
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
        }

        private void ProcessSpinInput()
        {
            float spinInput = _input.SpinInput;

            if (Mathf.Abs(spinInput) > 0.1f)
            {
                float spinAmount = spinInput * _spinSpeed * Time.deltaTime;
                _currentTrick.Rotation += spinAmount;

                // Rotate player visually
                transform.Rotate(0, spinAmount, 0);
            }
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

            // Spin points
            TrickType spinTrick = GetSpinTrickFromRotation(_currentTrick.Rotation);
            if (spinTrick != TrickType.None)
            {
                var def = TrickDatabase.GetDefinition(spinTrick);
                if (def != null && airTime >= def.MinAirtime)
                {
                    int spinPoints = ApplyRepetitionPenalty(spinTrick, def.BasePoints);
                    total += spinPoints;
                }
            }

            // Grab points (timing-based)
            if (_currentTrick.Grab != GrabType.None)
            {
                int grabPoints = CalculateGrabPoints(_currentTrick.GrabStartTime, _currentTrick.GrabHoldDuration);
                total += grabPoints;
            }

            // Flip points
            if (_currentTrick.IsFlipping)
            {
                TrickType flipTrick = GetFlipTrickFromRotation(_currentTrick.FlipRotation);
                if (flipTrick != TrickType.None)
                {
                    var def = TrickDatabase.GetDefinition(flipTrick);
                    if (def != null)
                    {
                        total += def.BasePoints;
                    }
                }
            }

            // Style bonuses
            total = ApplyStyleBonuses(total, spinTrick, _currentTrick.Grab, _currentTrick.IsFlipping);

            // Clean land bonus
            if (wasClean && total > 0)
            {
                total += Constants.Score.CleanLandBonus;
            }

            // Basic jump if nothing else
            if (total == 0 && airTime >= 0.3f)
            {
                total = Constants.Score.BasicJump;
            }

            return total;
        }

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

        private TrickType GetSpinTrickFromRotation(float rotation)
        {
            float absRotation = Mathf.Abs(rotation);

            if (absRotation >= 1080 - 45) return TrickType.Spin1080;
            if (absRotation >= 900 - 45) return TrickType.Spin900;
            if (absRotation >= 720 - 45) return TrickType.Spin720;
            if (absRotation >= 540 - 45) return TrickType.Spin540;
            if (absRotation >= 360 - 45) return TrickType.Spin360;
            if (absRotation >= 180 - 45) return TrickType.Spin180;

            return TrickType.None;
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

        private string BuildTrickName()
        {
            List<string> parts = new List<string>();

            // Spin
            TrickType spin = GetSpinTrickFromRotation(_currentTrick.Rotation);
            if (spin != TrickType.None)
            {
                var def = TrickDatabase.GetDefinition(spin);
                if (def != null) parts.Add(def.Name);
            }

            // Flip
            if (_currentTrick.IsFlipping)
            {
                TrickType flip = GetFlipTrickFromRotation(_currentTrick.FlipRotation);
                if (flip != TrickType.None)
                {
                    var def = TrickDatabase.GetDefinition(flip);
                    if (def != null) parts.Add(def.Name);
                }
            }

            // Grab
            if (_currentTrick.Grab != GrabType.None)
            {
                parts.Add(TrickDatabase.GetGrabName(_currentTrick.Grab));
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

using UnityEngine;
using System.Collections.Generic;
using Shredsquatch.Core;
using Shredsquatch.UI;
using Shredsquatch.Tricks;

namespace Shredsquatch.Player
{
    public class JumpController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private SnowboardPhysics _physics;
        [SerializeField] private PlayerInput _input;
        private RailGrindController _railGrind;

        [Header("Jump Settings")]
        [SerializeField] private float _chargeRate = 1f;
        [Tooltip("Ramp zones marked AutoLaunch (drops and cliffs) throw the rider at their lip without a button press.")]
        [SerializeField] private bool _autoLaunchOffLips = true;

        // State
        private float _chargeTime;
        private bool _isCharging;

        // A jump released in a mogul hop or crest pop waits this long (s) for the board to meet the snow:
        // the longest there are, at full speed, last just under it
        private const float HopJumpWait = 0.5f;
        private float _hopReleaseAt = -1f;
        private float _airTime;
        private bool _wasGrounded;

        // The press that closed the last page (RESUME, RIDE AGAIN, a receipt) is no jump
        private ReleaseFirst _jumpButton;
        private RampType _currentRamp = RampType.None;
        private float _rampMemoryUntil = -1f;
        private float _lastGroundedTime = -999f;
        private float _lastLaunchTime = -999f;
        private RampType _lastLaunchRamp = RampType.None;

        // Ramp triggers currently overlapped, reference-counted so overlapping zones don't cancel each other
        private readonly List<Collider> _rampColliders = new List<Collider>();
        private readonly List<RampType> _rampTypes = new List<RampType>();
        private readonly List<RampZone> _rampZones = new List<RampZone>();   // null entries for legacy tag triggers
        private float _currentExtraHeight;   // the extra launch height of the zone behind _currentRamp

        // Feet within this height of a lip count as being carried up the deck to it
        private const float LipCarryHeight = 0.35f;

        // The kicker takeoff the rider is in (UpdateTakeoff), its lip and the armed pop (TakeoffRules)
        private RampZone _takeoffZone;            // nearest takeoff zone whose lip is ahead (or at most PastLip behind)
        private float _takeoffMetres;             // horizontal metres to its lip, negative past it
        private float _takeoffClosing;            // m/s toward the lip (horizontal velocity along the zone's axis)
        private float _takeoffFromDeck;           // metres past the deck's entry edge
        private bool _takeoffGates;               // MinSpeed and MaxEntryAngle pass
        private RampZone _takeoffMemory;          // a takeoff zone just left past its lip: a late release still pops
        private float _takeoffMemoryUntil = -1f;
        private RampZone _armedZone;              // a release in the zone waiting for the lip
        private TakeoffGrade _armedGrade;
        private float _armedCharge01;
        private float _armedAt;
        private TakeoffGrade _launchGrade;        // the grade the next Launch reports (then None)

        // Properties
        public float AirTime => _airTime;
        public bool IsAirborne => !_physics.IsGrounded;
        public RampType CurrentRamp => _currentRamp;
        /// <summary>True when the last launch was a lip popping the rider with no jump press.</summary>
        public bool LastLaunchWasAuto { get; private set; }
        public bool IsCharging => _isCharging && _input.JumpHeld && _physics.IsGrounded;
        /// <summary>How big the jump would be if let go now (JumpRules.Share): 0 for a tap, 1 fully charged; 0 when not charging. The rider crouches this deep.</summary>
        public float ChargeProgress => IsCharging ? JumpRules.Share(_chargeTime) : 0f;

        // The kicker takeoff (TakeoffRules): kickers no longer launch on their own; a jump timed
        // into the last moments before the lip pops at the lip.

        /// <summary>On the snow (or within GroundedGrace) in a kicker's takeoff zone: the lip TakeoffRules.Window s or less away, gates passing. The HUD's "JUMP!".</summary>
        public bool InTakeoffZone
        {
            get
            {
                return _takeoffZone != null && _takeoffGates && _takeoffMetres > 0f
                    && TakeoffRules.TimeToLip(_takeoffMetres, _takeoffClosing) <= TakeoffRules.Window
                    && Time.time - _lastGroundedTime <= Constants.Launch.GroundedGrace
                    && _physics != null && !_physics.MovementLocked;
            }
        }

        /// <summary>InTakeoffZone and the lip TakeoffRules.PerfectWindow s or less away.</summary>
        public bool InPerfectWindow => InTakeoffZone && TakeoffRules.TimeToLip(_takeoffMetres, _takeoffClosing) <= TakeoffRules.PerfectWindow;

        /// <summary>Seconds to the lip of the takeoff zone the rider is in; +Infinity when in none or past its lip.</summary>
        public float TakeoffTimeToLip => _takeoffZone != null && _takeoffMetres > 0f
            ? TakeoffRules.TimeToLip(_takeoffMetres, _takeoffClosing)
            : float.PositiveInfinity;

        /// <summary>In the trigger of a kicker, a lip or any other ramp that is still there.</summary>
        public bool IsInRampZone
        {
            get
            {
                for (int i = 0; i < _rampColliders.Count; i++)
                {
                    Collider ramp = _rampColliders[i];
                    if (ramp != null && ramp.enabled && ramp.gameObject.activeInHierarchy) return true;
                }
                return false;
            }
        }

        /// <summary>A jump was released in the zone and will pop at the lip.</summary>
        public bool TakeoffArmed => _armedZone != null;

        /// <summary>How the last launch was timed on a kicker; None for every other launch. Set before OnTakeoff and OnJump, so an OnJump handler can read it.</summary>
        public TakeoffGrade LastTakeoff { get; private set; }

        // Events
        public event System.Action<float> OnJump;           // airtime potential
        public event System.Action<float, bool> OnLand;    // airtime, wasClean
        public event System.Action OnChargeStart;

        /// <summary>The jump being held has reached its full height: raised once a charge.</summary>
        public event System.Action OnChargeFull;

        /// <summary>A kicker takeoff fired (Early, Zone or Perfect); raised inside Launch just before OnJump.</summary>
        public event System.Action<TakeoffGrade> OnTakeoff;

        /// <summary>A PERFECT POP: raised after OnJump with the points (TakeoffRules.PerfectPopPoints, 250), once they are added with GameManager.AddBonusScore.</summary>
        public event System.Action<int> OnPerfectPop;

        private void Awake()
        {
            if (_physics == null) _physics = GetComponent<SnowboardPhysics>();
            if (_input == null) _input = GetComponent<PlayerInput>();
            _railGrind = GetComponent<RailGrindController>();
        }

        private void Start()
        {
            if (_physics != null)
            {
                // Lip launches run inside the physics step, after the ground check and before the move
                _physics.BeforeMove += CheckAutoLaunch;
                _physics.OnMotionReset += HandleMotionReset;

                // A rider put down elsewhere (PlayerController.RelocateTo): no ramp, charge or air carries over
                _physics.OnRelocated += HandleMotionReset;
            }
        }

        private void OnDestroy()
        {
            if (_physics != null)
            {
                _physics.BeforeMove -= CheckAutoLaunch;
                _physics.OnMotionReset -= HandleMotionReset;
                _physics.OnRelocated -= HandleMotionReset;
            }
        }

        public enum RampType
        {
            None,
            SmallBump,      // +1m
            MediumRamp,     // +2m
            LargeKicker,    // +4m
            HalfpipeLip,    // +3m
            CabinAFrame,    // +3m
            CliffJump,      // +5-8m
            LogRamp,        // +2m
            CarDrift = 8    // a parked car's snowbank in the town: +1.5m, +5 km/h
        }

        private void Update()
        {
            if (GameManager.Instance?.CurrentState != GameState.Playing)
            {
                if (GameFlowUI.Instance != null && GameFlowUI.Instance.IsCountingIn)
                {
                    // Pressed in the 3, 2, 1 and held: the charge starts as the ride goes on. One from before the pause is over
                    _jumpButton.Count(_input.JumpHeld);
                    if (!_input.JumpHeld) _isCharging = false;
                }
                else
                {
                    _jumpButton.Page();
                }
                return;
            }

            // Down a crevasse there is no jumping, no air to time and no landing to come
            if (_physics.InCrevasse) return;

            if (_physics.IsGrounded) _lastGroundedTime = Time.time;
            if (_physics.Ride.IsSled)
            {
                HopSled();
                TrackAirTime();
                CheckLanding();
                return;
            }
            RefreshCurrentRamp();
            UpdateTakeoff();

            HandleJumpInput();
            TrackAirTime();
            CheckLanding();
        }

        private void HandleJumpInput()
        {
            bool pageButton = _jumpButton.Ignores(_input.JumpHeld, _input.JumpPressed);

            // Down (a crash, the get-up): no charge starts, none carries over and no armed pop waits
            if (_physics.MovementLocked)
            {
                _isCharging = false;
                _chargeTime = 0f;
                _hopReleaseAt = -1f;
                Disarm();
                return;
            }

            // A mogul hop or a crest pop is the snow's air, not a jump's: a charge may start in it, and a
            // release in it jumps the moment the board is back on the snow (if that comes soon enough)
            bool hop = !_physics.IsGrounded && _physics.PoppedFlight;
            if (_hopReleaseAt >= 0f)
            {
                if (_physics.IsGrounded)
                {
                    _hopReleaseAt = -1f;
                    if (_isCharging) ReleaseJump();
                    return;
                }
                if (Time.time - _hopReleaseAt > HopJumpWait || !hop)
                {
                    _hopReleaseAt = -1f;
                    _isCharging = false;
                }
                else
                {
                    return;
                }
            }

            // Held since a page was up (it closed the page, or was held through a pause): no charge
            // starts or goes on until the button has been let go
            if (pageButton)
            {
                _isCharging = false;
                _chargeTime = 0f;
                return;
            }

            // A release that happened while paused never reached us; don't carry that charge on
            if (_isCharging && !_input.JumpHeld && !_input.JumpReleased)
            {
                _isCharging = false;
            }

            // Start charging on a press, or with jump already held as the board comes down onto the
            // snow (pressed in the air and held through the landing)
            bool freshPress = (_physics.IsGrounded || hop) && _input.JumpPressed;
            bool heldOnto = _physics.IsGrounded && _input.JumpHeld && !_isCharging && _armedZone == null
                && Time.time - _lastLaunchTime >= Constants.Launch.Cooldown;
            if (freshPress || heldOnto)
            {
                _isCharging = true;
                _chargeTime = 0f;
                OnChargeStart?.Invoke();
            }

            // Continue charging (also through a lip, where an auto-launch uses the charge)
            if (_isCharging && _input.JumpHeld)
            {
                bool wasFull = _chargeTime >= Constants.Jump.ChargeTimeMax;
                _chargeTime = Mathf.Min(_chargeTime + Time.deltaTime * _chargeRate, Constants.Jump.ChargeTimeMax);
                if (!wasFull && _chargeTime >= Constants.Jump.ChargeTimeMax) OnChargeFull?.Invoke();
            }

            // Release jump
            if (_isCharging && _input.JumpReleased)
            {
                if (CanJumpNow() && !(hop && JumpRules.Share(_chargeTime) < 1f))
                {
                    ReleaseJump();
                }
                else if (hop)
                {
                    // Released in a mogul hop: the jump waits for the touchdown. Just off the crest too, unless
                    // it is a full one: a smaller jump is measured off the slope, and there is none in the air
                    _hopReleaseAt = Time.time;
                }
                else
                {
                    // Released in the air: the charge is dropped
                    _isCharging = false;
                }
            }
        }

        /// <summary>
        /// A dogsled only hops (DogSledRules.HopHeight), at once and always as high: there is no charge to hold, and a ramp is a hill
        /// like any other, with no lip to time and nothing paid.
        /// </summary>
        private void HopSled()
        {
            _isCharging = false;
            _chargeTime = 0f;
            _hopReleaseAt = -1f;
            _takeoffZone = null;
            _takeoffMemory = null;
            Disarm();
            if (_jumpButton.Ignores(_input.JumpHeld, _input.JumpPressed) || !_input.JumpPressed || _physics.MovementLocked || !CanJumpNow()) return;
            if (Time.time - _lastLaunchTime < Constants.Launch.Cooldown) return;

            _launchGrade = TakeoffGrade.None;
            _physics.ApplyJumpForce(JumpRules.RiseSpeed(DogSledRules.HopHeight, Gravity, _physics.SlopeRise, _physics.FaceRise, 0f),
                JumpRules.FollowedFall(_physics.SlopeRise, 0f));
            Launched(RampType.None, DogSledRules.HopHeight, false);
        }

        /// <summary>
        /// Grounded, or just left the ground (coyote time) without having launched or still rising.
        /// </summary>
        private bool CanJumpNow()
        {
            if (_physics.IsGrounded) return true;

            float now = Time.time;
            return !_physics.IsRising
                && now - _lastGroundedTime <= Constants.Launch.CoyoteTime
                && now - _lastLaunchTime > Constants.Launch.CoyoteTime;
        }

        private void ExecuteJump()
        {
            RampType ramp = _currentRamp;
            float charge01 = _chargeTime / Constants.Jump.ChargeTimeMax;

            // Ollie off a box: counts as a small bump so flips are allowed. The slide's exit grace counts
            // too: a Flat/Down box has no exit ramp, so the lock drops the moment the board leaves the deck,
            // while the grind still pays the ollie bonus for a release in that window.
            bool onBox = _physics.CurrentGrindSurface != null || (_railGrind != null && _railGrind.IsBoxGrinding);
            if (ramp == RampType.None)
            {
                LaunchPlain(onBox ? RampType.SmallBump : RampType.None, charge01);
                return;
            }

            Launch(ramp, charge01, false, _currentExtraHeight);
        }

        /// <summary>
        /// A jump off the snow, a box or a rail (JumpRules): a tap hops over the slope, a hold jumps higher.
        /// ramp only says what the jump counts as (a box's ollie is a small bump) and adds its bonus height.
        /// </summary>
        private void LaunchPlain(RampType ramp, float charge01)
        {
            float share = JumpRules.Share(charge01 * Constants.Jump.ChargeTimeMax);
            float slope = _physics.SlopeRise;
            float height = JumpRules.PlainHeight(share, GetRampBonus(ramp), _physics.Ride.JumpShare);
            _physics.ApplyJumpForce(JumpRules.RiseSpeed(height, Gravity, slope, _physics.FaceRise, share), JumpRules.FollowedFall(slope, share));
            Launched(ramp, height, false);
        }

        /// <summary>
        /// The jump button let go (or a hop's release met the snow): judged against the takeoff zone
        /// the rider is in, if any. In the zone it arms a pop at the lip; on the deck before it, or
        /// just past the lip, it pops at once; anywhere else it is a plain jump.
        /// </summary>
        private void ReleaseJump()
        {
            RampZone zone = _takeoffZone;
            bool late = false;
            if (zone == null || _takeoffMetres <= 0f)
            {
                if (zone == null && _takeoffMemory != null && Time.time <= _takeoffMemoryUntil) zone = _takeoffMemory;
                if (zone != null) late = true;
            }
            if (zone == null)
            {
                ExecuteJump();
                return;
            }

            float charge = _chargeTime / Constants.Jump.ChargeTimeMax;
            TakeoffGrade grade = late
                ? (GatesPass(zone) ? TakeoffGrade.Zone : TakeoffGrade.None)
                : TakeoffRules.Judge(_takeoffMetres, _takeoffClosing, _takeoffFromDeck, _takeoffGates);

            // A takeoff zone never becomes _currentRamp, so this is a plain jump
            if (grade == TakeoffGrade.None)
            {
                ExecuteJump();
                return;
            }

            if (!late && TakeoffRules.PopsAtLip(grade))
            {
                Arm(zone, grade, charge);
                return;
            }
            FireTakeoff(zone, grade, charge);
        }

        private void Arm(RampZone zone, TakeoffGrade grade, float charge01)
        {
            // A second tap while the pop waits takes nothing from the charge it was given
            if (_armedZone == zone) charge01 = Mathf.Max(charge01, _armedCharge01);
            _armedZone = zone;
            _armedGrade = grade;
            _armedCharge01 = charge01;
            _armedAt = Time.time;
            _isCharging = false;
            _chargeTime = 0f;
            _hopReleaseAt = -1f;
        }

        private void Disarm()
        {
            _armedZone = null;
            _armedGrade = TakeoffGrade.None;
            _armedCharge01 = 0f;
        }

        private void FireTakeoff(RampZone zone, TakeoffGrade grade, float charge01)
        {
            Disarm();
            _takeoffMemory = null;
            _launchGrade = grade;
            Launch(zone.Ramp, charge01, false, zone.ExtraLaunchHeight, TakeoffRules.BonusShare(grade), TakeoffRules.HeightScale(grade));

            if (grade == TakeoffGrade.Perfect)
            {
                GameManager.Instance?.AddBonusScore(TakeoffRules.PerfectPopPoints, ScoreSource.PerfectPop);
                OnPerfectPop?.Invoke(TakeoffRules.PerfectPopPoints);
            }
        }

        // A plain jump from where the rider is, for an armed pop that lost its kicker
        private void FirePlain(float charge01)
        {
            Disarm();
            _launchGrade = TakeoffGrade.None;
            LaunchPlain(RampType.None, charge01);
        }

        /// <summary>
        /// BeforeMove, ahead of the auto-launch zones: an armed pop fires when the lip is reached
        /// this frame. True when it launched the rider (one launch a frame).
        /// </summary>
        private bool TryFireArmed()
        {
            if (_armedZone == null)
            {
                // A destroyed zone reads null too: forget it
                if (!ReferenceEquals(_armedZone, null)) Disarm();
                return false;
            }
            if (_physics.MovementLocked)
            {
                Disarm();
                return false;
            }

            RampZone zone = _armedZone;
            float now = Time.time;
            if (_physics.IsGrounded) _lastGroundedTime = now;

            // Steered out of the zone: the press still jumps, here and now
            if (!_rampZones.Contains(zone))
            {
                if (!CanJumpNow())
                {
                    Disarm();
                    return false;
                }
                FirePlain(_armedCharge01);
                return true;
            }

            // Thrown off the deck before the lip (a bump, a crest): the press is spent
            if (now - _lastGroundedTime > Constants.Launch.GroundedGrace)
            {
                Disarm();
                return false;
            }

            Vector3 local = zone.transform.InverseTransformPoint(transform.position);
            bool beside = zone.DeckHalfWidth > 0f && Mathf.Abs(local.x) > zone.DeckHalfWidth + TakeoffRules.LateralMargin;
            float metres = zone.LipLocalZ - local.z;
            float step = Mathf.Max(_physics.CurrentSpeed, TakeoffRules.MinClosingSpeed) * Time.deltaTime;
            if (metres <= step)
            {
                if (beside) FirePlain(_armedCharge01);
                else FireTakeoff(zone, _armedGrade, _armedCharge01);
                return true;
            }

            // Slowed on the deck: judge it where it is
            if (now - _armedAt > TakeoffRules.Window + TakeoffRules.ArmGrace)
            {
                TakeoffGrade grade = TakeoffRules.Judge(metres, Closing(zone), local.z - zone.DeckStartLocalZ, GatesPass(zone));
                if (grade == TakeoffGrade.None) FirePlain(_armedCharge01);
                else FireTakeoff(zone, grade, _armedCharge01);
                return true;
            }
            return false;
        }

        /// <summary>Each Update after RefreshCurrentRamp: the nearest takeoff zone ahead and where the rider is on it.</summary>
        private void UpdateTakeoff()
        {
            _takeoffZone = null;
            float best = float.PositiveInfinity;
            for (int i = 0; i < _rampZones.Count; i++)
            {
                RampZone zone = _rampZones[i];
                if (zone == null || !zone.Takeoff) continue;

                Vector3 local = zone.transform.InverseTransformPoint(transform.position);
                if (zone.DeckHalfWidth > 0f && Mathf.Abs(local.x) > zone.DeckHalfWidth + TakeoffRules.LateralMargin) continue;

                float metres = zone.LipLocalZ - local.z;
                if (metres < -TakeoffRules.PastLip || metres >= best) continue;

                best = metres;
                _takeoffZone = zone;
                _takeoffMetres = metres;
                _takeoffFromDeck = local.z - zone.DeckStartLocalZ;
            }
            if (_takeoffZone == null) return;

            _takeoffClosing = Closing(_takeoffZone);
            _takeoffGates = GatesPass(_takeoffZone);
        }

        // Horizontal speed toward a zone's lip (m/s)
        private float Closing(RampZone zone)
        {
            Vector3 v = _physics.Velocity;
            v.y = 0f;
            return Vector3.Dot(v, Flat(zone.transform.forward));
        }

        private bool GatesPass(RampZone zone)
        {
            return TakeoffRules.Gates(_physics.CurrentSpeed, zone.MinSpeed,
                Vector3.Angle(Flat(transform.forward), Flat(zone.transform.forward)), zone.MaxEntryAngle);
        }

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 1e-6f ? v.normalized : Vector3.forward;
        }

        /// <summary>
        /// The launch off a ramp: button jumps on one, kicker takeoffs and lip auto-launches. A takeoff
        /// pays bonusShare of the ramp's bonus height and speed boost, and scales the height by heightScale.
        /// </summary>
        private void Launch(RampType ramp, float charge01, bool auto, float extraHeight = 0f, float bonusShare = 1f, float heightScale = 1f)
        {
            float jumpHeight = LaunchHeight(ramp, charge01, extraHeight, bonusShare, heightScale);

            // Speed boost goes first so the flight carries it
            float speedBoost = GetRampSpeedBoost(ramp) * bonusShare;
            if (speedBoost > 0f)
            {
                _physics.ApplyBoost(speedBoost / 3.6f); // Convert km/h to m/s
            }

            _physics.ApplyJumpForce(Mathf.Sqrt(2f * Gravity * jumpHeight)); // sqrt(2gh)
            Launched(ramp, jumpHeight, auto);
        }

        /// <summary>What every launch, plain or off a ramp, does once the board has left.</summary>
        private void Launched(RampType ramp, float jumpHeight, bool auto)
        {
            _airTime = 0f;
            _isCharging = false;
            _chargeTime = 0f;
            _lastLaunchTime = Time.time;
            _lastLaunchRamp = ramp;

            // TrickController reads CurrentRamp, LastLaunchWasAuto and LastTakeoff inside OnJump
            LastTakeoff = _launchGrade;
            _launchGrade = TakeoffGrade.None;
            if (LastTakeoff != TakeoffGrade.None) OnTakeoff?.Invoke(LastTakeoff);

            _currentRamp = ramp;
            LastLaunchWasAuto = auto;
            OnJump?.Invoke(EstimateAirTime(jumpHeight, Gravity));

            // Keep the zones still overlapped: Unity never re-sends OnTriggerEnter for a trigger the rider
            // didn't leave, so dropping them would leave a chute wall or kicker dead after landing in it.
            // Cooldown, IsRising and the lip-carry check stop the same lip firing twice.
            _currentRamp = RampType.None;
            _currentExtraHeight = 0f;
            _rampMemoryUntil = -1f;
        }

        private float Gravity => _physics.Gravity > 0f ? _physics.Gravity : 20f;

        /// <summary>
        /// Off a ramp: base height from flat ground plus bonusShare of the ramp bonus and any extra the lip's zone
        /// adds (cliffs launch bigger than drops of the same type), then the charge bonus (0 to 50%),
        /// then heightScale (a PERFECT POP's 10 %) and the ride's share.
        /// </summary>
        private float LaunchHeight(RampType ramp, float charge01, float extraHeight = 0f, float bonusShare = 1f, float heightScale = 1f)
        {
            return (Constants.Jump.BaseHeight + (GetRampBonus(ramp) + Mathf.Max(0f, extraHeight)) * bonusShare)
                * (1f + Mathf.Clamp01(charge01) * Constants.Jump.ChargeBonus) * heightScale * _physics.Ride.JumpShare;
        }

        /// <summary>
        /// BeforeMove handler. Runs inside SnowboardPhysics.Update after the ground check, so the
        /// grounded state is fresh, and before gravity and the move.
        /// </summary>
        private void CheckAutoLaunch()
        {
            if (_physics.Ride.IsSled) return;

            // An armed kicker pop fires whether or not lips launch on their own
            if (TryFireArmed()) return;

            if (!_autoLaunchOffLips || _rampZones.Count == 0) return;
            if (_physics.MovementLocked) return;

            float now = Time.time;
            if (_physics.IsGrounded) _lastGroundedTime = now;

            // Normal case: riding the deck over the lip
            bool ridingDeck = !_physics.IsRising
                && now - _lastGroundedTime <= Constants.Launch.GroundedGrace
                && now - _lastLaunchTime >= Constants.Launch.Cooldown;

            float charge01 = _isCharging ? _chargeTime / Constants.Jump.ChargeTimeMax : 0f;
            float speed = _physics.CurrentSpeed;
            Vector3 forward = transform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 1e-6f) return;
            forward.Normalize();

            for (int i = 0; i < _rampZones.Count; i++)
            {
                RampZone zone = _rampZones[i];
                if (zone == null || !zone.AutoLaunch || speed < zone.MinSpeed) continue;

                Vector3 zoneForward = zone.transform.forward;
                zoneForward.y = 0f;
                if (zoneForward.sqrMagnitude < 1e-6f || Vector3.Angle(forward, zoneForward) > zone.MaxEntryAngle) continue;

                // Lip not reached this frame
                Vector3 local = zone.transform.InverseTransformPoint(transform.position);
                if (zone.LipLocalZ - local.z > speed * Time.deltaTime) continue;

                // A hop released just before the ramp leaves the rider "rising" while the deck carries them
                // up to the lip (or lands them on it inside the cooldown); skipping the pop then would drop
                // them off a 3-4.5 m lip with no air. Feet at lip height, still on the deck (grounded or being
                // carried up it, never falling past the lip mid-flight) and leaving slower than this lip's
                // launch still pops. After a ramp launch only half its speed counts, so a lip can't refire
                // straight after its own launch.
                if (!ridingDeck)
                {
                    bool onDeck = _physics.IsGrounded || _physics.IsRising;
                    float lipLaunchSpeed = Mathf.Sqrt(2f * Gravity * LaunchHeight(zone.Ramp, charge01, zone.ExtraLaunchHeight));
                    float limit = _lastLaunchRamp == RampType.None ? lipLaunchSpeed : 0.5f * lipLaunchSpeed;
                    bool carriedToLip = onDeck && local.y <= LipCarryHeight && _physics.Velocity.y < limit;
                    if (!carriedToLip) continue;
                }

                // The player asked for this launch if jump is held, pressed or released at the lip, a
                // charge's release hasn't been handled yet, or the deck carried a button hop up here.
                // Only a launch nobody asked for is automatic (TrickController won't let a W/S that was
                // just tucking or braking start a flip then).
                bool jumpInvolved = _isCharging || _input.JumpHeld || _input.JumpPressed || _input.JumpReleased;
                bool auto = !jumpInvolved && (ridingDeck || LastLaunchWasAuto);

                // Holding jump through the lip adds the charge
                Launch(zone.Ramp, charge01, auto, zone.ExtraLaunchHeight);
                return; // One launch per frame
            }
        }

        private void TrackAirTime()
        {
            if (!_physics.IsGrounded)
            {
                _airTime += Time.deltaTime;
            }
        }

        private void CheckLanding()
        {
            if (_wasGrounded == false && _physics.IsGrounded)
            {
                // Just landed
                bool cleanLand = EvaluateLanding();
                OnLand?.Invoke(_airTime, cleanLand);
                _airTime = 0f;
                BounceOffRoof();
            }

            _wasGrounded = _physics.IsGrounded;
        }

        // The springy roof (RoofDeck) last bounced off, where on it, and when
        private Collider _bouncedOff;
        private Vector3 _bouncedAt;
        private float _bouncedTime;

        /// <summary>
        /// Down on a car's roof: thrown back up (BounceRules) once the landing has been judged, and only
        /// if it was not a wipeout. The bounce is a free air: a trick off it counts.
        /// </summary>
        private void BounceOffRoof()
        {
            Collider roof = _physics.GroundCollider;
            if (roof == null || _physics.Ride.IsSled || _physics.MovementLocked || !_physics.IsGrounded || _physics.CurrentGrindSurface != null) return;

            RoofDeck deck = RoofDeck.Of(roof);
            if (deck == null || !(deck.Bounce > 0f)) return;

            // Its place on the roof itself, which may be driving down the street
            Vector3 at = roof.transform.InverseTransformPoint(transform.position);
            if (!BounceRules.MayBounce(roof == _bouncedOff, Time.time - _bouncedTime, (at - _bouncedAt).magnitude)) return;

            float up = deck.Bounce * BounceRules.Rebound(_physics.TouchdownFall);
            if (!(up > 0f)) return;
            _bouncedOff = roof;
            _bouncedAt = at;
            _bouncedTime = Time.time;
            _physics.ApplyJumpForce(up);
        }

        private bool EvaluateLanding()
        {
            // Check landing angle vs slope
            // Simplified: assume clean if player is mostly upright
            float playerAngle = Vector3.Angle(transform.up, Vector3.up);
            return playerAngle <= Constants.Jump.LandingAngleClean;
        }

        private float GetRampBonus(RampType ramp) => BonusOf(ramp);

        /// <summary>Metres of height a kind of ramp adds to a plain jump's.</summary>
        public static float BonusOf(RampType ramp)
        {
            return ramp switch
            {
                RampType.SmallBump => 1f,
                RampType.MediumRamp => 2f,
                RampType.LargeKicker => 4f,
                RampType.HalfpipeLip => 3f,
                RampType.CabinAFrame => 3f,
                // Use deterministic value (6.5m average) for leaderboard consistency
                // Cliff jumps provide variable height based on terrain, not randomness
                RampType.CliffJump => 6.5f,
                RampType.LogRamp => 2f,
                RampType.CarDrift => 1.5f,
                _ => 0f
            };
        }

        private float GetRampSpeedBoost(RampType ramp)
        {
            return ramp switch
            {
                RampType.MediumRamp => 10f,
                RampType.LargeKicker => 20f,
                RampType.CabinAFrame => 15f,
                RampType.CliffJump => 25f,
                RampType.LogRamp => 5f,
                RampType.CarDrift => 5f,
                _ => 0f
            };
        }

        private static float EstimateAirTime(float height, float gravity)
        {
            // Time = sqrt(2h/g), up + down
            return Mathf.Sqrt(2f * height / gravity) * 2f;
        }

        public void SetCurrentRamp(RampType ramp)
        {
            _currentRamp = ramp;
            _currentExtraHeight = 0f;
            _rampMemoryUntil = Time.time + Constants.Launch.RampMemory;
        }

        private void OnTriggerEnter(Collider other)
        {
            // Park and terrain zones carry a RampZone; older ramps are recognised by tag
            RampZone zone = other.GetComponent<RampZone>();
            RampType type = zone != null ? zone.Ramp : RampTypeFromTag(other);
            if (type == RampType.None || _rampColliders.Contains(other)) return;

            _rampColliders.Add(other);
            _rampTypes.Add(type);
            _rampZones.Add(zone);
            RefreshCurrentRamp();
        }

        private void OnTriggerExit(Collider other)
        {
            int index = _rampColliders.IndexOf(other);
            if (index >= 0)
            {
                // Left a takeoff zone past its lip: a release in the next moment still pops
                RampZone zone = _rampZones[index];
                if (zone != null && zone.Takeoff && zone.LipLocalZ - zone.transform.InverseTransformPoint(transform.position).z <= 0.05f)
                {
                    _takeoffMemory = zone;
                    _takeoffMemoryUntil = Time.time + Constants.Launch.RampMemory;
                }
                RemoveRampAt(index);
            }
            RefreshCurrentRamp();
        }

        private static RampType RampTypeFromTag(Collider other)
        {
            if (other.CompareTag("SmallBump")) return RampType.SmallBump;
            if (other.CompareTag("MediumRamp")) return RampType.MediumRamp;
            if (other.CompareTag("LargeKicker")) return RampType.LargeKicker;
            if (other.CompareTag("HalfpipeLip")) return RampType.HalfpipeLip;
            if (other.CompareTag("CabinAFrame")) return RampType.CabinAFrame;
            if (other.CompareTag("CliffJump")) return RampType.CliffJump;
            if (other.CompareTag("LogRamp")) return RampType.LogRamp;
            return RampType.None;
        }

        private void RemoveRampAt(int index)
        {
            _rampColliders.RemoveAt(index);
            _rampTypes.RemoveAt(index);
            _rampZones.RemoveAt(index);
        }

        /// <summary>
        /// The best ramp among the triggers still overlapped; after leaving the last one the type
        /// is remembered briefly so a jump released just past the lip still gets it.
        /// </summary>
        private void RefreshCurrentRamp()
        {
            RampType best = RampType.None;
            float bestExtra = 0f;

            for (int i = _rampColliders.Count - 1; i >= 0; i--)
            {
                Collider c = _rampColliders[i];

                // Chunk unloads destroy triggers without OnTriggerExit
                if (c == null || !c.enabled || !c.gameObject.activeInHierarchy)
                {
                    RemoveRampAt(i);
                    continue;
                }

                RampZone zone = _rampZones[i];

                // Takeoffs are judged by UpdateTakeoff; a zone's speed and heading limits hold button pops
                if (zone != null && (zone.Takeoff || !GatesPass(zone))) continue;

                float extra = zone != null ? zone.ExtraLaunchHeight : 0f;
                if (GetRampBonus(_rampTypes[i]) > GetRampBonus(best))
                {
                    best = _rampTypes[i];
                    bestExtra = extra;
                }
                else if (_rampTypes[i] == best && extra > bestExtra)
                {
                    bestExtra = extra;
                }
            }

            if (best != RampType.None)
            {
                _currentRamp = best;
                _currentExtraHeight = bestExtra;
                _rampMemoryUntil = Time.time + Constants.Launch.RampMemory;
            }
            else if (Time.time > _rampMemoryUntil)
            {
                _currentRamp = RampType.None;
                _currentExtraHeight = 0f;
            }
        }

        private void ClearRampState()
        {
            _rampColliders.Clear();
            _rampTypes.Clear();
            _rampZones.Clear();
            _currentRamp = RampType.None;
            _currentExtraHeight = 0f;
            _rampMemoryUntil = -1f;
        }

        /// <summary>
        /// Teleport, run start, recovery or a relocation: forget ramps, charge and airtime from before.
        /// </summary>
        private void HandleMotionReset()
        {
            ClearRampState();
            _isCharging = false;
            _hopReleaseAt = -1f;
            _chargeTime = 0f;
            _airTime = 0f;
            _lastGroundedTime = -999f;
            _lastLaunchRamp = RampType.None;
            Disarm();
            _takeoffZone = null;
            _takeoffMemory = null;
            _launchGrade = TakeoffGrade.None;
            LastTakeoff = TakeoffGrade.None;

            // Whatever air the rider was in is gone; the next touchdown is not that jump landing
            _wasGrounded = true;
        }
    }
}

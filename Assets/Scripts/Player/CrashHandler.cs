using UnityEngine;
using Shredsquatch.Audio;
using Shredsquatch.Audio.Synth;
using Shredsquatch.Core;
using Shredsquatch.Procedural;
using Shredsquatch.Terrain;
using Shredsquatch.Tracks;
using Shredsquatch.Tricks;

namespace Shredsquatch.Player
{
    /// <summary>
    /// Wipeouts (decision F): a short sliding tumble, a beat lying still, an automatic get-up, then
    /// riding again at Constants.Speed.CrashRestart and invincible for a moment with the body
    /// flashing. One clock, WipeoutTimeline, stepped here every frame, runs it all; nothing waits on
    /// a press. During the tumble the body slides down the slope on a path planned at the impact,
    /// steered to end on open snow (PlayerController.TryFindOpenSnow), and the sitzmark goes where it
    /// stops (OnSlideStopped). Obstacle crashes, knockdowns (boulders, traffic, lift chairs) and
    /// landing crashes all come through here. Below crash speed an obstacle is only a graze; a wall in
    /// a building or a park (LodgeWall) is judged by the speed into it alone, and so is a fence or the
    /// side of a rail (BounceFence), which bounces the rider off. A SoftWall never puts anybody down.
    /// </summary>
    public class CrashHandler : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private SnowboardPhysics _physics;

        private PlayerController _player;   // finds open snow for the slide's end, and puts the rider there if it fell short

        private readonly WipeoutTimeline _timeline = new WipeoutTimeline();
        private WipeoutCause _cause;
        private Vector3 _slideFrom;          // where the slide started (world; y unused)
        private Vector3 _slideTo;            // where it is planned to stop (world; y unused)
        private Vector3 _slideDirection;     // flat, unit: the way the body slid
        private bool _sliding;               // the planned slide is being followed
        private Vector3 _thickIce;           // a dunk: where the rider is set down again (world, at the feet)
        private float _slideSpeed;           // m/s asked of the physics this frame
        private float _getUpYawFrom;         // the root's heading as the get-up starts, eased to straight downhill
        private float _lastGrazeTime = -10f;
        private readonly AirMercy _mercy = new AirMercy();   // Easy: what a trick runs into is only a graze

        private const float GrazeCooldown = 0.75f;

        // The last solid whose side was touched, and whether it is a LodgeWall (looked up once, not every frame along it)
        private Collider _touched;
        private bool _touchedIsWall;
        private float _touchedLimit;            // the wall's own limit, km/h into it (LodgeWall.CrashKmh; 0: none)
        private bool _touchedIsBuilt;           // ground somebody built, not the mountain's snow, a wall or an obstacle
        private bool _touchedIsVehicle;         // what is ridden over a parked car or the like (a RoofDeck with a spring)

        // The last steep thing asked whether it is a SoftWall
        private Collider _steep;
        private bool _steepIsSoft;

        // The last fence touched, and when one was last heard
        private Collider _fence;
        private BounceFence _fenceMark;
        private RailGrindController _rails;             // knows whether a snow bike is ridden (OnBike)
        private float _fenceHeardAt = -10f;
        private const float FenceQuiet = 0.25f;         // seconds between two knocks on a fence that are heard

        // The face of built ground leant on last, and the way along it that was found open
        private Collider _builtFace;
        private int _builtWay = 1;
        private float _builtTime = -10f;
        private float _pressedAt = -10f;                // the last touch of an upright face
        private const float BuiltKept = 0.5f;           // seconds
        private const float MostAlong = 10f;            // a face longer than this has no end worth looking for (m)
        private const float AlongHeight = 1.1f, AlongRadius = 0.35f, PastFace = 3f;
        private static readonly RaycastHit[] s_along = new RaycastHit[16];
        private CharacterController _controller;

        // Falling into a crevasse: nothing to hit and nothing to land on, only the end of the run
        private bool InCrevasse => _physics != null && _physics.InCrevasse;

        /// <summary>Down in the snow: tumbling or lying still (WipeoutPhase Tumble or Settle).</summary>
        public bool IsInRagdoll => _timeline.Down;

        /// <summary>Getting back up (WipeoutPhase GetUp). The controls are still locked.</summary>
        public bool IsRecovering => _timeline.GettingUp;

        /// <summary>For WipeoutRules.InvincibleSeconds (1.5 s) after the controls come back: nothing knocks the rider down.</summary>
        public bool IsInvincible => _timeline.Invincible;

        /// <summary>Down or getting up: IsInRagdoll || IsRecovering.</summary>
        public bool IsDown => _timeline.Down || _timeline.GettingUp;

        /// <summary>
        /// True when a hit would put the rider down: not down, not getting up, not invincible, not in
        /// a crevasse. Traffic, plows, lift chairs and rockfall check this before playing a hit.
        /// </summary>
        public bool Vulnerable => !IsDown && !IsInvincible && !InCrevasse;

        /// <summary>Where the wipeout is: Tumble, Settle, GetUp, or None when riding.</summary>
        public WipeoutPhase Phase => _timeline.Phase;

        /// <summary>0-1 through the current phase; 0 when not down.</summary>
        public float PhaseProgress => _timeline.Progress;

        /// <summary>The current (or last) wipeout's tumble: which way the body turns, how far, for how long.</summary>
        public TumblePlan Tumble => _timeline.Tumble;

        /// <summary>What put the rider down last.</summary>
        public WipeoutCause LastCause => _cause;

        /// <summary>Metres a second the body slides over the snow during the tumble; 0 otherwise.</summary>
        public float SlideSpeed => _sliding ? _slideSpeed : 0f;

        /// <summary>Seconds since the controls came back while invincible (the body flashes); -1 otherwise.</summary>
        public float SinceControlsBack => _timeline.SinceControlsBack;

        /// <summary>The impact: the rider goes down.</summary>
        public event System.Action OnRagdollStart;

        /// <summary>No longer lying down: the get-up starts (also raised when a teleport ends a wipeout).</summary>
        public event System.Action OnRagdollEnd;

        /// <summary>The controls are back: riding again, invincible for a moment.</summary>
        public event System.Action OnRecoveryComplete;

        /// <summary>The rider is pushing on something upright right now, whatever it is (the watchdog's sign of being held).</summary>
        public bool OnFace => Time.time - _pressedAt < 0.2f;

        /// <summary>Brushed an obstacle below crash speed.</summary>
        public event System.Action OnGraze;

        /// <summary>The body came to rest: where it lies (world), and the slide's direction (world, flat). BoardTracks stamps the sitzmark here.</summary>
        public event System.Action<Vector3, Vector3> OnSlideStopped;

        /// <summary>The get-up starts (the same moment as OnRagdollEnd).</summary>
        public event System.Action OnGetUpStart;

        private void Awake()
        {
            if (_physics == null) _physics = GetComponent<SnowboardPhysics>();
            _player = GetComponent<PlayerController>();
            _controller = GetComponent<CharacterController>();
            _rails = GetComponent<RailGrindController>();
            CourseOrigin.Shifted += HandleShifted;
        }

        private void Start()
        {
            if (_player == null) _player = GetComponent<PlayerController>();   // it brings this one with it, before itself
            if (_physics != null)
            {
                _physics.OnCrash += HandleCrash;
                _physics.OnEdgeCatch += HandleEdgeCatch;
                _physics.OnMotionReset += HandleMotionReset;
                _physics.OnRelocated += HandleRelocated;
            }
        }

        private void OnDestroy()
        {
            CourseOrigin.Shifted -= HandleShifted;

            if (_physics != null)
            {
                _physics.OnCrash -= HandleCrash;
                _physics.OnEdgeCatch -= HandleEdgeCatch;
                _physics.OnMotionReset -= HandleMotionReset;
                _physics.OnRelocated -= HandleRelocated;
            }
        }

        // The world moved mid-wipeout: the slide's plan goes with it
        private void HandleShifted(Vector3 delta)
        {
            _slideFrom += delta;
            _slideTo += delta;
            _thickIce += delta;
        }

        private void Update()
        {
            if (_physics == null) return;
            if (InTrick) _mercy.InTrick(Time.time);
            if (_timeline.Phase == WipeoutPhase.None && !_timeline.Invincible) return;

            // Paused (or the run over): the wipeout waits where it is
            GameManager manager = GameManager.Instance;
            if (manager != null && manager.CurrentState != GameState.Playing)
            {
                if (SnowboardPhysics.JustCaught(manager)) FinishFall(Time.deltaTime);
                return;
            }

            // Down a crevasse the fall owns the body, and nobody gets up down there
            if (InCrevasse && IsDown) return;

            float dt = Time.deltaTime;
            WipeoutStep step = _timeline.Step(dt, _physics.IsGrounded);

            if (_timeline.Phase == WipeoutPhase.Tumble && _sliding) FollowSlide(dt);

            if ((step & WipeoutStep.SlideStopped) != 0) StopSliding();
            if ((step & WipeoutStep.GetUpStarted) != 0) StartGetUp();
            if (_timeline.GettingUp) TurnDownhill(_timeline.Progress);
            if ((step & WipeoutStep.ControlsBack) != 0) HandBackControls();
        }

        // Caught in the middle of it: the roll ends and the body stays down, one getting up gets up, and one still
        // flashing is seen. They are not moved, and no controls come back
        private void FinishFall(float dt)
        {
            if (InCrevasse || _timeline.Phase == WipeoutPhase.Settle) return;
            _timeline.Step(dt, _physics.IsGrounded);
            if (_timeline.GettingUp) TurnDownhill(_timeline.Progress);
        }

        // In the air for tricks, or on a box, a rail or a cable
        private bool InTrick => _physics.InTrickAir || _physics.CurrentGrindSurface != null;

        /// <summary>
        /// On Easy, something met in a trick or just after landing one is only a graze (AirMercy). Every hit
        /// asks this once, before anything else is made of it; in the air the rider is carried on past it.
        /// </summary>
        private bool GrazedInTrick(Vector3 point)
        {
            GameManager manager = GameManager.Instance;
            if (manager == null || !_mercy.Grazes(Difficulties.TricksCannotWreck(manager.CurrentDifficulty), InTrick, Time.time)) return false;
            _physics.GlancePast(Flat(transform.position - point));
            return true;
        }

        /// <summary>
        /// The velocity that keeps the body on the planned slide: where it should be after the next
        /// frame, from where it is now (position tracking absorbs a frame's lag and any nudge).
        /// </summary>
        private void FollowSlide(float dt)
        {
            float seconds = _timeline.Tumble.Seconds;
            float next = seconds > 0f ? Mathf.Clamp01((_timeline.PhaseTime + dt) / seconds) : 1f;
            Vector3 at = transform.position;
            RiderRelocation.SlideVelocity(_slideFrom.x, _slideFrom.z, _slideTo.x, _slideTo.z,
                WipeoutRules.SlideCovered(next), at.x, at.z, dt, out float vx, out float vz);

            var velocity = new Vector3(vx, 0f, vz);
            _slideSpeed = velocity.magnitude;
            _physics.SetWipeoutSlide(_slideSpeed > 1e-4f ? velocity / _slideSpeed : Vector3.zero, _slideSpeed);
        }

        private void StopSliding()
        {
            bool was = _sliding;
            _sliding = false;
            _slideSpeed = 0f;
            _physics.StopWipeoutSlide();
            if (was && _cause == WipeoutCause.Dunk)
            {
                // Out of the water: set down on the thick ice, under ThinIceWatcher's white. No body's mark there
                if (_player != null) _player.RelocateTo(_thickIce, 0f);
                return;
            }
            if (was) OnSlideStopped?.Invoke(transform.position, _slideDirection);
        }

        private void StartGetUp()
        {
            // The slide was steered onto open snow; if something stopped it short, get up on open snow
            // anyway (a rock, a trunk, a roof, a couloir wall, a traffic lane). The move is not a motion
            // reset, so the get-up carries on.
            if (_player != null) _player.StandOnOpenSnow();

            _getUpYawFrom = Mathf.DeltaAngle(0f, transform.eulerAngles.y);
            OnRagdollEnd?.Invoke();
            OnGetUpStart?.Invoke();
        }

        // Through the get-up the root turns from where it lay to straight down the fall line
        private void TurnDownhill(float progress)
        {
            float yaw = _getUpYawFrom * (1f - ProceduralAnimation.EaseInOutCubic(progress));
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        private void HandBackControls()
        {
            transform.rotation = Quaternion.identity;
            _physics.StopWipeoutSlide();
            _physics.MovementLocked = false;
            _physics.SetSpeedAfterRecovery(Constants.Speed.CrashRestart, transform.forward);
            OnRecoveryComplete?.Invoke();
        }

        /// <summary>
        /// Teleport, run start or recovery: a wipeout from before must not play out in the new
        /// place. Without this, restarting while down replayed the tumble at the start line and
        /// then snapped the new run to recovery speed. ResetMotion sees to MovementLocked and the slide.
        /// </summary>
        private void HandleMotionReset()
        {
            bool wasDown = _timeline.Down;
            _timeline.Clear();
            _sliding = false;
            _slideSpeed = 0f;
            _lastGrazeTime = -10f;
            _mercy.Clear();

            if (wasDown) OnRagdollEnd?.Invoke();
        }

        /// <summary>Riding on after standing still (the curling): nothing knocks the rider down for a moment, as after a wipeout.</summary>
        public void Shield() => _timeline.Shield();

        // Put down elsewhere mid-tumble (the held-up watchdog, the get-up's open snow): the body stays where it was put
        private void HandleRelocated()
        {
            _slideFrom = transform.position;
            _slideTo = _slideFrom;
        }

        public void HandleCollision(Collision collision, float currentSpeed)
        {
            if (collision == null || collision.contactCount == 0) return;
            ContactPoint contact = collision.GetContact(0);
            if (HitFence(collision.collider, contact.point, contact.normal)) return;
            if (HitSoftWall(collision.collider, contact.point, contact.normal)) return;
            if (HitWall(collision.collider, contact.point, contact.normal)) return;
            HandleObstacleHit(collision.gameObject, contact.point, contact.normal, currentSpeed);
        }

        /// <summary>
        /// A fence or the side of a rail (BounceFence): too hard into it is a wipeout, anything less bounces
        /// the rider off along it, and one met from above is clipped and crossed (BounceFenceRules). True when
        /// the thing was a fence, whatever came of it.
        /// </summary>
        private bool HitFence(Collider solid, Vector3 point, Vector3 normal)
        {
            if (_physics == null || solid == null) return false;
            if (solid != _fence)
            {
                _fence = solid;
                _fenceMark = solid.GetComponentInParent<BounceFence>();
            }
            if (_fenceMark == null) return false;
            if (IsDown || InCrevasse || _physics.CurrentGrindSurface != null) return true;

            Vector3 v = _physics.Velocity;
            Vector3 axis = solid.transform.forward;
            if (normal.y <= BounceFenceRules.TopUp)
            {
                _pressedAt = Time.time;
                if (!_physics.IsGrounded && RisesPast(solid, point, axis, v)) return true;
            }

            GameManager manager = GameManager.Instance;
            Difficulty difficulty = manager != null ? manager.CurrentDifficulty : Difficulty.Normal;
            Vector3 off = transform.position - solid.bounds.center;
            float speedKmh = _physics.CurrentSpeedKmh;
            bool bike = _rails != null && _rails.OnBike;
            bool bouncing = _physics.IsBouncing;        // the first touch has judged this one
            FenceMeeting met = BounceFenceRules.Meet(difficulty, Vulnerable && !bouncing, bike, v.x, v.z, speedKmh,
                normal.x, normal.y, normal.z, axis.x, axis.z, off.x, off.z);
            if (met.Hit == FenceHit.Wreck)
            {
                if (!GrazedInTrick(point))
                {
                    Vector3 push = Flat(normal).normalized;
                    Vector3 local = transform.InverseTransformDirection(push);
                    HearFence(point, 1f);
                    Begin(WipeoutCause.Obstacle, point, WipeoutRules.PlanKnockdown(speedKmh, local.x, local.z),
                        push, speedKmh, Vector3.zero, true);
                    return true;
                }
                v = _physics.Velocity;
                met = BounceFenceRules.Meet(difficulty, false, bike, v.x, v.z, speedKmh,
                    normal.x, normal.y, normal.z, axis.x, axis.z, off.x, off.z);
            }

            var away = new Vector3(met.AwayX, 0f, met.AwayZ);
            switch (met.Hit)
            {
                case FenceHit.Clip:
                    _physics.HopOver(away, BounceFenceRules.ClipRise, met.Push);
                    break;
                case FenceHit.Bounce:
                    if (!bouncing) _physics.BounceOff(away, met.Heading, met.Push);
                    else _physics.SlideAlongWall(away, Vector3.zero);
                    break;
                default:
                    _physics.SlideAlongWall(away, Vector3.zero);
                    return true;
            }

            HearFence(point, Mathf.Clamp(met.IntoKmh / WallRules.CrashKmh, 0.25f, 1f));
            bool firm = met.Hit == FenceHit.Clip || met.IntoKmh > WallRules.FreeKmh;
            if (!Vulnerable || !firm || Time.time - _lastGrazeTime < GrazeCooldown) return true;
            _lastGrazeTime = Time.time;
            TriggerPowderSpray(point);
            _physics.ApplyBoost((met.SpeedKmh - speedKmh) / 3.6f);
            OnGraze?.Invoke();
            return true;
        }

        // A hop that touched the fence's side on the way up, and will be over its top in a moment
        private bool RisesPast(Collider solid, Vector3 point, Vector3 axis, Vector3 velocity)
        {
            var box = solid as BoxCollider;
            if (box == null) return false;
            Transform t = box.transform;
            float top = t.TransformPoint(new Vector3(0f, box.size.y * 0.5f, t.InverseTransformPoint(point).z)).y;

            // The fence falls away down the slope as the rider goes along it
            float plan = axis.x * axis.x + axis.z * axis.z;
            float along = plan > 1e-6f ? (velocity.x * axis.x + velocity.z * axis.z) / plan : 0f;
            return BounceFenceRules.RisesPast(top - transform.position.y, velocity.y - along * axis.y, _physics.Gravity);
        }

        // The knock, where it was: once, however long the touch goes on
        private void HearFence(Vector3 point, float volume)
        {
            if (Time.time - _fenceHeardAt < FenceQuiet) return;
            _fenceHeardAt = Time.time;
            switch (_fenceMark.Material)
            {
                case FenceMaterial.Metal:
                    ToyAudio.PlayAt(ToyCue.SignClang, point, volume);
                    break;
                case FenceMaterial.Wood:
                    ToyAudio.PlayAt(ToyCue.SignKnock, point, volume);
                    break;
                default:
                    if (AudioManager.Instance != null) AudioManager.Instance.Play(SoundId.LandSoft, volume);
                    break;
            }
        }

        /// <summary>
        /// A SoftWall (a tunnel's side or its vault): the rider runs along it, on the snow and in the air, at no cost. True
        /// when the thing was one. Its flatter parts are only ground.
        /// </summary>
        private bool HitSoftWall(Collider solid, Vector3 point, Vector3 normal)
        {
            if (_physics == null || solid == null || normal.y >= WallRules.SoftUp) return false;
            if (solid != _steep)
            {
                _steep = solid;
                _steepIsSoft = SoftWall.Is(solid);
            }
            if (!_steepIsSoft) return false;
            if (Mathf.Abs(normal.y) <= WallRules.FaceUp) _pressedAt = Time.time;
            if (!IsDown && !InCrevasse && _physics.CurrentGrindSurface == null)
            {
                // Square into a side it is down the mountain, wherever along a wall of hundreds of metres that is
                _physics.SlideAlongSoftWall(normal, Mathf.Abs(normal.x) > 0.3f ? Vector3.forward : Flat(point - solid.bounds.center));
            }
            return true;
        }

        /// <summary>
        /// A LodgeWall is judged by the speed into it, not along it (WallRules): over 40 km/h into it (or the
        /// wall's own limit, LodgeWall.CrashKmh) is a wipeout, else the rider slides along, losing a little speed from 20 up and none below. True when
        /// the thing was a LodgeWall, whatever came of it: its top is only something to stand on, and the
        /// obstacle rule never sees it.
        /// </summary>
        private bool HitWall(Collider solid, Vector3 point, Vector3 normal)
        {
            if (_physics == null || solid == null) return false;

            // Ground underfoot: nothing to look up (a tagged top still is, or landing on a ledge would be a crash)
            bool face = WallRules.IsFace(normal.y, point.y - transform.position.y, _controller != null ? _controller.stepOffset : 0f);
            if (!face && !IsObstacle(solid.gameObject)) return false;
            if (face) _pressedAt = Time.time;

            if (solid != _touched)
            {
                _touched = solid;
                LodgeWall wall = solid.GetComponentInParent<LodgeWall>();
                _touchedIsWall = wall != null;
                _touchedLimit = _touchedIsWall ? wall.CrashKmh : 0f;
                _touchedIsBuilt = !_touchedIsWall && solid.gameObject.layer == ParkFeatureBuilder.GroundLayer
                    && solid.CompareTag("Untagged") && !IsObstacle(solid.gameObject)
                    && solid.attachedRigidbody == null && solid.GetComponent<TerrainChunk>() == null
                    && !IsGrindLine(solid);
                RoofDeck deck = _touchedIsBuilt ? RoofDeck.Of(solid) : null;
                _touchedIsVehicle = deck != null && deck.Bounce > 0f;
            }
            if (!_touchedIsWall)
            {
                if (!face || !_touchedIsBuilt) return false;
                if (HitsVehicle(solid, normal)) Impact(point, _physics.CurrentSpeed);
                else HitBuiltFace(solid, point, normal);
                return true;
            }
            if (!face || IsDown || InCrevasse) return true;

            Vector3 v = _physics.Velocity;
            float intoKmh = WallRules.Into(v.x, v.z, normal.x, normal.z) * 3.6f;
            float speedKmh = _physics.CurrentSpeedKmh;

            if (Vulnerable && WallRules.Crashes(intoKmh, WallRules.Limit(_physics.Ride.WallCrashKmh, _touchedLimit)) && !GrazedInTrick(point))
            {
                Vector3 push = Flat(normal).normalized;
                Vector3 local = transform.InverseTransformDirection(push);
                Begin(WipeoutCause.Obstacle, point, WipeoutRules.PlanKnockdown(speedKmh, local.x, local.z),
                    push, speedKmh, Vector3.zero, true);
                return true;
            }

            _physics.SlideAlongWall(normal, Flat(point - solid.bounds.center));

            // Flashing after a fall costs nothing; a firm knock costs once, not every frame it lasts
            if (!Vulnerable || intoKmh <= WallRules.FreeKmh || Time.time - _lastGrazeTime < GrazeCooldown) return true;
            _lastGrazeTime = Time.time;
            TriggerPowderSpray(point);
            _physics.ApplyBoost((WallRules.SpeedAfter(speedKmh, intoKmh) - speedKmh) / 3.6f);
            OnGraze?.Invoke();
            return true;
        }

        /// <summary>
        /// The upright face of something built to be ridden on (a terrace, a kerb, the side or back of a deck
        /// or a kicker, a lift's pad): never a wipeout, but the board cannot climb it either, and stood
        /// against it for ever. Its nose turns along the open way (SnowboardPhysics.SlideAlongFace) and a firm
        /// knock costs what a wall's does. Only a rider on the ground, and not one riding the thing itself.
        /// </summary>
        private void HitBuiltFace(Collider solid, Vector3 point, Vector3 normal)
        {
            if (!_physics.IsGrounded || _physics.MovementLocked || IsDown || InCrevasse) return;
            if (solid == _physics.GroundCollider || _physics.CurrentGrindSurface != null) return;

            Vector3 n = Flat(normal).normalized;
            if (n == Vector3.zero) return;

            // The way is looked for when the board first meets the face, and kept while it leans on it
            if (solid != _builtFace || Time.time - _builtTime > BuiltKept)
            {
                var along = new Vector3(-n.z, 0f, n.x);
                _builtFace = solid;
                float end = EndOf(solid, point, along), otherEnd = EndOf(solid, point, -along);
                _builtWay = WallRules.OpenWay(Mathf.DeltaAngle(0f, transform.eulerAngles.y), n.x, n.z,
                    end, FreeAlong(along, n, end), otherEnd, FreeAlong(-along, n, otherEnd));
            }
            _builtTime = Time.time;

            Vector3 v = _physics.Velocity;
            float intoKmh = WallRules.Into(v.x, v.z, n.x, n.z) * 3.6f;
            float speedKmh = _physics.CurrentSpeedKmh;
            _physics.SlideAlongFace(n, _builtWay);

            if (!Vulnerable || intoKmh <= WallRules.FreeKmh || Time.time - _lastGrazeTime < GrazeCooldown) return;
            _lastGrazeTime = Time.time;
            TriggerPowderSpray(point);
            _physics.ApplyBoost((WallRules.SpeedAfter(speedKmh, intoKmh) - speedKmh) / 3.6f);
            OnGraze?.Invoke();
        }

        // What is ridden over a parked car or a dumpster (RoofDeck with a spring) reaches down its sides to the
        // solid body, and a board getting over a step meets it first: straight into it is a hit like the body's
        private bool HitsVehicle(Collider solid, Vector3 normal)
        {
            if (!_touchedIsVehicle || IsDown || InCrevasse || !Vulnerable) return false;
            if (WallRules.IsRidableTop(normal.y) || solid == _physics.GroundCollider) return false;
            return KmhInto(normal) > Constants.Speed.CrashThreshold;
        }

        // The rider's speed across the ground straight at what a contact's normal points away from
        private float KmhInto(Vector3 normal)
        {
            if (_physics == null) return 0f;
            Vector3 v = _physics.Velocity;
            return WallRules.Into(v.x, v.z, normal.x, normal.z) * 3.6f;
        }

        // A ledge or a rail: solid only for a rider who is getting onto it (GrindLineGate)
        private static bool IsGrindLine(Collider solid)
        {
            GrindSurface surface = solid.GetComponentInParent<GrindSurface>();
            return surface != null && surface.IsLine;
        }

        // How far a face's collider reaches from point along a direction across the ground
        private static float EndOf(Collider solid, Vector3 point, Vector3 along)
        {
            Bounds b = solid.bounds;
            float end = Vector3.Dot(b.center - point, along) + Mathf.Abs(along.x) * b.extents.x + Mathf.Abs(along.z) * b.extents.z;
            return Mathf.Clamp(end, 0f, MostAlong);
        }

        // How far the rider could go along it before another upright thing. A face that ends against one, so
        // that there is no way on past it (a terrace beside its shop), counts as shut at its end
        private float FreeAlong(Vector3 along, Vector3 normal, float end)
        {
            float round = end + WallRules.BodyRoom;
            Vector3 body = transform.position + Vector3.up * AlongHeight;
            float free = UprightAt(body, along, MostAlong + 2f * WallRules.BodyRoom);
            if (free < round || end >= MostAlong) return free;
            return UprightAt(body + along * round, -normal, PastFace) < PastFace ? end : free;
        }

        // The nearest upright thing from a point in a direction, or reach when there is none
        private float UprightAt(Vector3 from, Vector3 way, float reach)
        {
            int count = Physics.SphereCastNonAlloc(from, AlongRadius, way, s_along, reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float nearest = reach;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = s_along[i];
                if (hit.collider == null || hit.distance <= 0f || hit.normal.y > WallRules.FaceUp) continue;
                if (hit.collider.transform.IsChildOf(transform)) continue;
                nearest = Mathf.Min(nearest, hit.distance);
            }
            return nearest;
        }

        /// <summary>
        /// The same with the contact's normal known: the top of something built (RidableTop: a shop, a car,
        /// a lift's station) is a surface to land on, never a hit. A rock's or a tree's is one all the same.
        /// </summary>
        public void HandleObstacleHit(GameObject obstacle, Vector3 contactPoint, Vector3 normal, float currentSpeed)
        {
            if (normal.y > WallRules.Upright && obstacle != null && obstacle.GetComponentInParent<RidableTop>() != null)
            {
                // Lower on the rim they slip down past it, unless they are riding straight at it
                if (WallRules.IsRidableTop(normal.y) || KmhInto(normal) <= Constants.Speed.CrashThreshold) return;
            }
            HandleObstacleHit(obstacle, contactPoint, currentSpeed);
        }

        /// <summary>
        /// Shared obstacle-impact logic for rigidbody collisions and CharacterController hits: at
        /// crash speed a wipeout, thrown back off what was hit; below it a graze that slides past it.
        /// </summary>
        public void HandleObstacleHit(GameObject obstacle, Vector3 contactPoint, float currentSpeed)
        {
            if (_physics == null || obstacle == null || !IsObstacle(obstacle)) return;
            Impact(contactPoint, currentSpeed);
        }

        private void Impact(Vector3 contactPoint, float currentSpeed)
        {
            if (!Vulnerable)
            {
                // Still flashing from the last fall: nothing to pay, but no standing against a tree either
                if (!IsInRagdoll && !IsRecovering) _physics.SwingPast(Flat(transform.position - contactPoint));
                return;
            }

            float speedKmh = currentSpeed * 3.6f;
            bool grazed = GrazedInTrick(contactPoint);

            if (speedKmh > Constants.Speed.CrashThreshold && !grazed)
            {
                // Thrown off what was hit: from in front, over backwards; from the side, rolled away from it
                Vector3 push = Flat(transform.position - contactPoint);
                Vector3 local = transform.InverseTransformDirection(push);
                Begin(WipeoutCause.Obstacle, contactPoint, WipeoutRules.PlanKnockdown(speedKmh, local.x, local.z),
                    push, speedKmh, Vector3.zero, true);
            }
            else
            {
                // Pushing on it: the nose swings round to its open side, every frame they touch (TreeBump)
                _physics.SwingPast(Flat(transform.position - contactPoint));

                // Powder spray, minor slow (rate-limited: controller hits repeat every frame)
                if (Time.time - _lastGrazeTime < GrazeCooldown) return;
                _lastGrazeTime = Time.time;

                TriggerPowderSpray(contactPoint);
                _physics.ApplyBoost((TreeBump.SpeedAfter(speedKmh, _physics.Ride.BumpCostKmh) - speedKmh) / 3.6f);
                RunStats run = GameManager.Instance != null ? GameManager.Instance.LiveRun : null;
                if (run != null) run.NearMisses++;
                OnGraze?.Invoke();
            }
        }

        /// <summary>
        /// Wipe the rider out from something that never touches the CharacterController (an
        /// Avalanche boulder, a rock from the couloir's walls), thrown away from the impact.
        /// Returns false if they were already down, still invincible or in a crevasse.
        /// </summary>
        public bool Knockdown(Vector3 impactPoint, float impactSpeedKmh)
        {
            return Knockdown(impactPoint, impactSpeedKmh, Flat(transform.position - impactPoint));
        }

        /// <summary>
        /// Knock the rider down, thrown along push (world, any length; y ignored). impactSpeedKmh
        /// is floored at 50. False when it only grazed (Easy, in a trick: AirMercy), and (with nothing
        /// happening) when not Vulnerable.
        /// </summary>
        public bool Knockdown(Vector3 impactPoint, float impactSpeedKmh, Vector3 push)
        {
            if (_physics == null || !Vulnerable) return false;

            // On Easy a car, a rock or a lift chair met in a trick only brushes the rider
            if (GrazedInTrick(impactPoint))
            {
                if (Time.time - _lastGrazeTime < GrazeCooldown) return false;
                _lastGrazeTime = Time.time;
                TriggerPowderSpray(impactPoint);
                _physics.ApplyBoost((TreeBump.SpeedAfter(_physics.CurrentSpeedKmh, _physics.Ride.BumpCostKmh) - _physics.CurrentSpeedKmh) / 3.6f);
                OnGraze?.Invoke();
                return false;
            }

            float kmh = Mathf.Max(float.IsNaN(impactSpeedKmh) ? 0f : impactSpeedKmh, Constants.Speed.CrashThreshold);
            float tumbleKmh = Mathf.Max(kmh, _physics.CurrentSpeedKmh);
            push = Flat(push);
            Vector3 local = transform.InverseTransformDirection(push);
            Begin(WipeoutCause.Knockdown, impactPoint, WipeoutRules.PlanKnockdown(tumbleKmh, local.x, local.z),
                push, kmh, Vector3.zero, true);
            return true;
        }

        /// <summary>
        /// Through thin ice (ThinIceWatcher): the rider drops into the water where they are, bobs, and is set
        /// down again on their knees at thickIce (world, at the feet), to get up and ride on as after any
        /// wipeout. False, with nothing happening, when not Vulnerable.
        /// </summary>
        public bool Dunk(Vector3 thickIce)
        {
            if (_physics == null || !Vulnerable) return false;

            _thickIce = thickIce;
            Begin(WipeoutCause.Dunk, transform.position, WipeoutRules.PlanDunk(), Vector3.zero, _physics.CurrentSpeedKmh, Vector3.zero, true);
            return true;
        }

        /// <summary>
        /// The rider's board (or bike) went over something slippery lying at point: down on the seat and round
        /// flat while sliding on, a proper wipeout but the shortest. False, with nothing happening, when not
        /// Vulnerable, in the air, on a rail or slower than a crawl.
        /// </summary>
        public bool Slip(Vector3 point)
        {
            if (_physics == null || !Vulnerable || !_physics.IsGrounded || _physics.CurrentGrindSurface != null) return false;
            float kmh = _physics.CurrentSpeedKmh;
            if (!WipeoutRules.Slips(kmh)) return false;

            // Round to the side they were leaning to
            Begin(WipeoutCause.Slip, point, WipeoutRules.PlanSlip(kmh, _physics.LeanAngle >= 0f ? 1 : -1),
                Vector3.zero, kmh, Vector3.zero, true);
            return true;
        }

        /// <summary>
        /// The rider brushed somebody who gives way (a skater): the board swings past them and loses costKmh, but
        /// never drops below keepKmh for it. No wipeout. False, and nothing paid, when not Vulnerable or just after
        /// the last graze.
        /// </summary>
        public bool Bump(Vector3 point, float costKmh, float keepKmh)
        {
            if (_physics == null || !Vulnerable || Time.time - _lastGrazeTime < GrazeCooldown) return false;

            _lastGrazeTime = Time.time;
            float kmh = _physics.CurrentSpeedKmh;
            _physics.SwingPast(Flat(transform.position - point));
            TriggerPowderSpray(point);
            _physics.ApplyBoost((Mathf.Max(kmh - costKmh, Mathf.Min(kmh, keepKmh)) - kmh) / 3.6f);
            OnGraze?.Invoke();
            return true;
        }

        /// <summary>
        /// A landing too far off: the rider tumbles by the larger error (tilt + forward, yaw +
        /// clockwise from above) and slides on the way they were going. travel: the way the rider was
        /// moving on touchdown (world). False when not Vulnerable: score it as sketchy then.
        /// </summary>
        public bool LandingCrash(Vector3 travel, float yawErrorDeg, float tiltErrorDeg)
        {
            if (_physics == null || !Vulnerable) return false;

            float kmh = Mathf.Max(_physics.CurrentSpeedKmh, Constants.Speed.CrashThreshold);
            Begin(WipeoutCause.Landing, transform.position, WipeoutRules.PlanLanding(kmh, yawErrorDeg, tiltErrorDeg),
                Vector3.zero, kmh, travel, true);
            return true;
        }

        private static bool IsObstacle(GameObject obj)
        {
            if (obj.CompareTag("Tree") || obj.CompareTag("Rock")) return true;

            // Colliders are sometimes on a child of the tagged prefab root
            Transform parent = obj.transform.parent;
            return parent != null && (parent.CompareTag("Tree") || parent.CompareTag("Rock"));
        }

        // Someone else stopped the board (SnowboardPhysics.TriggerCrash): wipe out at the speed it had
        private void HandleCrash()
        {
            if (!Vulnerable) return;   // our own TriggerCrash: already down

            float kmh = _physics.LastSpeedKmh > 0f ? _physics.LastSpeedKmh : Constants.Speed.CrashThreshold;
            Begin(WipeoutCause.Obstacle, transform.position, WipeoutRules.PlanTumble(Mathf.Max(kmh, Constants.Speed.CrashThreshold), 0, 1),
                Vector3.zero, kmh, Vector3.zero, false);
        }

        // The edge caught (never raised in play today): slammed onto the side of the lean
        private void HandleEdgeCatch()
        {
            if (!Vulnerable) return;

            float kmh = _physics.CurrentSpeedKmh;
            int side = _physics.LeanAngle >= 0f ? 1 : -1;
            Begin(WipeoutCause.EdgeCatch, transform.position, WipeoutRules.PlanTumble(kmh, side, 1),
                Vector3.zero, kmh, Vector3.zero, true);
        }

        /// <summary>
        /// Every wipeout starts here: the clock, the locked controls, the run's no-crash streak, the
        /// board stopped and the body's slide planned. stopBoard is false when the board has already
        /// been stopped by someone else's TriggerCrash.
        /// </summary>
        private void Begin(WipeoutCause cause, Vector3 contact, TumblePlan plan, Vector3 push, float impactKmh,
            Vector3 travelOverride, bool stopBoard)
        {
            if (IsDown) return;

            float riderKmh = stopBoard ? _physics.CurrentSpeedKmh : impactKmh;
            Vector3 travel = Flat(travelOverride).normalized;
            if (travel.sqrMagnitude < 0.5f) travel = Flat(_physics.Velocity).normalized;
            if (travel.sqrMagnitude < 0.5f) travel = Flat(transform.forward).normalized;
            if (travel.sqrMagnitude < 0.5f) travel = Vector3.forward;

            _cause = cause;
            // Every wipeout comes through here: this is where the old button sequence cuts them all short
            _timeline.Begin(SecretCode.On ? WipeoutRules.Hasten(plan, WipeoutRules.HastenedShare) : plan);
            _physics.MovementLocked = true;

            // Every wipeout comes through here, so this is where the run's no-crash streak is broken
            GameManager.Instance?.RecordWipeout();
            OnRagdollStart?.Invoke();

            WipeoutRules.SlideStart(cause, travel.x, travel.z, riderKmh, push.x, push.z, impactKmh, out float vx, out float vz);
            PlanSlide(vx, vz, _timeline.Tumble.Seconds, travel);

            var start = new Vector3(vx, 0f, vz);
            _slideSpeed = start.magnitude;
            Vector3 direction = _slideSpeed > 1e-4f ? start / _slideSpeed : Vector3.zero;
            if (stopBoard)
            {
                // Stops the board and raises OnCrash (the combo ends, a grind lets go); HandleCrash sees us down
                _physics.TriggerCrash(contact, riderKmh / 3.6f, direction, _slideSpeed);
            }
            else
            {
                _physics.SetWipeoutSlide(direction, _slideSpeed);
            }

            ThrowSnow(contact, _slideDirection * (_slideSpeed * 0.7f),
                SnowDustRules.CrashPuffs(riderKmh, SnowDust.Instance != null && SnowDust.Instance.IsLight), 1.3f);
        }

        /// <summary>
        /// Where the slide stops, chosen before it starts: its natural end, or the nearest open snow
        /// to it when the natural end is not open and that is within reach (RiderRelocation.CanSteer),
        /// so the body never snaps at the end. A dunk goes nowhere but into its hole.
        /// </summary>
        private void PlanSlide(float vx, float vz, float seconds, Vector3 travel)
        {
            Vector3 at = transform.position;
            float speed = Mathf.Sqrt(vx * vx + vz * vz);
            float length = WipeoutRules.SlideLength(speed, seconds);
            Vector3 direction = speed > 1e-4f ? new Vector3(vx / speed, 0f, vz / speed) : Vector3.zero;
            Vector3 natural = at + direction * length;

            _slideFrom = at;
            _slideTo = natural;
            if (_cause != WipeoutCause.Dunk && _player != null && _player.TryFindOpenSnow(natural, out Vector3 feet))
            {
                Vector3 d = feet - at;
                if (RiderRelocation.CanSteer(length, d.x, d.z)) _slideTo = feet;
            }

            Vector3 way = Flat(_slideTo - _slideFrom);
            _slideDirection = way.sqrMagnitude > 1e-4f ? way.normalized : travel;
            _sliding = true;
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        private void TriggerPowderSpray(Vector3 position)
        {
            Vector3 velocity = _physics != null ? _physics.Velocity : Vector3.zero;
            ThrowSnow(position, velocity * 0.6f, SnowDustRules.GrazePuffs, 0.8f);

            // Trigger near-miss feedback (screen shake + haptics)
            if (GameFeedback.Instance != null)
            {
                GameFeedback.Instance.TriggerNearMiss();
            }
        }

        // Snow shaken loose or thrown up where the rider hit: a ring of dust, each puff opening to size
        // metres. None on bare ice, on a floor or where there is no snow
        private static void ThrowSnow(Vector3 at, Vector3 push, int count, float size)
        {
            SnowDust dust = SnowDust.Instance;
            if (dust == null || !(SnowDustRules.SurfaceShare(SnowDust.SurfaceAt(at)) > 0f)) return;
            dust.Puff(at, push, count, size, 3f);
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (_physics != null) HandleCollision(collision, _physics.CurrentSpeed);
        }

        // The rider moves with a CharacterController, which reports contacts here
        // rather than through OnCollisionEnter.
        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (_physics == null || hit.gameObject == null) return;
            if (HitFence(hit.collider, hit.point, hit.normal)) return;
            if (HitSoftWall(hit.collider, hit.point, hit.normal)) return;
            if (HitWall(hit.collider, hit.point, hit.normal)) return;
            HandleObstacleHit(hit.gameObject, hit.point, hit.normal, _physics.CurrentSpeed);
        }
    }
}

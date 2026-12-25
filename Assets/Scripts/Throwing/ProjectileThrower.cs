using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Art;
using Shredsquatch.Audio;
using Shredsquatch.Core;
using Shredsquatch.Npc;
using Shredsquatch.Player;
using Shredsquatch.Procedural;
using Shredsquatch.Props;
using Shredsquatch.Sasquatch;
using Shredsquatch.Terrain;
using Shredsquatch.Toys;
using Shredsquatch.Wildlife;
using Shredsquatch.Yukigassen;

namespace Shredsquatch.Throwing
{
    /// <summary>
    /// The rider's throwing arm: snowballs, or plastic pellets in the toy soldier's colour (bananas,
    /// which go as snowballs do, from any of them while SecretCode is on). Throw
    /// lobs one, holding aim narrows the view and steadies the throw, and the crosshair key shows
    /// or hides the crosshair. Targets react through IShotTarget; the Sasquatch is dazed by
    /// SasquatchAI.Stun.
    ///
    /// How hard a snowball goes comes from how long and how far the throw is pulled
    /// (PlayerInput.ThrowStrength, ThrowCharge): a quick tap is a short toss, a full pull held a long
    /// throw, and the arm is drawn back while it charges. Pellets go as the button goes down and while
    /// it is held, as hard as RT is pulled (PlayerInput.PelletStrength).
    ///
    /// A quick throw (aim not held) goes along the way the rider travels across the snow and comes
    /// down on it as far ahead as it is thrown hard, further the faster the rider goes
    /// (QuickAim.SnowballMark); when the rider has turned the view well away from that line (60
    /// degrees or more, to look back at the Sasquatch) it goes the way the view looks. A small cone
    /// along that line steers it onto the Sasquatch, a rider, an animal or a prop near the line, if
    /// the throw is hard enough to reach it (QuickAim.Reach) and the rider can see it; one further off
    /// than that is thrown towards, and the ball falls short of it.
    /// An aimed throw goes where the middle of the screen points: onto the first thing along the
    /// view within 160 m, or straight along the aim line when the view meets nothing it can reach.
    /// Either way a throw at the Sasquatch, a rider or a running animal leads it (along the snow's
    /// rises and dips under it: Ballistics.LeadOverSnow), and every throw keeps 40% of the rider's
    /// own motion so one thrown back up the slope still flies.
    ///
    /// The button's throw leaves in LateUpdate, once the rider and the view are placed for the
    /// frame, so it goes by this frame's spin, look and hand. Throws are moved by hand each frame
    /// and swept with a sphere cast; they live in a fixed pool, as do the puffs and ticks they leave
    /// where they land, so nothing is allocated while riding.
    /// </summary>
    [DefaultExecutionOrder(30)]   // Update after the input (-100) and the look (20); LateUpdate after RiderAnimator (0) and the camera (20) have placed the rider and the view
    public class ProjectileThrower : MonoBehaviour
    {
        private const string LitShader = "Universal Render Pipeline/Lit";

        // What the throws look like in flight
        private const float SnowballViewScale = 1.15f;  // the art's 0.1 m ball drawn at the 0.12 m it hits with
        private const float PelletViewScale = 1.4f;     // a touch larger than life so it reads in flight
        private const float GrowSeconds = 0.06f;        // it leaves the hand a little smaller and swells to size
        private const float SnowballSpin = 540f;        // degrees per second a snowball tumbles

        // What they leave where they land
        private const int SplatCount = 10;
        private const float SnowSplatSeconds = 0.5f;
        private const float TickSplatSeconds = 0.22f;
        private const float SnowSplatSize = 1.15f;
        private const float TickSplatSize = 1.1f;
        private const float BananaWobble = 0.12f;       // how far its tumble leans from straight over its ends
        private const float PeelMinUp = 0.5f;           // snow steeper than 60 degrees keeps no peel
        private const float PeelVolume = 0.6f;          // on snow it is a flop beside its splat on anything hard

        // The Sasquatch's trigger is far wider than its fur: a burst on it is drawn on the fur
        private const float FurDepth = 0.8f;
        private const float FurLow = 0.4f;
        private const float FurHigh = 3.2f;

        private const float AimedKickShare = 0.6f;
        private const float PartLookupSeconds = 1f;

        // The cone assist looks at hit volumes on Default (every shot target's trigger is there) in a
        // box round the cone, keeps the best MaxCandidates, and looks at the Sasquatch directly
        private const int TargetLayers = 1 << 0;
        private const int MaxCandidates = 16;
        private const float ConeBoxSlack = 1f;          // metres round the cone's box
        private const float SasquatchAimHeight = 1.8f;  // its chest: inside the fur that is drawn (FurLow to FurHigh)
        private const float SasquatchLookupSeconds = 1f;
        private const float JustHitSeconds = 2f;        // a target a throw of ours landed on this recently is taken last
        private const int StruckMemory = 4;

        private static readonly Color SnowWhite = new Color(0.94f, 0.97f, 1f);
        private static readonly Color BananaYellow = new Color(1f, 0.82f, 0.2f);
        private const int BananaLook = 100;             // of _look: no toy colour's number

        /// <summary>One throw in the air.</summary>
        private struct Shot
        {
            public bool Live;
            public AmmoKind Ammo;
            public Vector3 Position;
            public Vector3 Velocity;
            public float Gravity;
            public float Radius;
            public float Age;
            public float Lifetime;
            public Vector3 Shooter;
            public Color Tint;
            public Vector3 SpinAxis;
        }

        /// <summary>One puff of powder or plastic tick where a throw landed.</summary>
        private struct Splat
        {
            public bool Live;
            public float Age;
            public float Duration;
            public float Size;
        }

        /// <summary>Where a throw came from: a script (ThrowAt), the button without aim, or the button while aiming.</summary>
        public enum ThrowKind { Scripted, Quick, Aimed }

        /// <summary>What the last throw that left the hand did: for the tests, and for looking into a throw.</summary>
        public struct ThrowRecord
        {
            public int Frame;           // Time.frameCount when it left (0: none yet)
            public ThrowKind Kind;
            public Vector3 Origin;      // where it left from
            public Vector3 Velocity;    // as launched, world m/s, the carry and any wobble included
            public Vector3 Carry;       // the share of the rider's own motion it kept
            public Vector3 Target;      // the mark on the snow, the target's point, or the aim point
            public Vector3 Heading;     // its line across the ground, unit (the quick line, or the aim's)
            public Vector3 Travel;      // the rider's travel across the ground then, unit
            public Vector3 Aim;         // the aim ray's direction then (aimed throws; zero otherwise)
            public float LookYaw;       // FirstPersonCamera.LookYaw then
            public bool LookedAway;     // a quick throw that went the look's way
            public bool Assisted;       // the cone steered it onto a target
            public bool Steered;        // the cone found a target past its reach: thrown towards it (Picked), to land at its own mark
            public bool Along;          // launched straight along the aim line (nothing in reach to solve onto)
            public Object Picked;       // what the cone or the aim found (null: the snow, the sky)
            public float Strength;      // 0-1: how hard it was thrown (PlayerInput.ThrowStrength or PelletStrength; 1 for ThrowAt)
            public float Speed;         // its own launch speed, m/s, before the carry
        }

        /// <summary>The last throw that left the hand (default before the first). Read-only: a copy.</summary>
        public ThrowRecord LastThrow { get; private set; }

        /// <summary>The rider's thrower, for the HUD's crosshair.</summary>
        public static ProjectileThrower Local { get; private set; }

        /// <summary>How many times as wide as it is the cone that helps a quick throw onto a target is: 1, but in a snow gauntlet (its director sets it).</summary>
        public float ConeWide { get; set; } = 1f;

        /// <summary>True while aim is held.</summary>
        public bool IsAiming { get; private set; }

        /// <summary>True while the crosshair is switched on, whether or not the rider is aiming.</summary>
        public bool CrosshairOn { get; private set; }

        /// <summary>True when the HUD draws the crosshair: switched on, or aiming.</summary>
        public bool ShowCrosshair => CrosshairOn || IsAiming;

        /// <summary>How far the next throw has reloaded: 0 just thrown, 1 ready.</summary>
        public float ReadyFraction => _trigger.ReadyFraction;

        /// <summary>True when the rider's skin shoots plastic pellets instead of throwing snowballs.</summary>
        public bool UsesPellets { get; private set; }

        /// <summary>The colour of the ammunition: white snowballs, or pellets in the rider's toy colour.</summary>
        public Color AmmoColor { get; private set; } = SnowWhite;

        private readonly Shot[] _shots = new Shot[ThrowTuning.PoolSize];
        private readonly Transform[] _shotViews = new Transform[ThrowTuning.PoolSize];
        private readonly Splat[] _splats = new Splat[SplatCount];
        private readonly Transform[] _splatViews = new Transform[SplatCount];
        private readonly RaycastHit[] _sweepHits = new RaycastHit[16];
        private readonly RaycastHit[] _aimHits = new RaycastHit[32];
        private readonly ThrowTrigger _trigger =
            new ThrowTrigger(ThrowTuning.SnowballInterval, false, ThrowTuning.PressBuffer);

        private int _mask = ~0;

        // The snow a led throw follows a running target over
        private Ballistics.SnowHeight _snowHeight;

        // The rider's parts, found once and looked for again while any is missing
        private Transform _root;
        private PlayerInput _input;
        private FirstPersonCamera _view;
        private RiderAnimator _rider;
        private SnowboardPhysics _physics;
        private CrashHandler _crash;
        private CrevasseWatcher _crevasse;
        private float _nextPartLookup;
        private GameManager _game;

        // The art the pooled views wear: rebuilt when the outfit or its colour changes
        private Transform _pool;
        private int _look = -1;
        private bool _lookDirty = true;
        private bool _bananas;      // thrown the way snowballs are, whatever the outfit throws by itself
        private bool _rifle;        // the outfit fires a rifle, whatever comes out of it
        private string _shotKey;
        private string _splatKey;
        private ArtColor _plastic;
        private int _nextSplat;

        // The arm drawn back: aiming, or a snowball being charged (RiderAnimator.SetAiming)
        private bool _armBack;

        // The click that starts or resumes a run is not a throw, nor is a button still held from it
        // (nor its coming up, which is what lets a snowball go)
        private bool _needRelease = true;
        private int _armFrame = -1;

        private bool _buildFailed;
        private bool _strikeFailed;

        // The frame the physics scene was last brought up to date for a query
        private int _syncedFrame = -1;

        // The button's throw: due in Update, thrown in LateUpdate
        private bool _throwDue;
        private float _pressStrength = 1f;  // the strength of the last press, kept while the arm reloads (ThrowTrigger buffers it)
        private float _dueStrength = 1f;    // the strength of the throw due in LateUpdate

        // The cone assist
        private readonly Collider[] _nearHits = new Collider[128];
        private readonly Candidate[] _candidates = new Candidate[MaxCandidates];
        private SasquatchAI _sasquatch;
        private float _nextSasquatchLookup;
        private readonly Object[] _struck = new Object[StruckMemory];
        private readonly float[] _struckAt = new float[StruckMemory];
        private int _nextStruck;

        private enum LaunchMode { Solve, SolveElseAlong, Along }

        /// <summary>A target the cone found.</summary>
        private struct Candidate
        {
            public Object Who;              // the IShotTarget's component, or the SasquatchAI
            public Collider Volume;         // its hit volume (null for the Sasquatch)
            public SasquatchAI Sasquatch;
            public Vector3 Point;           // what the throw is solved onto
            public Vector3 Top;             // the top of it, for a second look over a brow
            public QuickAim.Rank Rank;
            public float Angle;             // degrees off the line across the ground
            public float Along;             // metres along the line
            public bool Far;                // past the throw's reach: only thrown towards
        }

        // With domain reload off in the editor, statics outlive the objects that set them
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Local = null;
        }

        #region Lifecycle

        private void Awake()
        {
            var controller = GetComponentInParent<PlayerController>();
            _root = controller != null ? controller.transform : transform;

            // Throws meet everything but the rider, what asks to be ignored, and the interface
            ExcludeLayer("Player", 9);
            ExcludeLayer("Ignore Raycast", 2);
            ExcludeLayer("UI", 5);

            _snowHeight = SnowHeightAt;

            FindParts();
            ResolveAmmo();
            CourseOrigin.Shifted += HandleShifted;
            SecretCode.Changed += ResolveAmmo;
        }

        private void OnEnable()
        {
            Local = this;
        }

        private void Start()
        {
            FindParts();
            Hook(GameManager.Instance);
            GameSettings.Changed += HandleSettingsChanged;
            ResolveAmmo();
            EnsureViews();
        }

        private void OnDisable()
        {
            if (Local == this) Local = null;
            _throwDue = false;
            LowerArm();
            ReleaseAll();
        }

        private void OnDestroy()
        {
            CourseOrigin.Shifted -= HandleShifted;
            GameSettings.Changed -= HandleSettingsChanged;
            SecretCode.Changed -= ResolveAmmo;
            Hook(null);
            if (_pool != null) Destroy(_pool.gameObject);
        }

        // The world moved: what is in the air and what has just landed goes with it
        private void HandleShifted(Vector3 delta)
        {
            ThrowRecord last = LastThrow;
            last.Origin += delta;
            last.Target += delta;
            LastThrow = last;

            for (int i = 0; i < _shots.Length; i++)
            {
                if (!_shots[i].Live) continue;
                _shots[i].Position += delta;
                _shots[i].Shooter += delta;
                if (_shotViews[i] != null) _shotViews[i].position += delta;
            }

            for (int i = 0; i < _splats.Length; i++)
            {
                if (_splats[i].Live && _splatViews[i] != null) _splatViews[i].position += delta;
            }
        }

        private void ExcludeLayer(string layerName, int fallback)
        {
            int layer = LayerMask.NameToLayer(layerName);
            if (layer < 0) layer = fallback;
            _mask &= ~(1 << layer);
        }

        private void FindParts()
        {
            if (_input == null) _input = _root.GetComponentInChildren<PlayerInput>(true);
            if (_view == null) _view = _root.GetComponentInChildren<FirstPersonCamera>(true);
            if (_rider == null) _rider = _root.GetComponentInChildren<RiderAnimator>(true);
            if (_physics == null) _physics = _root.GetComponentInChildren<SnowboardPhysics>(true);
            if (_crash == null) _crash = _root.GetComponentInChildren<CrashHandler>(true);
            if (_crevasse == null) _crevasse = _root.GetComponentInChildren<CrevasseWatcher>(true);
        }

        private bool MissingParts()
        {
            return _input == null || _view == null || _rider == null || _physics == null
                || _crash == null || _crevasse == null;
        }

        // Follow whichever GameManager is current: there may be none yet in a test, or a new one
        private void Hook(GameManager game)
        {
            if (_game != null)
            {
                _game.OnRunStarted -= ResetRun;
                _game.OnReturnedToMenu -= ResetRun;
                _game.OnStateChanged -= HandleStateChanged;
            }

            _game = game;

            if (_game != null)
            {
                _game.OnRunStarted += ResetRun;
                _game.OnReturnedToMenu += ResetRun;
                _game.OnStateChanged += HandleStateChanged;
            }
        }

        private void HandleSettingsChanged()
        {
            ResolveAmmo();
        }

        private void HandleStateChanged(GameState state)
        {
            if (state == GameState.Playing)
            {
                _needRelease = true;
                _armFrame = Time.frameCount;
            }
            else
            {
                _throwDue = false;
                LowerArm();
            }
        }

        /// <summary>A new run, or back to the menu: nothing in the air, the arm ready, aim let go.</summary>
        private void ResetRun()
        {
            ReleaseAll();
            _trigger.Reset();
            _throwDue = false;
            _pressStrength = _dueStrength = 1f;
            System.Array.Clear(_struck, 0, _struck.Length);
            LowerArm();
            _needRelease = true;
            ResolveAmmo();
        }

        #endregion

        #region Frame

        private void Update()
        {
            float dt = Time.deltaTime;
            if (!(dt > 0f)) return;     // paused

            GameManager game = GameManager.Instance;
            if (game != _game) Hook(game);

            if (Time.unscaledTime >= _nextPartLookup && MissingParts())
            {
                _nextPartLookup = Time.unscaledTime + PartLookupSeconds;
                FindParts();
            }

            // The rider may have fallen back to the classic outfit after the ammo was picked
            if (_rifle && _rider != null && _rider.OutfitFailed) ResolveAmmo();

            if (_lookDirty) EnsureViews();

            bool riding = game != null && game.CurrentState == GameState.Playing;
            bool able = riding && CanThrow();

            UpdateAim(able);
            if (riding && _input != null && _input.CrosshairToggled) ToggleCrosshair();

            bool held = _input != null && _input.ThrowHeld;
            // Read before it is cleared: the frame a menu's click comes up is the frame it would throw
            bool armed = able && !_needRelease && _input != null;
            if (_needRelease && Time.frameCount > _armFrame && !held && !(_input != null && _input.ThrowCharging)) _needRelease = false;

            DrawArm(IsAiming || (armed && !UsesPellets && _input.ThrowCharging));

            // A snowball goes as the button is let go (or fully charged); pellets as it goes down, and while it is held
            bool pressed = armed && (UsesPellets ? _input.ThrowStarted : _input.ThrowPressed);
            if (pressed) _pressStrength = UsesPellets ? _input.PelletStrength : _input.ThrowStrength;
            if (_trigger.Update(dt, pressed, armed && held))
            {
                _throwDue = true;
                _dueStrength = UsesPellets && held ? _input.PelletStrength : _pressStrength;
            }

            Fly(dt);
            AnimateSplats(dt);
        }

        /// <summary>
        /// The button's throw leaves here, after RiderAnimator (order 0) has posed the rider and the
        /// camera (order 20) has placed the view for the frame: it goes by this frame's spin, look
        /// and hand. (The press itself was read in Update: PlayerInput clears it in its own LateUpdate.)
        /// </summary>
        private void LateUpdate()
        {
            if (!_throwDue) return;
            _throwDue = false;
            if (!(Time.deltaTime > 0f)) return;

            GameManager game = GameManager.Instance;
            if (game == null || game.CurrentState != GameState.Playing || !CanThrow()) return;
            Throw();
        }

        private bool CanThrow()
        {
            if (_crash != null && (_crash.IsInRagdoll || _crash.IsRecovering)) return false;
            if (_crevasse != null && _crevasse.IsFalling) return false;
            return true;
        }

        private void UpdateAim(bool able)
        {
            bool aim = able && _input != null && _input.AimHeld;
            if (aim != IsAiming) SetAiming(aim);
        }

        private void SetAiming(bool aiming)
        {
            IsAiming = aiming;
            if (_view != null) _view.SetAimZoom(aiming);
            if (aiming) ToyAudio.Play(ToyCue.AimIn, 0.5f);
        }

        // The throwing arm up and back while aiming or charging a snowball; the view narrows only for aim
        private void DrawArm(bool back)
        {
            if (back == _armBack) return;
            _armBack = back;
            if (_rider != null) _rider.SetAiming(back);
        }

        private void LowerArm()
        {
            if (IsAiming) SetAiming(false);
            DrawArm(false);
        }

        private void ToggleCrosshair()
        {
            CrosshairOn = !CrosshairOn;
            if (CrosshairOn && !IsAiming) ToyAudio.Play(ToyCue.AimIn, 0.35f);
        }

        #endregion

        #region Throwing

        /// <summary>
        /// Throw one now at a point in the world with the ammo the rider carries: from the hand,
        /// solved to land there (or to carry as far as it can), steady, and without waiting for
        /// the arm to reload. False when nothing could be thrown. For scripted throws and tests;
        /// the rider's own throws come from the throw button.
        /// </summary>
        public bool ThrowAt(Vector3 point)
        {
            Vector3 origin = ThrowOrigin();
            Vector3 travel = TravelHeading();
            var record = new ThrowRecord
            {
                Kind = ThrowKind.Scripted, Travel = travel, Heading = FlatOr(point - origin, travel), Strength = 1f
            };
            return ThrowFrom(origin, point, default, true, LaunchMode.Solve, record, UsesPellets ? ThrowTuning.PelletSpeed : ThrowTuning.SnowballSpeed);
        }

        private void Throw()
        {
            float strength = _dueStrength;
            if (IsAiming) ThrowAimed(strength);
            else ThrowQuick(strength);
        }

        /// <summary>
        /// Aimed: where the middle of the screen points. Solved onto the first thing along the view,
        /// leading it if it moves; straight along the aim line when the view meets nothing within
        /// range, or meets something out of reach. A snowball at a target within its strength's reach
        /// goes fast enough to be sure of it, as a quick one steered onto it does (QuickAim.AssistSpeed).
        /// </summary>
        private void ThrowAimed(float strength)
        {
            Ray ray = AimRay();
            Vector3 travel = TravelHeading();
            Vector3 heading = FlatOr(ray.direction, travel);
            Vector3 origin = ViewOrigin(heading);
            Vector3 target = FindAimPoint(ray, origin, out Quarry quarry, out Collider found);

            var record = new ThrowRecord
            {
                Kind = ThrowKind.Aimed, Heading = heading, Travel = travel, Aim = ray.direction,
                LookYaw = LookYaw(), Picked = found, Strength = strength
            };
            ThrowFrom(origin, target, quarry, true, found != null ? LaunchMode.SolveElseAlong : LaunchMode.Along, record,
                UsesPellets ? PelletSpeed(strength) : AimedSpeed(origin, target, heading, quarry, found, strength));
        }

        private static float PelletSpeed(float strength) => ThrowTuning.PelletSpeed * ThrowTuning.SpeedShare(strength);

        private float AimedSpeed(Vector3 origin, Vector3 target, Vector3 heading, in Quarry quarry, Collider found, float strength)
        {
            Vector3 riding = RidingVelocity();
            float own = QuickAim.SnowballSpeed(ToFloat3(riding), ToFloat3(heading), strength);
            if (found == null || !IsTarget(found)) return own;

            Vector3 offset = target - origin;
            float range = found.GetComponentInParent<SasquatchAI>() != null ? QuickAim.SasquatchConeRange : QuickAim.ConeRange;
            float reach = QuickAim.Reach(QuickAim.SnowballMark(Vector3.Dot(riding, heading), strength), strength, range);
            if (new Vector2(offset.x, offset.z).magnitude > reach) return own;
            return QuickAim.AssistSpeed(own, ToFloat3(offset), ToFloat3(quarry.Velocity), ToFloat3(Carry()));
        }

        /// <summary>
        /// Quick: along the rider's travel across the snow, or the way the view looks when the rider
        /// has turned it well away (QuickAim.Heading); onto the snow as far out as it is thrown hard
        /// (QuickAim.SnowballMark, or PelletMark), or onto a target the cone finds near that line,
        /// steady and led. The cone is the same however hard a snowball is thrown; what goes by the
        /// strength is how far along it a target can be (QuickAim.Reach). When all it finds is further
        /// off than that, the snowball goes towards the best of them and comes down at its own mark.
        /// </summary>
        private void ThrowQuick(float strength)
        {
            bool pellets = UsesPellets;
            Vector3 travel = TravelHeading();
            float lookYaw = LookYaw();
            Camera eye = _view != null ? _view.ViewCamera : null;
            Vector3 viewForward = eye != null ? eye.transform.forward : travel;
            float viewUp = eye != null ? eye.transform.up.y : 1f;
            Vector3 heading = ToVector3(QuickAim.Heading(ToFloat3(travel), lookYaw, ToFloat3(viewForward), viewUp));

            Vector3 origin = ViewOrigin(heading);
            Vector3 riding = RidingVelocity();
            float going = Vector3.Dot(riding, heading);
            float speed = pellets ? PelletSpeed(strength) : QuickAim.SnowballSpeed(ToFloat3(riding), ToFloat3(heading), strength);
            float distance = pellets ? QuickAim.PelletMark(going, strength) : QuickAim.SnowballMark(going, strength);
            Vector3 mark = MarkAlong(origin, heading, distance, speed);
            Vector3 line = pellets ? mark : MarkAlong(origin, heading, QuickAim.MarkDistance(going, false), ThrowTuning.SnowballSpeed);

            bool found = FindQuickTarget(origin, heading, QuickAim.LineRise(ToFloat3(origin), ToFloat3(line)), speed,
                pellets ? QuickAim.ConeRange : QuickAim.Reach(distance, strength, QuickAim.ConeRange),
                pellets ? QuickAim.SasquatchConeRange : QuickAim.Reach(distance, strength, QuickAim.SasquatchConeRange),
                out Candidate best, out Quarry quarry, out float assistSpeed);
            bool assisted = found && !best.Far;
            bool steered = found && best.Far;
            if (steered)
            {
                heading = FlatOr(best.Point - origin, heading);
                mark = MarkAlong(origin, heading, distance, speed);
            }

            var record = new ThrowRecord
            {
                Kind = ThrowKind.Quick, Heading = heading, Travel = travel, LookYaw = lookYaw,
                LookedAway = QuickAim.LooksAway(lookYaw), Assisted = assisted, Steered = steered, Picked = best.Who, Strength = strength
            };
            if (assisted) ThrowFrom(origin, best.Point, quarry, true, LaunchMode.Solve, record, assistSpeed);
            else ThrowFrom(origin, mark, default, steered, LaunchMode.Solve, record, speed);
        }

        // The mark on the snow distance metres out along heading, for a throw at speed (QuickAim.Mark)
        private Vector3 MarkAlong(Vector3 origin, Vector3 heading, float distance, float speed)
        {
            bool pellets = UsesPellets;
            _aimLevel = RideLevels.RiderWay;    // on to the ice from on top of it, along the bed from under it
            Vector3 mark = ToVector3(QuickAim.Mark(ToFloat3(origin), ToFloat3(_root.position), ToFloat3(heading),
                distance, pellets ? QuickAim.PelletAboveSnow : QuickAim.MarkAboveSnow,
                pellets ? ThrowTuning.PelletRadius : ThrowTuning.SnowballRadius, _snowHeight,
                speed, pellets ? ThrowTuning.PelletGravity : ThrowTuning.SnowballGravity, ToFloat3(Carry())));
            return IsFinite(mark) ? mark : origin + heading * distance;
        }

        /// <summary>Launch one at speed (m/s, its own, before the carry) and record it.</summary>
        private bool ThrowFrom(Vector3 origin, Vector3 target, Quarry quarry, bool steady, LaunchMode mode, ThrowRecord record, float speed)
        {
            if (!Launch(origin, target, quarry, steady, mode, speed, out Vector3 velocity, out Vector3 carry, out bool along)) return false;

            record.Frame = Time.frameCount;
            record.Origin = origin;
            record.Velocity = velocity;
            record.Carry = carry;
            record.Target = target;
            record.Along = along;
            record.Speed = speed;
            LastThrow = record;
            RunStats run = GameManager.Instance != null ? GameManager.Instance.LiveRun : null;
            if (run != null) run.Throws++;

            if (_rider != null) _rider.PlayThrow();

            float kick = UsesPellets ? ThrowTuning.PelletKick : ThrowTuning.SnowballKick;
            if (_view != null) _view.AddKick(IsAiming ? kick * AimedKickShare : kick);

            if (_rifle) ToyAudio.Play(ToyCue.PelletShot, 0.55f);
            else ToyAudio.Play(ToyCue.SnowballThrow, 0.8f);
            return true;
        }

        /// <summary>Where throws leave from: the rider's throwing hand or muzzle (RiderAnimator.ThrowOrigin), or about where it would be.</summary>
        private Vector3 ThrowOrigin()
        {
            if (_rider != null)
            {
                Vector3 hand = _rider.ThrowOrigin;
                if (IsFinite(hand)) return hand;
            }

            return _root.position + Vector3.up * 1.4f + _root.right * 0.3f;
        }

        /// <summary>The rider's own motion: Velocity without the press into the slope it carries while grounded.</summary>
        private Vector3 RidingVelocity()
        {
            if (_physics == null) return Vector3.zero;
            Vector3 v = _physics.Velocity;
            if (_physics.IsGrounded) v.y += _physics.GroundStickSpeed;
            return IsFinite(v) ? v : Vector3.zero;
        }

        /// <summary>The share of the rider's motion a throw keeps.</summary>
        private Vector3 Carry() => RidingVelocity() * ThrowTuning.CarryShare;

        /// <summary>Which way the rider travels across the snow: unit, flat (QuickAim.TravelHeading).</summary>
        private Vector3 TravelHeading()
        {
            return ToVector3(QuickAim.TravelHeading(ToFloat3(RidingVelocity()), ToFloat3(_root.forward)));
        }

        /// <summary>How far the player has turned the look from straight ahead (0 with no view).</summary>
        private float LookYaw() => _view != null ? _view.LookYaw : 0f;

        private static Vector3 FlatOr(Vector3 direction, Vector3 fallback)
        {
            var flat = new Vector3(direction.x, 0f, direction.z);
            return flat.sqrMagnitude > 1e-6f && IsFinite(flat) ? flat.normalized : fallback;
        }

        /// <summary>
        /// Where a button throw leaves from: the hand or the muzzle (ThrowOrigin); while the camera
        /// is at the rider's head, moved into view (QuickAim.FirstPersonOrigin) so the ball is seen
        /// leaving in the frame it is thrown.
        /// </summary>
        private Vector3 ViewOrigin(Vector3 heading)
        {
            Vector3 hand = ThrowOrigin();
            Camera eye = _view != null && _view.CameraAtHead ? _view.ViewCamera : null;
            if (eye == null) return hand;
            Vector3 placed = ToVector3(QuickAim.FirstPersonOrigin(ToFloat3(hand), ToFloat3(eye.transform.position), ToFloat3(heading)));
            return IsFinite(placed) ? placed : hand;
        }

        private Ray AimRay()
        {
            if (_view != null)
            {
                Ray ray = _view.AimRay;
                if (IsFinite(ray.origin) && IsFinite(ray.direction) && ray.direction.sqrMagnitude > 0.5f) return ray;
            }

            return new Ray(_root.position + Vector3.up * 1.6f, _root.forward);
        }

        /// <summary>
        /// The first thing along the view within range, or the point at the end of the range.
        /// quarry is how that thing moves (the Sasquatch, a rider, an animal), so the throw can lead it;
        /// found is what the view met (null: nothing within range, the sky).
        /// </summary>
        private Vector3 FindAimPoint(Ray ray, Vector3 origin, out Quarry quarry, out Collider found)
        {
            quarry = default;
            found = null;
            SyncPhysics();
            Vector3 direction = ray.direction;

            // Over the shoulder the view starts behind the rider: only what lies beyond the hand counts
            float skip = Mathf.Max(0f, Vector3.Dot(origin - ray.origin, direction));
            Vector3 start = ray.origin + direction * skip;
            float range = ThrowTuning.AimRange;

            Vector3 point = start + direction * range;

            // The nearest solid thing (stepping past any piece of the rider)...
            float reach = range;
            float travelled = 0f;
            for (int tries = 0; tries < 4 && travelled < range; tries++)
            {
                if (!Physics.Raycast(start + direction * travelled, direction, out RaycastHit solid,
                        range - travelled, _mask, QueryTriggerInteraction.Ignore))
                {
                    break;
                }

                if (!IsMine(solid.collider))
                {
                    reach = travelled + solid.distance;
                    point = solid.point;
                    found = solid.collider;
                    break;
                }

                travelled += solid.distance + 0.05f;
            }

            // ...unless something that is ridden through but can be hit (a balloon, the Sasquatch) is nearer
            int count = Physics.RaycastNonAlloc(start, direction, _aimHits, reach, _mask, QueryTriggerInteraction.Collide);
            float nearest = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                Collider c = _aimHits[i].collider;
                if (c == null || !c.isTrigger || IsMine(c) || !IsTarget(c)) continue;
                if (_aimHits[i].distance >= nearest) continue;

                nearest = _aimHits[i].distance;
                point = _aimHits[i].distance > 0f ? _aimHits[i].point : start;
                found = c;
            }

            if (found != null) quarry = QuarryFor(found);
            return point;
        }

        /// <summary>How the thing a throw is aimed at moves, for the throw to lead it (default: it stands still).</summary>
        private struct Quarry
        {
            /// <summary>How it is moving now, metres a second.</summary>
            public Vector3 Velocity;

            /// <summary>Its middle (the middle of what the view met), whose way over the snow the lead follows.</summary>
            public Vector3 Middle;

            /// <summary>It goes over the snow as a board does (IMovingTarget.GoesLikeABoard: the bear).</summary>
            public bool LikeABoard;
        }

        private static Quarry QuarryFor(Collider found)
        {
            IMovingTarget moving = found.GetComponentInParent<IMovingTarget>();
            return new Quarry
            {
                Velocity = LeadFor(found),
                Middle = found.bounds.center,
                LikeABoard = moving != null && moving.GoesLikeABoard
            };
        }

        /// <summary>
        /// How the thing the view is on moves while a throw is on its way to it: the Sasquatch
        /// on the hunt, a rider carving the slope, a running animal, or nothing (anything else
        /// stands still).
        /// </summary>
        private static Vector3 LeadFor(Collider found)
        {
            SasquatchAI sasquatch = found.GetComponentInParent<SasquatchAI>();
            if (sasquatch != null) return sasquatch.Velocity;

            NpcRider rider = found.GetComponentInParent<NpcRider>();
            if (rider == null)
            {
                IMovingTarget moving = found.GetComponentInParent<IMovingTarget>();
                Vector3 running = moving != null ? moving.Velocity : Vector3.zero;
                return IsFinite(running) ? running : Vector3.zero;
            }
            if (!rider.IsActive) return Vector3.zero;

            // A rider is turned to its heading and then tilted onto the snow: untilted, its
            // forward is the way it is going, and it keeps to the slope its up is the normal of
            Transform body = rider.transform;
            Vector3 normal = body.up;
            Vector3 heading = Quaternion.Inverse(Quaternion.FromToRotation(Vector3.up, normal)) * body.forward;
            Vector3 velocity = ToVector3(Ballistics.RidingVelocity(ToFloat3(heading), rider.Speed, ToFloat3(normal)));
            return IsFinite(velocity) ? velocity : Vector3.zero;
        }

        /// <summary>
        /// The cone assist: the target near the quick throw's line it should go to instead of the
        /// snow, if any. The Sasquatch first (out to QuickAim.SasquatchConeRange), then whatever can
        /// be hit nearest the line, anything a throw of ours landed on in the last JustHitSeconds
        /// last (QuickAim.Prefer); the first of them the throw can reach and the rider can see (a
        /// clear line from the hand to its middle or its top) is the one, and assistSpeed how fast to
        /// throw at it. Targets further along than reach (sasquatchReach for the Sasquatch) come after
        /// all of those: the best of them in sight comes back as Far, only to be thrown towards.
        /// </summary>
        private bool FindQuickTarget(Vector3 origin, Vector3 heading, float lineRise, float speed, float reach, float sasquatchReach,
            out Candidate best, out Quarry quarry, out float assistSpeed)
        {
            best = default; quarry = default; assistSpeed = speed;
            bool pellets = UsesPellets;
            float gravity = pellets ? ThrowTuning.PelletGravity : ThrowTuning.SnowballGravity;
            Float3 carry = ToFloat3(Carry());
            if (float.IsNaN(lineRise) || float.IsInfinity(lineRise)) lineRise = 0f;
            SyncPhysics();
            int kept = 0;
            Float3 from = ToFloat3(origin), line3 = ToFloat3(heading);

            SasquatchAI sasquatch = FindSasquatch();
            if (sasquatch != null && sasquatch.IsActive)
            {
                Vector3 chest = sasquatch.transform.position + Vector3.up * SasquatchAimHeight;
                if (QuickAim.InCone(from, line3, lineRise, ToFloat3(chest), QuickAim.SasquatchConeRange, out float angle, out float along))
                {
                    Keep(ref kept, new Candidate
                    {
                        Who = sasquatch, Sasquatch = sasquatch, Point = chest, Top = sasquatch.TopOfHead,
                        Rank = sasquatch.IsStunned ? QuickAim.Rank.JustHit : QuickAim.Rank.Sasquatch,
                        Angle = angle, Along = along, Far = along > sasquatchReach
                    });
                }
            }

            // Everything else that can be hit: the hit volumes in a box round the cone, pitched along its
            // line. In the box's own axes a cone point a metres out (across the ground) and off metres
            // above the line lies a x pitch + off x rise / pitch along it and off / pitch up from it, so
            // this length and height hold the whole cone (2-70 m out, 15 m either side of the line)
            Vector3 slope = new Vector3(heading.x, lineRise, heading.z);     // a metre across the ground along the line
            float pitch = slope.magnitude;                                    // sqrt(1 + lineRise^2)
            Vector3 centre = origin + slope * (QuickAim.ConeRange * 0.5f);
            var half = new Vector3(
                QuickAim.ConeMaxWidth * ConeWide + ConeBoxSlack,
                QuickAim.ConeMaxHeight + ConeBoxSlack,
                QuickAim.ConeRange * 0.5f * pitch + QuickAim.ConeMaxHeight * Mathf.Abs(lineRise) / pitch + ConeBoxSlack);
            int count = Physics.OverlapBoxNonAlloc(centre, half, _nearHits, Quaternion.LookRotation(slope),
                TargetLayers, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                Collider c = _nearHits[i];
                if (c == null || !c.isTrigger || IsMine(c)) continue;
                Bounds b = c.bounds;
                if (!QuickAim.InCone(from, line3, lineRise, ToFloat3(b.center), QuickAim.ConeRange, out float angle, out float along, ConeWide)) continue;
                IShotTarget target = c.GetComponentInParent<IShotTarget>();
                if (!(target is Component who) || !InPlay(target)) continue;   // coins, power-ups, the Sasquatch's own volume
                Keep(ref kept, new Candidate
                {
                    Who = who, Volume = c, Point = b.center, Top = new Vector3(b.center.x, b.max.y, b.center.z),
                    Rank = WasJustHit(who) ? QuickAim.Rank.JustHit : QuickAim.Rank.Target,
                    Angle = angle, Along = along, Far = along > reach
                });
            }

            // Best first: the first one in reach and in sight
            for (int i = 0; i < kept; i++)
            {
                Candidate c = _candidates[i];
                Quarry q = c.Sasquatch != null ? SasquatchQuarry(c.Sasquatch, c.Point) : QuarryFor(c.Volume);
                Float3 at = ToFloat3(c.Point), running = ToFloat3(q.Velocity);
                float hard = pellets || c.Far ? speed : QuickAim.AssistSpeed(speed, at - from, running, carry);
                if (!c.Far && !Ballistics.SolveLaunch(from, at, running, hard, gravity, carry, out _)) continue;
                if (!InSight(origin, c.Point, c.Who) && !InSight(origin, c.Top, c.Who)) continue;
                best = c; quarry = q; assistSpeed = hard;
                return true;
            }
            return false;
        }

        // Insert in order, those within the throw's reach first and then QuickAim.Prefer's, keeping the best MaxCandidates
        private void Keep(ref int kept, in Candidate candidate)
        {
            int at = kept;
            while (at > 0 && Before(candidate, _candidates[at - 1])) at--;
            if (at >= MaxCandidates) return;
            int last = Mathf.Min(kept, MaxCandidates - 1);
            for (int j = last; j > at; j--) _candidates[j] = _candidates[j - 1];
            _candidates[at] = candidate;
            if (kept < MaxCandidates) kept++;
        }

        private static bool Before(in Candidate a, in Candidate b)
        {
            return a.Far != b.Far ? b.Far : QuickAim.Prefer(a.Rank, a.Angle, a.Along, b.Rank, b.Angle, b.Along);
        }

        // A clear line from the hand to point: nothing solid on the way but the rider and the target itself
        private bool InSight(Vector3 origin, Vector3 point, Object who)
        {
            Vector3 to = point - origin;
            float distance = to.magnitude;
            if (!(distance > 0.05f) || !IsFinite(to)) return true;
            Transform own = who is Component c ? c.transform : null;
            int hits = Physics.RaycastNonAlloc(origin, to / distance, _aimHits, distance, _mask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits; i++)
            {
                Collider h = _aimHits[i].collider;
                if (h == null || IsMine(h) || (own != null && h.transform.IsChildOf(own))) continue;
                return false;
            }
            return true;
        }

        // A popped or hidden prop, or a rider gone from the slope, is not thrown at
        private static bool InPlay(IShotTarget target)
        {
            if (target is NpcRider rider) return rider.IsActive;
            if (target is PropBehaviour prop) return prop.IsShown;
            if (target is YukigassenWall) return false;    // only there for a throw to break on
            if (target is OwlActor) return false;       // quiet company, not a target; a throw still sends it off
            if (target is RabbitActor) return false;    // right in front of whatever the rider means to hit; a throw still hits it
            return true;    // its hit volume is on, or the box would not have found it
        }

        private static Quarry SasquatchQuarry(SasquatchAI sasquatch, Vector3 chest)
        {
            Vector3 v = sasquatch.Velocity;
            return new Quarry { Velocity = IsFinite(v) ? v : Vector3.zero, Middle = chest, LikeABoard = false };
        }

        // The Sasquatch, found once (and again a second later while there is none)
        private SasquatchAI FindSasquatch()
        {
            if (_sasquatch == null && Time.unscaledTime >= _nextSasquatchLookup)
            {
                _nextSasquatchLookup = Time.unscaledTime + SasquatchLookupSeconds;
                _sasquatch = FindAnyObjectByType<SasquatchAI>();
            }
            return _sasquatch;
        }

        private void Remember(Object who)
        {
            if (who == null) return;
            _struck[_nextStruck] = who;
            _struckAt[_nextStruck] = Time.time;
            _nextStruck = (_nextStruck + 1) % StruckMemory;
        }

        private bool WasJustHit(Object who)
        {
            for (int i = 0; i < StruckMemory; i++)
                if (_struck[i] == who && Time.time - _struckAt[i] < JustHitSeconds) return true;
            return false;
        }

        /// <summary>
        /// The Sasquatch and the riders are moved by their transforms in Update, and the physics
        /// scene only takes those moves at its next step (auto-sync is off): until then a ray or a
        /// sweep meets them a frame or two behind where they are drawn, which at their speeds is
        /// most of a rider's width. So the scene is brought up to date once in a frame, just before
        /// its first query (the aim's rays or a throw's sweep); a frame that asks nothing pays
        /// nothing. It pushes only what moved since the last physics step (the riders, the
        /// Sasquatch, a few props), which that step would have pushed anyway.
        /// </summary>
        private void SyncPhysics()
        {
            int frame = Time.frameCount;
            if (frame == _syncedFrame) return;
            _syncedFrame = frame;
            Physics.SyncTransforms();
        }

        private bool Launch(Vector3 origin, Vector3 target, Quarry quarry, bool steady, LaunchMode mode, float speed,
            out Vector3 launched, out Vector3 carry, out bool along)
        {
            launched = Vector3.zero;
            carry = Vector3.zero;
            along = false;
            if (!isActiveAndEnabled || !IsFinite(origin) || !IsFinite(target)) return false;
            if (_lookDirty || _pool == null) EnsureViews();
            if (_lookDirty || _pool == null) return false;

            bool pellets = UsesPellets;
            float gravity = pellets ? ThrowTuning.PelletGravity : ThrowTuning.SnowballGravity;
            float radius = pellets ? ThrowTuning.PelletRadius : ThrowTuning.SnowballRadius;

            carry = Carry();
            if (!IsFinite(carry)) carry = Vector3.zero;
            Vector3 lead = IsFinite(quarry.Velocity) ? quarry.Velocity : Vector3.zero;

            // Something running on the snow rises and dips with it while the throw is on its way
            // (and the bear, going like a board, crosses the ground more slowly the steeper it is);
            // over a brow, the throw goes as close over it as its size lets it
            if (mode != LaunchMode.Along && lead.sqrMagnitude > 0.01f)
            {
                Vector3 middle = IsFinite(quarry.Middle) ? quarry.Middle : target;
                _aimLevel = RideLevels.WayAt(Terrain, middle.x, middle.y, middle.z);
                Vector3 followed = ToVector3(Ballistics.LeadOverSnow(ToFloat3(origin), ToFloat3(target), ToFloat3(middle),
                    ToFloat3(lead), speed, gravity, ToFloat3(carry), _snowHeight, quarry.LikeABoard, radius));
                if (IsFinite(followed)) lead = followed;
            }

            Float3 solved;
            switch (mode)
            {
                case LaunchMode.Along:
                    solved = Ballistics.LaunchAlong(ToFloat3(target - origin), speed, ToFloat3(carry));
                    along = true;
                    break;
                case LaunchMode.SolveElseAlong:
                    along = !Ballistics.SolveAimed(ToFloat3(origin), ToFloat3(target), ToFloat3(lead), speed, gravity,
                        ToFloat3(carry), out solved);
                    break;
                default:
                    Ballistics.SolveLaunch(ToFloat3(origin), ToFloat3(target), ToFloat3(lead), speed, gravity,
                        ToFloat3(carry), out solved);
                    break;
            }
            Vector3 velocity = ToVector3(solved);

            float spread = pellets
                ? (steady ? ThrowTuning.PelletAimedSpread : ThrowTuning.PelletSpread)
                : (steady ? 0f : ThrowTuning.SnowballSpread);
            Vector3 own = velocity - carry;
            if (spread > 0f && own.sqrMagnitude > 1e-4f) velocity = carry + Wobble(own, spread);
            if (!IsFinite(velocity) || velocity.sqrMagnitude < 1e-4f) return false;

            int slot = TakeSlot();
            Transform view = _shotViews[slot];
            if (view == null) return false;

            _shots[slot] = new Shot
            {
                Live = true,
                Ammo = pellets ? AmmoKind.Pellet : _bananas ? AmmoKind.Banana : AmmoKind.Snowball,
                Position = origin,
                Velocity = velocity,
                Gravity = gravity,
                Radius = radius,
                Age = 0f,
                Lifetime = pellets ? ThrowTuning.PelletLifetime : ThrowTuning.SnowballLifetime,
                Shooter = _root.position,
                Tint = AmmoColor,
                SpinAxis = SpinAxisAcross(velocity, _bananas ? BananaWobble : 0.5f)
            };

            view.SetPositionAndRotation(origin, pellets || _bananas ? Quaternion.LookRotation(velocity) : Random.rotationUniform);
            view.gameObject.SetActive(true);
            PoseShot(slot, 0f);
            launched = velocity;
            return true;
        }

        // The snow at (x, z) as the terrain has it, the heights the animals run on: for a led throw
        // to follow a running target over (none before the rider's terrain is found). On the ice river that is the floor
        // of the way the target is on, or the rider for a mark: settled before it is asked, for a height is good for its own place alone
        private bool SnowHeightAt(float x, float z, out float height)
        {
            height = 0f;
            TerrainGenerator terrain = Terrain;
            if (terrain == null) return false;
            return _aimLevel == RiverLevel.Top && RideLevels.TryIce(terrain, x, z, out _)
                ? RideLevels.TryOpen(terrain, x, z, out height)
                : terrain.TryGetGroundHeight(x, z, out height);
        }

        private RiverLevel _aimLevel;

        private TerrainGenerator Terrain => _crevasse != null ? _crevasse.Terrain : null;

        /// <summary>Turn a throw a little off its line, up to degrees in any direction.</summary>
        private static Vector3 Wobble(Vector3 velocity, float degrees)
        {
            Vector2 offset = Random.insideUnitCircle * degrees;
            Quaternion frame = Quaternion.LookRotation(velocity);
            return frame * (Quaternion.Euler(-offset.y, offset.x, 0f) * new Vector3(0f, 0f, velocity.magnitude));
        }

        // Mostly end over end, which reads as a throw; never twice the same
        private static Vector3 SpinAxisAcross(Vector3 velocity, float wobble)
        {
            Vector3 axis = Vector3.Cross(velocity, Vector3.up + Random.insideUnitSphere * wobble);
            return axis.sqrMagnitude > 1e-6f ? axis.normalized : Vector3.right;
        }

        private int TakeSlot()
        {
            int oldest = 0;
            for (int i = 0; i < _shots.Length; i++)
            {
                if (!_shots[i].Live) return i;
                if (_shots[i].Age > _shots[oldest].Age) oldest = i;
            }

            Release(oldest);    // a full pool recycles the throw that has flown longest
            return oldest;
        }

        #endregion

        #region Flight

        private void Fly(float dt)
        {
            for (int i = 0; i < _shots.Length; i++)
            {
                if (_shots[i].Live) FlyOne(i, dt);
            }
        }

        private void FlyOne(int i, float dt)
        {
            ref Shot shot = ref _shots[i];
            shot.Age += dt;
            if (shot.Age >= shot.Lifetime)
            {
                Release(i);
                return;
            }

            Float3 position = ToFloat3(shot.Position);
            Float3 velocity = ToFloat3(shot.Velocity);
            Ballistics.Step(ref position, ref velocity, shot.Gravity, dt);

            Vector3 next = ToVector3(position);
            Vector3 delta = next - shot.Position;
            float length = delta.magnitude;
            if (!IsFinite(next))
            {
                Release(i);
                return;
            }

            if (length > 1e-5f)
            {
                Vector3 direction = delta / length;
                if (Sweep(shot.Position, direction, length, shot.Radius, out RaycastHit hit))
                {
                    // A sweep that starts inside something reports distance 0 and no point
                    bool inside = hit.distance <= 0f && hit.point == Vector3.zero;
                    Vector3 point = inside ? shot.Position : hit.point;
                    Vector3 normal = inside || hit.normal.sqrMagnitude < 0.5f ? -direction : hit.normal;
                    Land(i, hit.collider, point, normal, direction, length / dt);
                    return;
                }
            }

            shot.Position = next;
            shot.Velocity = ToVector3(velocity);
            PoseShot(i, dt);
        }

        /// <summary>The nearest thing a throw of this radius meets on its way, or false.</summary>
        private bool Sweep(Vector3 from, Vector3 direction, float length, float radius, out RaycastHit best)
        {
            best = default;
            SyncPhysics();
            int count = Physics.SphereCastNonAlloc(from, radius, direction, _sweepHits, length, _mask,
                QueryTriggerInteraction.Collide);

            bool found = false;
            float nearest = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                Collider c = _sweepHits[i].collider;
                if (c == null || IsMine(c)) continue;
                if (c.isTrigger && !IsTarget(c)) continue;      // coins, power-ups, zones
                if (_sweepHits[i].distance >= nearest) continue; // the results are in no order

                nearest = _sweepHits[i].distance;
                best = _sweepHits[i];
                found = true;
            }

            return found;
        }

        private void PoseShot(int i, float dt)
        {
            Transform view = _shotViews[i];
            if (view == null) return;

            ref Shot shot = ref _shots[i];
            bool pellet = shot.Ammo == AmmoKind.Pellet;

            Quaternion rotation = view.rotation;
            if (pellet)
            {
                if (shot.Velocity.sqrMagnitude > 1e-4f) rotation = Quaternion.LookRotation(shot.Velocity);
            }
            else
            {
                rotation = Quaternion.AngleAxis(SnowballSpin * dt, shot.SpinAxis) * rotation;
            }

            float grow = Mathf.Lerp(0.6f, 1f, ProceduralAnimation.EaseOutCubic(Mathf.Clamp01(shot.Age / GrowSeconds)));
            float fade = Mathf.Clamp01((shot.Lifetime - shot.Age) / ThrowTuning.FadeSeconds);
            float scale = (pellet ? PelletViewScale : SnowballViewScale) * grow * fade;

            view.SetPositionAndRotation(shot.Position, rotation);
            view.localScale = new Vector3(scale, scale, scale);
        }

        /// <summary>
        /// A throw arrived: the target reacts, the Sasquatch is dazed (or angered, by a banana), or it just
        /// bursts. A banana on the snow leaves its peel there instead.
        /// </summary>
        private void Land(int i, Collider collider, Vector3 point, Vector3 normal, Vector3 direction, float speed)
        {
            Shot shot = _shots[i];
            Release(i);

            bool reacted = false;
            bool splat = true;
            bool banana = shot.Ammo == AmmoKind.Banana;
            float loud = 1f;
            int paid = TargetsPaid();

            IShotTarget target = collider != null ? collider.GetComponentInParent<IShotTarget>() : null;
            if (target != null)
            {
                var info = new ShotInfo(shot.Ammo, point, normal, direction, speed, shot.Tint, shot.Shooter);
                reacted = Strike(target, info);
                splat = !reacted || banana;     // a target that reacts shows its own hit, in snow
                Remember(target as Object);     // landed on, whether it reacted or not
            }
            else
            {
                SasquatchAI sasquatch = collider != null ? collider.GetComponentInParent<SasquatchAI>() : null;
                if (sasquatch != null)
                {
                    point = OntoFur(sasquatch, point);
                    // Its fur gets the burst either way. Its anger is no hit to be proud of, but it is a hit
                    reacted = banana ? Anger(sasquatch) : Daze(sasquatch);
                }
                else if (banana && (IsSnow(collider) || RideLevels.OnIce(Terrain, point.x, point.y, point.z, OnTheIce)) && normal.y > PeelMinUp)
                {
                    splat = false;
                    loud = PeelVolume;
                    ToyEvents.DropPeel(point);
                }
            }

            RunStats run = reacted && GameManager.Instance != null ? GameManager.Instance.LiveRun : null;
            if (run != null) run.Hits++;

            if (splat) ShowSplat(shot.Ammo, point, normal);
            if (!reacted || banana)
            {
                // Those with a sound of their own for a banana play this one: together they are heard once
                ToyAudio.PlayAt(ToyAudio.HitOf(shot.Ammo), point, HitVolume(point) * loud);
            }

            ToyEvents.ReportShot(new ShotLanded(shot.Ammo, point, reacted, TargetsPaid() != paid));
        }

        // How many targets have paid points this run: a hit that raises it paid for itself
        private static int TargetsPaid()
        {
            GameManager game = GameManager.Instance;
            return game != null ? game.CurrentRun.TargetsHit : 0;
        }

        private bool Strike(IShotTarget target, ShotInfo shot)
        {
            try
            {
                return target.OnShot(shot);
            }
            catch (System.Exception e)
            {
                // One broken target must not take the rest of the run down with it
                if (!_strikeFailed)
                {
                    _strikeFailed = true;
                    Debug.LogWarning("[ProjectileThrower] a target failed to take a hit: " + e.Message);
                }

                return false;
            }
        }

        private static bool Daze(SasquatchAI sasquatch)
        {
            if (!sasquatch.Stun(sasquatch.StunSeconds)) return false;

            GameManager game = GameManager.Instance;
            if (game != null)
            {
                game.ScoreTarget(ScoreTargetKind.Sasquatch, Constants.Targets.SasquatchStun, sasquatch.TopOfHead, "DAZED!");
            }

            GameFeedback feedback = GameFeedback.Instance;
            if (feedback != null) feedback.TriggerRumble(0.25f, 0.45f, 0.15f);
            return true;
        }

        private static bool Anger(SasquatchAI sasquatch)
        {
            if (!sasquatch.Anger()) return false;

            GameFeedback feedback = GameFeedback.Instance;
            if (feedback != null) feedback.TriggerRumble(0.35f, 0.3f, 0.2f);
            return true;
        }

        // The mountain's own snow: not a roof's, a belt's or a tree's, where no peel could stay
        // (The ice river's ice takes one as the snow does: PeelDirector lays it there)
        private const float OnTheIce = 0.6f;

        private static bool IsSnow(Collider c) => c != null && c.TryGetComponent(out TerrainChunk _);

        private static Vector3 OntoFur(SasquatchAI sasquatch, Vector3 point)
        {
            Vector3 feet = sasquatch.transform.position;
            var middle = new Vector3(feet.x, Mathf.Clamp(point.y, feet.y + FurLow, feet.y + FurHigh), feet.z);
            return Vector3.MoveTowards(point, middle, FurDepth);
        }

        private float HitVolume(Vector3 point)
        {
            Camera eye = _view != null ? _view.ViewCamera : null;
            Vector3 ear = eye != null ? eye.transform.position : _root.position;
            return Mathf.Lerp(0.7f, 0.12f, Mathf.Clamp01(Vector3.Distance(ear, point) / 90f));
        }

        private bool IsMine(Collider c)
        {
            return c.transform.IsChildOf(_root);
        }

        private static bool IsTarget(Collider c)
        {
            return c.GetComponentInParent<IShotTarget>() != null || c.GetComponentInParent<SasquatchAI>() != null;
        }

        private void Release(int i)
        {
            _shots[i].Live = false;
            if (_shotViews[i] != null) _shotViews[i].gameObject.SetActive(false);
        }

        private void ReleaseAll()
        {
            for (int i = 0; i < _shots.Length; i++)
            {
                if (_shots[i].Live) Release(i);
            }

            for (int i = 0; i < _splats.Length; i++)
            {
                if (_splats[i].Live) HideSplat(i);
            }
        }

        #endregion

        #region Splats

        private void ShowSplat(AmmoKind ammo, Vector3 point, Vector3 normal)
        {
            int slot = _nextSplat;
            _nextSplat = (_nextSplat + 1) % _splats.Length;

            Transform view = _splatViews[slot];
            if (view == null) return;

            bool pellet = ammo == AmmoKind.Pellet;
            Vector3 up = normal.sqrMagnitude > 0.5f ? normal.normalized : Vector3.up;
            Quaternion rotation = Quaternion.FromToRotation(Vector3.up, up) * Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

            view.SetPositionAndRotation(point, rotation);
            view.localScale = Vector3.zero;
            view.gameObject.SetActive(true);

            _splats[slot] = new Splat
            {
                Live = true,
                Age = 0f,
                Duration = pellet ? TickSplatSeconds : SnowSplatSeconds,
                Size = (pellet ? TickSplatSize : SnowSplatSize) * Random.Range(0.85f, 1.15f)
            };
        }

        private void AnimateSplats(float dt)
        {
            for (int i = 0; i < _splats.Length; i++)
            {
                if (!_splats[i].Live) continue;

                ref Splat splat = ref _splats[i];
                splat.Age += dt;
                Transform view = _splatViews[i];
                if (splat.Age >= splat.Duration || view == null)
                {
                    HideSplat(i);
                    continue;
                }

                // Bursts out a little past its size, holds, then sinks away
                float t = splat.Age / splat.Duration;
                float grow = ProceduralAnimation.EaseOutBack(Mathf.Clamp01(t / 0.3f));
                float shrink = 1f - ProceduralAnimation.EaseInOutCubic(Mathf.Clamp01((t - 0.55f) / 0.45f));
                float scale = Mathf.Max(0f, splat.Size * grow * shrink);
                view.localScale = new Vector3(scale, scale, scale);
            }
        }

        private void HideSplat(int i)
        {
            _splats[i].Live = false;
            if (_splatViews[i] != null) _splatViews[i].gameObject.SetActive(false);
        }

        #endregion

        #region Look

        /// <summary>Which ammo the worn outfit uses, in which colour, and how fast the arm reloads.</summary>
        private void ResolveAmmo()
        {
            float bestKm = 0f;
            GameManager game = GameManager.Instance;
            if (game != null && game.Progress != null) bestKm = game.Progress.BestDistance;

            RiderSkinType skin = Cosmetics.Resolve(GameSettings.RiderSkin, bestKm);
            // A toy soldier whose gear could not be built rides as the classic rider: snowballs
            _rifle = Cosmetics.RiderSkin(skin).ShootsPellets && (_rider == null || !_rider.OutfitFailed);
            _bananas = SecretCode.On;
            bool pellets = _rifle && !_bananas;
            ToyColor toy = Cosmetics.Resolve(GameSettings.RiderColor);
            CosmeticColor plastic = Cosmetics.Toy(toy).Plastic;

            UsesPellets = pellets;
            AmmoColor = pellets ? new Color(plastic.R, plastic.G, plastic.B) : _bananas ? BananaYellow : SnowWhite;
            _trigger.Configure(pellets ? ThrowTuning.PelletInterval : ThrowTuning.SnowballInterval, pellets);

            int look = pellets ? 1 + (int)toy : _bananas ? BananaLook : 0;
            if (look == _look) return;

            _look = look;
            _plastic = new ArtColor(plastic.R, plastic.G, plastic.B);
            _shotKey = pellets ? "Throwing/Pellet/" + (int)toy : _bananas ? "Throwing/Crescent" : "Throwing/Snowball";
            _splatKey = pellets ? "Throwing/Tick/" + (int)toy : _bananas ? "Throwing/Mush" : "Throwing/SnowPuff";
            _lookDirty = true;
        }

        private void EnsureViews()
        {
            if (!_lookDirty && _pool != null) return;
            if (_buildFailed) return;

            try
            {
                BuildViews();
                _lookDirty = false;
            }
            catch (System.Exception e)
            {
                _buildFailed = true;
                Debug.LogWarning("[ProjectileThrower] could not build the throws, so there will be none: " + e.Message);
            }
        }

        private void BuildViews()
        {
            ReleaseAll();

            if (_pool == null)
            {
                // In the world, not under the rider: a throw flies on its own once it leaves the hand
                var pool = new GameObject("Throws");
                _pool = pool.transform;
                for (int i = 0; i < _shotViews.Length; i++) _shotViews[i] = null;
                for (int i = 0; i < _splatViews.Length; i++) _splatViews[i] = null;
            }

            Material template = FindTemplate();
            ArtColor plastic = _plastic;
            System.Func<ArtModel> shot;
            System.Func<ArtModel> splat;
            if (UsesPellets)
            {
                shot = () => ProjectileArt.Pellet(plastic);
                splat = () => ProjectileArt.PlasticTick(plastic);
            }
            else if (_bananas)
            {
                shot = ProjectileArt.Banana;
                splat = ProjectileArt.BananaSplat;
            }
            else
            {
                shot = ProjectileArt.Snowball;
                splat = ProjectileArt.SnowPuff;
            }

            for (int i = 0; i < _shotViews.Length; i++)
            {
                _shotViews[i] = Dress(_shotViews[i], "Shot", _shotKey, shot, template, _bananas);
            }

            for (int i = 0; i < _splatViews.Length; i++)
            {
                _splatViews[i] = Dress(_splatViews[i], "Splat", _splatKey, splat, template);
            }
        }

        /// <summary>Put the given art on a pooled holder (made if missing), in place of what it wore.</summary>
        private Transform Dress(Transform holder, string holderName, string key, System.Func<ArtModel> build, Material template, bool browned = false)
        {
            if (holder == null)
            {
                var go = new GameObject(holderName);
                go.SetActive(false);
                holder = go.transform;
                holder.SetParent(_pool, false);
            }

            for (int c = holder.childCount - 1; c >= 0; c--)
            {
                GameObject old = holder.GetChild(c).gameObject;
                old.SetActive(false);
                Destroy(old);
            }

            Transform art = ArtMeshFactory.AttachModel(key, build, holder, template);
            if (browned) BananaSkin.PutOn(art);

            // Small and quick: not worth a shadow pass
            MeshRenderer[] renderers = art.GetComponentsInChildren<MeshRenderer>(true);
            for (int r = 0; r < renderers.Length; r++)
            {
                renderers[r].shadowCastingMode = ShadowCastingMode.Off;
                renderers[r].receiveShadows = false;
            }

            return holder;
        }

        // A lit material already on the rider, so the throws render with the scene's pipeline
        private Material FindTemplate()
        {
            MeshRenderer[] renderers = _root.GetComponentsInChildren<MeshRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Material material = renderers[i].sharedMaterial;
                if (material != null && material.shader != null && material.shader.name == LitShader) return material;
            }

            return null;    // the factory falls back to the pipeline's lit shader
        }

        #endregion

        private static Float3 ToFloat3(Vector3 v) => new Float3(v.x, v.y, v.z);

        private static Vector3 ToVector3(Float3 f) => new Vector3(f.X, f.Y, f.Z);

        private static bool IsFinite(Vector3 v)
        {
            return !float.IsNaN(v.x) && !float.IsNaN(v.y) && !float.IsNaN(v.z)
                && !float.IsInfinity(v.x) && !float.IsInfinity(v.y) && !float.IsInfinity(v.z);
        }
    }
}

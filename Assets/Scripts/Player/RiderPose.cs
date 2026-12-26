using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Procedural;
using Shredsquatch.Tricks;

namespace Shredsquatch.Player
{
    /// <summary>
    /// What the rider is doing this frame, gathered from the gameplay components by RiderAnimator.
    /// </summary>
    public struct RiderPoseInput
    {
        public bool Grounded;
        public float SpeedKmh;
        public float Lean;          // SnowboardPhysics.LeanAngle in degrees, + = carving right
        public float Steer;         // -1..1
        public bool Tucking;
        public bool Braking;
        public bool Charging;       // holding jump on the ground
        public float Charge;        // 0..1, how big the jump would be (JumpRules.Share): the crouch's depth
        public float Spin;          // -1..1 spin input while airborne
        public GrabType Grab;       // grab being held, in the air or on a rail
        public bool Flipping;
        public float FlipAngle;     // degrees, + = frontflip
        public bool Grinding;
        public bool OnBox;          // sliding a park box: the feet are already on its deck
        public float Balance;       // -1..1 rail balance
        public bool Crashed;        // wiped out, tumbling or lying in the snow
        public bool Recovering;     // getting back up
        public WipeoutPhase Wipeout;    // CrashHandler.Phase; None with Crashed or Recovering set runs the solver's own clock
        public float WipeoutProgress;   // 0..1 through the wipeout's phase (CrashHandler.PhaseProgress)
        public TumblePlan Tumble;       // which way the body turns, how far and for how long (CrashHandler.Tumble)
        public float SlideSpeed;        // m/s the body slides over the snow while down: the flailing's strength
        public float GroundPitch;       // degrees the snow falls away ahead of the root (+ downhill): the body lies along it
        public bool Falling;        // dropping into a crevasse
        public bool Aiming;         // holding aim: the throwing arm (or the toy rifle) comes up
        public bool Rifle;          // aims and shoots a two-handed toy rifle instead of throwing
        public Vector3 AimDirection;    // where the rider looks (rig space, or view space with LookFromView); zero = straight ahead
        public bool LookFromView;   // AimDirection is relative to the first-person view, which glides after a heading snap
        public bool Switch;         // riding switch (SnowboardPhysics.RidingSwitch): right foot forward, the stance mirrored
        public float SwayRoll;      // degrees of landing sway (TrickController.SwayRoll), + toward the right; 0 = none
        public bool HoldsHat;       // the outfit's hat would blow off (RiderOutfitArt.HoldsHat): the left hand keeps it on at speed
    }

    /// <summary>
    /// A full-body rider pose. RigPosition/RigRotation place the body relative to the player root
    /// (the feet); every other point is in rig space: origin at the hips, +Z forward (the line of
    /// travel), +X right. The rider stands side-on: regular, the left foot forward and the chest
    /// turned towards the toe edge (+X); riding switch, the mirror image.
    /// </summary>
    public struct RiderPose
    {
        public Vector3 RigPosition;
        public Quaternion RigRotation;

        public Vector3 CameraPosition;
        public Quaternion CameraRotation;   // look offset; FirstPersonCamera's mouse look goes on top
        public float ViewYaw;               // degrees the first-person view still trails a heading snap (gliding back to 0)

        public Vector3 BoardPosition;
        public Quaternion BoardRotation;

        public Vector3 Pelvis;
        public Vector3 Neck;
        public Vector3 Head;

        public Vector3 HipLeft, KneeLeft, AnkleLeft;
        public Vector3 HipRight, KneeRight, AnkleRight;
        public Vector3 ShoulderLeft, ElbowLeft, HandLeft;
        public Vector3 ShoulderRight, ElbowRight, HandRight;

        public bool IsGrabbing;
        public Vector3 GrabPoint;           // where the held grab touches the board

        public Quaternion UpperBody;        // the torso's turn: hunch, twist and carving lean
        public Quaternion Hips;             // the legs' turn with the board
        public Quaternion HeadRotation;     // where the head faces
        public Quaternion WeaponRotation;   // the toy rifle in the right hand: +Z along the aim
        public float AimWeight;             // 0 = arms riding as usual, 1 = fully in the aiming pose

        public Quaternion FootLeft;         // the boots in their bindings: +Z heel to toe, +Y up off the board
        public Quaternion FootRight;
        public Vector3 KneeHintLeft;        // which way each knee bends, rig space
        public Vector3 KneeHintRight;
        public Vector3 ElbowHintLeft;       // which way each elbow bends, rig space
        public Vector3 ElbowHintRight;
        public Vector3 ReleasePoint;        // where a throw lets go of the ball this frame, rig space
        public float HatWeight;             // 1 = the left hand holds the hat on, 0 = it does what the ride wants of it
        public bool RightHandFree;          // it has nothing to do but keep his balance, so a cane can be in it
    }

    /// <summary>
    /// Turns gameplay state into a full-body rider pose over time: a side-on soft-knee stance
    /// (regular, or mirrored riding switch), carving, tuck, braking skid, jump charge and ollie
    /// pop, landing compression, grabs, spins, flips, boardslides, a sketchy landing's sway,
    /// wipeouts (a tumble with arms, legs, head and board flailing on springs, lying still on the
    /// snow, then getting up onto the knees, pushing up and standing) and dropping into a crevasse. On top of that the head turns to where the rider looks, and
    /// aiming, throwing and the toy rifle's recoil move the arms. Pure math with no scene access,
    /// so it can be unit tested; RiderAnimator applies the result to the rig's transforms.
    /// </summary>
    public class RiderPoseSolver
    {
        // Body proportions in metres for a ~1.8 m rider (the outfit models are built to the same
        // numbers). Heights are above the player root.
        public const float HipHeight = RiderProportions.HipHeight;
        public const float HipHalfWidth = RiderProportions.HipHalfWidth;
        public const float ThighLength = RiderProportions.ThighLength;
        public const float ShinLength = RiderProportions.ShinLength;
        public const float AnkleHeight = RiderProportions.AnkleHeight;              // above the board's centre
        public const float StanceHalfLength = RiderProportions.StanceHalfLength;    // feet either side of the board's centre
        public const float ShoulderHalfWidth = RiderProportions.ShoulderHalfWidth;
        public const float ShoulderHeight = RiderProportions.ShoulderHeight;        // above the hips
        public const float NeckHeight = RiderProportions.NeckHeight;
        public const float UpperArmLength = RiderProportions.UpperArmLength;
        public const float ForearmLength = RiderProportions.ForearmLength;          // elbow to the middle of the glove

        // Which way the elbows bend, upper-body space, with the hand raised (ElbowHint has them hang)
        public static readonly Vector3 ElbowHintLeft = new Vector3(-0.9f, -0.7f, -0.5f);
        public static readonly Vector3 ElbowHintRight = new Vector3(0.9f, -0.7f, -0.5f);

        // The bindings: each ankle sits this far from the board's middle line towards the heel
        // edge, so the boot (its middle RiderBodyArt.BootCentre towards the toes) is centred on
        // the board; each foot is turned this many degrees from straight across towards its end
        public const float BindingHeelward = RiderProportions.BindingHeelward;
        public const float BindingAngle = RiderProportions.BindingAngle;

        // The side-on stance, regular (left foot forward): degrees the chest and hips face round
        // from the line of travel towards the toe edge, and how much of the board's own turn (a
        // skid, a rail, a grab's tweak) each follows. Riding switch is the mirror image.
        private const float ChestStanceYaw = 60f;
        private const float HipsStanceYaw = 80f;
        private const float ChestBoardFollow = 0.75f;
        private const float HipsBoardFollow = 0.9f;
        private const float StanceYawRate = 10f;
        private const float BoardYawRate = 12f;
        private const float StanceWeightRate = 6f;      // a forward tumble squares the body up
        private const float KneeHintRate = 12f;
        private const float HunchHipShift = 0.25f;      // the hips go back as the chest bends over the toes
        private const float BrakeYaw = 32f;             // the skid, across the fall line (TrackProfile.SkidDegrees)
        private const float BrakeEdge = 12f;            // on the heel edge
        private const float GrindYaw = 80f;             // across the rail
        private const float SteerHandLift = 0.08f;
        private const float LandingHandLift = 0.35f;    // of a landing's give in the knees: the arms come down after the body

        // In the air the hands come up with the pop, then settle low and are never quite still
        private const float PopHandLift = 0.15f;        // metres...
        private const float PopHandPeak = 0.18f;        // ...the most of it this long after leaving the snow...
        private const float PopHandSpread = 0.17f;      // ...and mostly gone as long again after that
        private const float AirHandSway = 0.025f;
        private const float InViewHandLift = 0.23f;     // first person: the lead glove stays in the bottom of the view

        // Knees bend over the toes and a little towards the nose, the rear knee more: hip space,
        // regular (lead is the left leg). Riding switch both are mirrored onto the other leg.
        private static readonly Vector3 KneeHintLead = new Vector3(-0.2f, 0.1f, 1f);
        private static readonly Vector3 KneeHintRear = new Vector3(-0.35f, 0.1f, 1f);

        // The hands, upper-body space, regular: the lead (left) hand out over the nose, the rear
        // hand back over the tail. Riding switch they are mirrored onto the other hands.
        private static readonly Vector3 RideLead = new Vector3(-0.46f, 0.07f, 0.27f);
        private static readonly Vector3 RideRear = new Vector3(0.49f, 0.03f, 0.08f);
        private static readonly Vector3 TuckLead = new Vector3(-0.2f, 0.1f, 0.4f);
        private static readonly Vector3 TuckRear = new Vector3(0.12f, 0.05f, 0.36f);
        private static readonly Vector3 ChargeLead = new Vector3(-0.22f, 0.06f, 0.36f);
        private static readonly Vector3 ChargeRear = new Vector3(0.16f, 0.04f, 0.32f);
        private static readonly Vector3 BrakeLead = new Vector3(-0.46f, 0.18f, 0.34f);
        private static readonly Vector3 BrakeRear = new Vector3(0.42f, 0.16f, 0.28f);
        private static readonly Vector3 AirLead = new Vector3(-0.52f, 0.11f, 0.28f);
        private static readonly Vector3 AirRear = new Vector3(0.56f, 0.1f, 0.08f);
        private static readonly Vector3 SpinAcross = new Vector3(0.04f, 0.06f, 0.36f);    // the hand that goes ahead into a spin to the right...
        private static readonly Vector3 SpinBehind = new Vector3(0.33f, -0.04f, -0.31f);  // ...and the one that is left behind
        private static readonly Vector3 GrabFreeHand = new Vector3(0.72f, 0.46f, -0.16f); // right side, mirrored for the left: out and back
        private static readonly Vector3 RailHand = new Vector3(-0.56f, 0.2f, 0.3f);       // left, out to the side over a rail; mirrored for the right
        private static readonly Vector3 RailHandInView = new Vector3(-0.4f, 0.48f, 0.5f); // the same through his own eyes: held up where he sees them
        private static readonly Vector3 FlingHand = new Vector3(-0.45f, 0.75f, 0.15f);    // left, thrown up at the impact; mirrored for the right
        private static readonly Vector3 SprawlHand = new Vector3(-0.62f, 0.25f, 0.05f);   // left, sprawled on the snow

        // Throwing and aiming happen in aim space: the chest, turned (relative to the torso) to
        // face where the rider looks. Right hand unless noted; the throw's own path is ThrowSwing's.
        internal static readonly Vector3 RifleGrip = new Vector3(0.17f, 0.02f, 0.32f);      // low in the right of the view
        private static readonly Vector3 RifleFore = new Vector3(0.17f, -0.005f, 0.55f);    // left hand under the handguard
        private const float MinForeHand = 0.5f;         // of the way to RifleFore: never closer to the grip than this
        private const float ForeArmReach = (UpperArmLength + ForearmLength) * 0.97f;
        internal static readonly Vector3 RecoilKick = new Vector3(0f, 0.025f, -0.06f);
        private static readonly Vector3 PointHand = new Vector3(0f, -0.08f, 0.58f);     // left, from its shoulder: points where the ball is to go
        private static readonly Vector3 PulledHand = new Vector3(-0.4f, 0f, 0.02f);  // left, upper-body space: pulled in as the right comes over
        internal const float RecoilDuration = 0.14f;
        internal const float RecoilPitch = 10f;          // muzzle flip, degrees
        internal const float RifleHoldTime = 0.6f;       // the rifle stays up this long after a shot
        private const float AimTwistShare = 0.45f;      // how much of the aim the torso turns with
        private const float MaxAimTwist = 50f;
        internal const float MaxArmYaw = 110f;           // the arm's reach either side of the chest
        private const float AimHandRate = 30f;          // hands move quicker while aiming
        private const float SwingTwistShare = 0.75f;    // a throw turns the shoulders further, and fast
        private const float MaxSwingTwist = 58f;
        // Drawing the arm back turns the throwing shoulder away from the look. Side-on with the left foot
        // forward it is behind already; riding switch it is the front one, so the chest has to come right
        // round, and has less of a turn left for the throw itself
        private const float DrawnTwistShare = -0.12f;
        private const float DrawnTwistShareSwitch = 0.92f;
        private const float SwingTwistShareSwitch = 0.25f;
        private const float DrawnLean = 8f;             // degrees back, away from where the rider looks, with the arm drawn...
        private const float SwingLean = 15f;            // ...and after the ball as it is thrown
        private const float InViewRate = 10f;
        private const float PullRate = 22f;
        private const float SwingTwistRate = 20f;
        private const float TwistRate = 8f;
        internal const float HeadYawLimit = 80f;         // the neck's reach either side of the chest
        private const float HeadTurnSpeed = 720f;       // degrees a second: keeps up with the shoulders, but a look
                                                        // swung round behind turns the head over a moment
        private const float LookRate = 12f;
        private const float ViewSwingRate = 9f;         // the first-person view glides out of a heading snap

        // Deepest knee bend: how far folded legs pull hips and board together
        public const float MaxFold = 0.48f;

        // The camera follows only part of the upper body's hunch so the view stays up and ahead.
        // The torso and head are shadow-only, so the camera never sees itself sitting behind them.
        private const float CameraHunchFollow = 0.3f;

        private const float MaxDeltaTime = 0.05f;
        private const float MinLandingAirtime = 0.12f;      // shorter "landings" are bumps
        private const float HeadingSmoothThreshold = 30f;   // smaller corrections are steering clamps
        // Wipeouts (WipeoutRules gives the timing and the turn). The joints and the board rest this
        // far over the snow while down, the head further; springs make the limbs lag and flop.
        private const float FallbackKmh = 60f;              // the solver's own clock (Crashed with no Wipeout phase)
        private const float JointRest = 0.06f;
        private const float HeadRest = 0.13f;
        private const float RestFallRate = 20f;             // the body rises onto the snow at once and settles down onto it at this rate
        private const float RestReturnRate = 10f;           // riding again: what is left of the rest height goes at this rate
        private const float TumbleLegBend = 0.55f;          // never less in a tumble: with the board swung the legs would stretch
        private const float HandStiffness = 140f;
        private const float HandDamping = 9f;
        private const float HandKick = 2.5f;                // m/s each hand is flung at a bounce's touchdown, by the slide's speed share
        private const float LegStiffness = 110f;
        private const float LegDamping = 8f;
        private const float SwingStiffness = 90f;           // the board swinging about the bindings
        private const float SwingDamping = 6f;
        private const float MaxSwingPitch = 30f;
        private const float MaxSwingRoll = 25f;
        private const float NodStiffness = 120f;
        private const float NodDamping = 8f;
        private const float MaxNod = 35f;
        private const float SwingPerTurnRate = 1f / 25f;    // degrees of lag per degree a second of turn
        private const float KneelPitch = 62f;               // on hands and knees (plus half the slope)
        private const float CrouchPitch = 18f;              // pushed up into a crouch
        private const float StrapHop = 0.06f;               // the board's hop under the feet as the rider straps in
        private const float SeatPitch = -80f;               // slipped: sat back, the feet (and the board) out ahead...
        private const float SeatHunch = 60f;                // ...and the chest bent forward again, nearly upright
        private const float SeatLegBend = 0.62f;
        private const float SeatWobble = 7f;                // degrees from one side of the seat to the other
        private const float SeatFallRate = 24f;             // down onto the seat at once: a slip is too short to float in
        private static readonly Vector3 SeatWideHand = new Vector3(-0.66f, 0.46f, 0.12f);  // left, flung wide by the spin
        private static readonly Vector3 SeatHand = new Vector3(-0.42f, 0.06f, -0.1f);      // left, on the snow beside the seat
        private const float HeelsBack = 0.3f;               // metres the board goes back behind a squared-up body that is down
        public const float EdgeBite = 0.035f;               // a board on edge cuts this far into the snow; past it the body rides up onto the edge
        private const float GrindLift = 0.42f;              // board up on top of the rail
        private const float GrindRoll = 20f;                // the whole rider at the point of falling off a rail (degrees)...
        private const float GrindBoardRoll = 8f;            // ...the board under them on top of that...
        private const float GrindViewShare = 0.25f;         // ...and how much of the rider's roll the eyes follow
        public const float GrindFlail = 0.45f;              // tilted further than this (0..1) the arms circle...
        private const float GrindFlailReach = 0.22f;        // ...this wide (m) at the point of falling
        private const float BodyShiftPerDegree = 0.004f;
        private const float LandingNodPerMetre = 18f;
        private const float MaxChatter = 0.8f;              // degrees of board roll at top speed
        private const float FullTremble = 0.005f;           // m the hips shake, a jump held at its full charge
        private const float MinHeadClearance = 0.2f;        // eyes above the snow under the feet
        private const float HandRate = 14f;

        private readonly float _boardHeight;
        private readonly float _boardHalfLength;
        private readonly float _boardHalfWidth;
        private readonly float _eyeOffset;      // eyes above the hips

        // Smoothed pose channels
        private float _legBend;
        private float _groundBlend;
        private float _hunch;
        private float _twist;
        private float _bodyRoll;
        private float _balanceRoll;
        private float _grindLift;
        private bool _onBox;
        private float _deckRaise;
        private float _nod;
        private float _chatter;
        private float _tremble;
        private Vector3 _boardEuler;           // x: + = the leading end down; z: + = the rig's right edge up; y unused
        private Vector3 _boardOffset;
        private bool _switch;
        private float _stanceWeight;            // 1 side-on, 0 squared up (a forward tumble)
        private float _boardYaw;                // degrees from the line of travel: 180 riding switch
        private float _chestYaw;                // degrees the chest faces round from the line of travel
        private float _hipsYaw;
        private Vector3 _kneeHintLeft;          // hip space
        private Vector3 _kneeHintRight;
        private Vector3 _handLeft;              // upper-body space
        private Vector3 _handRight;
        private Vector3 _handLeftTarget;
        private Vector3 _handRightTarget;
        private bool _grabbing;
        private GrabStyle _grabStyle;

        // Aim, throw and shot layer
        private float _aimWeight;
        private float _lookYaw;                 // where the rider looks, degrees from the rig's forward (from the view's with _lookFromView)
        private float _lookPitch;               // + = down
        private bool _lookFromView;
        private float _headYaw;                 // the head's turn from the chest, degrees
        private float _headLook;                // the look from the chest last frame, so a look behind stays on its side
        private float _aimLook;                 // the same for the shoulders' aim turn
        private float _headWeight;              // the head follows the look except in a wipeout
        private float _throwTime;               // into the current throw, < 0 when not throwing
        private float _shotTime;                // into the current recoil, < 0 when none
        private float _sinceShot;
        private Vector3 _swingFrom;             // upper-body space: where the hand began the throw
        private bool _rifle;
        private bool _rightHandFree;

        // Impulses
        private DampedSpring _compression;
        private float _ollie;
        private float _airTime;                 // seconds off the snow
        private float _inView;                  // 1 = seen through the rider's own eyes, where the arms must keep to the view
        private float _throwLean;               // degrees the torso leans toward where the rider looks, for a throw
        private float _viewYawOffset;           // the first-person view still trailing a heading snap
        private float _flipAngle;
        private float _time;
        private float _lastLean;
        private bool _edgeCatchPending;

        // Wipeout
        private WipeoutPhase _wipe;             // the phase drawn this frame
        private float _wipeU;                   // progress through it
        private TumblePlan _tumble;
        private float _groundPitch;
        private bool _wasCrashed;               // the solver's own clock: Crashed and Recovering with no Wipeout phase
        private bool _wasRecovering;
        private float _fallbackTime;
        private TumblePlan _fallbackPlan;
        private Quaternion _crashRot = Quaternion.identity;
        private float _restLift;                // metres the rig is moved so the body lies on the snow
        private float _bounce;
        private int _bounceCount;               // touchdowns so far in this tumble
        private HatHold _hatHold;
        private Vector3 _handLeftShown;         // where the left hand is, with a hat to hold: upper-body space
        private Spring3 _handSpringLeft;        // upper-body space
        private Spring3 _handSpringRight;
        private DampedSpring _legSpring;
        private DampedSpring _swingPitch;       // degrees, the board's leading end down
        private DampedSpring _swingRoll;        // degrees, the rig's right edge up
        private DampedSpring _tumbleNod;        // degrees, the head nodding with the tumble
        private float _plantWeight;             // getting up: the hands pushing on the snow
        private float _swayRoll;
        private bool _onSnow;                   // riding on the snow: a board on edge rests on that edge

        public RiderPose Pose { get; private set; }

        public RiderPoseSolver(float eyeHeight = 1.6f, float boardHeight = 0.05f,
            float boardHalfLength = 0.75f, float boardHalfWidth = 0.15f)
        {
            _eyeOffset = eyeHeight - HipHeight;
            _boardHeight = boardHeight;
            _boardHalfLength = boardHalfLength;
            _boardHalfWidth = boardHalfWidth;
            Reset();
        }

        /// <summary>
        /// Snap to the standing pose and drop any impulse in progress (new run, respawn).
        /// </summary>
        /// <param name="ridingSwitch">Stand in the mirrored stance, right foot forward
        /// (SnowboardPhysics.RidingSwitch). A run starts regular.</param>
        public void Reset(bool ridingSwitch = false)
        {
            _switch = ridingSwitch;
            float stance = StanceSign;
            _stanceWeight = 1f;
            _boardYaw = ridingSwitch ? 180f : 0f;
            _chestYaw = stance * ChestStanceYaw;
            _hipsYaw = stance * HipsStanceYaw;
            _kneeHintLeft = ridingSwitch ? Mirror(KneeHintRear) : KneeHintLead;
            _kneeHintRight = ridingSwitch ? Mirror(KneeHintLead) : KneeHintRear;

            _legBend = 0.05f;
            _groundBlend = 1f;
            _hunch = 6f;
            _twist = 0f;
            _bodyRoll = 0f;
            _balanceRoll = 0f;
            _grindLift = 0f;
            _onBox = false;
            _deckRaise = 0f;
            _nod = 0f;
            _chatter = 0f;
            _tremble = 0f;
            _boardEuler = Vector3.zero;
            _boardOffset = Vector3.zero;
            Stance(RideLead, RideRear, out _handLeft, out _handRight);
            _handLeftTarget = _handLeft;
            _handRightTarget = _handRight;
            _handLeftShown = _handLeft;
            _hatHold.Reset();
            _grabbing = false;

            _aimWeight = 0f;
            _lookYaw = 0f;
            _lookPitch = 0f;
            _lookFromView = false;
            _headYaw = _headLook = _aimLook = -stance * ChestStanceYaw;   // looking down the line of travel
            _headWeight = 1f;
            _throwTime = -1f;
            _shotTime = -1f;
            _sinceShot = RifleHoldTime;
            _swingFrom = _handRight;

            _compression.Reset();
            _ollie = 0f;
            _airTime = 0f;
            _inView = 0f;
            _throwLean = 0f;
            _viewYawOffset = 0f;
            _flipAngle = 0f;
            _lastLean = 0f;
            _edgeCatchPending = false;

            _wasCrashed = false;
            _wasRecovering = false;
            _wipe = WipeoutPhase.None;
            _wipeU = 0f;
            _crashRot = Quaternion.identity;
            _restLift = 0f;
            _bounce = 0f;
            _bounceCount = 0;
            _legSpring.Reset();
            _swingPitch.Reset();
            _swingRoll.Reset();
            _tumbleNod.Reset();
            _plantWeight = 0f;
            _swayRoll = 0f;
            _onSnow = false;

            Pose = BuildPose(0f);
        }

        /// <summary>The rider popped off the ground: snap the tail and lift the nose (ollie).</summary>
        public void Jump()
        {
            _ollie = 1f;
        }

        /// <summary>Absorb a landing in the knees; more airtime compresses further.</summary>
        public void Land(float airTime)
        {
            if (airTime < MinLandingAirtime) return;
            _compression.Velocity += Mathf.Clamp(1.2f + airTime * 2.6f, 1.2f, 6.5f);
        }

        /// <summary>
        /// SnowboardPhysics snapped the heading, e.g. turning a landed 180 into riding switch.
        /// After a large snap the board, hips, chest and a chase-view look keep their place in
        /// the world (they turn back by the snap in rig space, then settle into the stance), and
        /// the first-person view glides round to the new line of travel instead of teleporting.
        /// Smaller snaps are steering clamps and are ignored.
        /// </summary>
        public void CorrectHeading(float deltaDegrees)
        {
            if (Mathf.Abs(deltaDegrees) < HeadingSmoothThreshold) return;
            float turn = Mathf.DeltaAngle(0f, deltaDegrees);
            _viewYawOffset = Mathf.DeltaAngle(0f, _viewYawOffset - turn);
            KeepViewInFront();
            _boardYaw = Mathf.DeltaAngle(0f, _boardYaw - turn);
            _chestYaw = Mathf.DeltaAngle(0f, _chestYaw - turn);
            _hipsYaw = Mathf.DeltaAngle(0f, _hipsYaw - turn);
            if (!_lookFromView) _lookYaw = Mathf.DeltaAngle(0f, _lookYaw - turn);
            _boardOffset = Quaternion.Euler(0f, -turn, 0f) * _boardOffset;
            _bodyRoll *= Mathf.Cos(turn * Mathf.Deg2Rad);
        }

        /// <summary>The board's edge caught: the wipeout that follows slams the rider sideways.</summary>
        public void EdgeCatch()
        {
            _edgeCatchPending = true;
        }

        /// <summary>
        /// An overarm throw with the right hand towards where the rider looks (ThrowSwing). The ball
        /// leaves the hand as the throw starts, so the hand whips over from behind the ear to let go at
        /// eye height, then follows through down to the far hip.
        /// </summary>
        public void Throw()
        {
            _throwTime = 0f;
            _swingFrom = _handRight;
        }

        /// <summary>The toy rifle's recoil: a short kick of both hands and the muzzle.</summary>
        public void Shoot()
        {
            _shotTime = 0f;
            _sinceShot = 0f;
        }

        /// <summary>True during the throwing arm's swing.</summary>
        public bool IsSwinging => _throwTime >= 0f;

        /// <summary>True while the solver draws the mirrored stance (right foot forward).</summary>
        public bool RidingSwitch => _switch;

        public RiderPose Step(in RiderPoseInput input, float deltaTime)
        {
            float dt = Mathf.Clamp(deltaTime, 0f, MaxDeltaTime);
            _time += dt;
            if (input.Switch != _switch) FlipStance();
            UpdateWipeout(input, dt);
            UpdateActions(input, dt);
            UpdateChannels(input, dt);

            _lastLean = input.Lean;
            _edgeCatchPending = false;

            Pose = BuildPose(dt);
            return Pose;
        }

        // The throw and shot timers, where the rider looks, and how far into the aiming pose they
        // are. A wipeout or a fall drops all of it.
        private void UpdateActions(in RiderPoseInput input, float dt)
        {
            // Where the rider looks: from the rig's forward, or, in first person, from the view's,
            // which glides out of a heading snap. Changing between the two keeps the look where it was.
            float lookInRig = LookYawInRig();
            _viewYawOffset = ProceduralAnimation.Damp(_viewYawOffset, 0f, ViewSwingRate, dt);
            if (input.LookFromView != _lookFromView)
            {
                _lookFromView = input.LookFromView;
                _lookYaw = _lookFromView ? Mathf.DeltaAngle(0f, lookInRig - _viewYawOffset) : lookInRig;
            }

            bool busy = _wipe != WipeoutPhase.None || input.Falling;
            if (busy)
            {
                _throwTime = -1f;
                _shotTime = -1f;
            }

            if (_throwTime >= 0f)
            {
                _throwTime += dt;
                if (_throwTime >= ThrowSwing.Duration) _throwTime = -1f;
            }

            if (_shotTime >= 0f)
            {
                _shotTime += dt;
                if (_shotTime >= RecoilDuration) _shotTime = -1f;
            }
            _sinceShot = Mathf.Min(_sinceShot + dt, RifleHoldTime + 1f);

            Vector3 look = input.AimDirection.sqrMagnitude > 0.000001f ? input.AimDirection.normalized : Vector3.forward;
            float yaw = Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg;
            float pitch = Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(look.y, -1f, 1f)) * Mathf.Rad2Deg, -70f, 70f);
            _lookYaw = DampAngle(_lookYaw, yaw, LookRate, dt);
            _lookPitch = ProceduralAnimation.Damp(_lookPitch, pitch, LookRate, dt);

            // The rifle stays up a moment after each shot, aimed or not
            _rifle = input.Rifle;
            bool rifleUp = _rifle && _sinceShot < RifleHoldTime;
            float aim = !busy && (input.Aiming || rifleUp) ? 1f : 0f;
            _aimWeight = ProceduralAnimation.Damp(_aimWeight, aim, aim > _aimWeight ? 14f : 8f, dt);
            _headWeight = ProceduralAnimation.Damp(_headWeight, _wipe != WipeoutPhase.None ? 0f : 1f, 6f, dt);

            // On a rail both arms are out for balance, and head over heels nobody holds a hat. The hand that
            // is not drawn in first person has nothing to hold there.
            bool turning = busy || input.Flipping || input.Grinding;
            bool leftFree = !turning && !input.LookFromView && !_rifle
                && (input.Grab == GrabType.None || GetGrabStyle(input.Grab, _switch).RightHand);
            _hatHold.Step(input.HoldsHat && leftFree, input.SpeedKmh, dt);

            // Down low or with the knees up, what is in the hand would be through a leg or the board
            _rightHandFree = !turning && !input.Tucking && input.Grab == GrabType.None && !(input.Charging && input.Charge > 0.5f);
        }

        /// <summary>
        /// Which part of a wipeout to draw: CrashHandler's phase when it gives one, else the solver's
        /// own clock for Crashed (a forward tumble at FallbackKmh, or onto the carving side after an
        /// edge catch, then lying still until Crashed ends) and Recovering (a get-up). Then the body's
        /// turn, its bounce and the springs the limbs and the board lag on.
        /// </summary>
        private void UpdateWipeout(in RiderPoseInput input, float dt)
        {
            WipeoutPhase was = _wipe;
            bool ownClock = input.Wipeout == WipeoutPhase.None;
            bool crashed = ownClock && input.Crashed;
            bool recovering = ownClock && !input.Crashed && input.Recovering;

            if (!ownClock)
            {
                _wipe = input.Wipeout;
                _wipeU = Clamp01(input.WipeoutProgress);
                _tumble = input.Tumble;
                if (!(_tumble.Seconds > 0f)) _tumble.Seconds = WipeoutRules.TumbleMinSeconds;
            }
            else if (crashed)
            {
                if (!_wasCrashed)
                {
                    int side = _edgeCatchPending ? (_lastLean >= 0f ? 1 : -1) : 0;
                    _fallbackPlan = WipeoutRules.PlanTumble(FallbackKmh, side, 1);
                    _fallbackTime = 0f;
                }
                _fallbackTime += dt;
                _tumble = _fallbackPlan;
                if (_fallbackTime < _tumble.Seconds)
                {
                    _wipe = WipeoutPhase.Tumble;
                    _wipeU = _fallbackTime / _tumble.Seconds;
                }
                else
                {
                    _wipe = WipeoutPhase.Settle;
                    _wipeU = Clamp01((_fallbackTime - _tumble.Seconds) / WipeoutRules.SettleSeconds);
                }
            }
            else if (recovering)
            {
                if (!_wasRecovering)
                {
                    _fallbackTime = 0f;
                    if (!_wasCrashed && was == WipeoutPhase.None) _fallbackPlan = WipeoutRules.PlanTumble(FallbackKmh, 0, 1);
                }
                _fallbackTime += dt;
                _tumble = _fallbackPlan;
                _wipe = WipeoutPhase.GetUp;
                _wipeU = Clamp01(_fallbackTime / WipeoutRules.GetUpSeconds);
            }
            else
            {
                _wipe = WipeoutPhase.None;
                _wipeU = 0f;
            }
            _wasCrashed = crashed;
            _wasRecovering = recovering;

            float pitch = input.GroundPitch;
            _groundPitch = float.IsNaN(pitch) ? 0f : Mathf.Clamp(pitch, -60f, 60f);

            // A new tumble: the springs start from where the hands are, still
            if (_wipe == WipeoutPhase.Tumble && was != WipeoutPhase.Tumble)
            {
                _bounceCount = 0;
                _handSpringLeft = new Spring3 { Value = _handLeftShown };
                _hatHold.Reset();
                _handSpringRight = new Spring3 { Value = _handRight };
                _legSpring.Value = Mathf.Max(_legBend, TumbleLegBend);
                _legSpring.Velocity = 0f;
            }

            float turnRate = 0f;   // degrees a second the body turns
            switch (_wipe)
            {
                case WipeoutPhase.Tumble:
                {
                    float u = _wipeU;
                    _crashRot = TumbleRotation(_tumble, u, _groundPitch);
                    _bounce = _tumble.Sink > 0f ? -WipeoutRules.Sink(u, _tumble.Sink)
                        : Slipped ? WipeoutRules.SlipBounce(u)
                        : WipeoutRules.Bounce(u, _tumble.Bounces);
                    turnRate = _tumble.Turn * 2f * (1f - u) / _tumble.Seconds;

                    // A touchdown between rolls flings the arms
                    int touchdowns = Mathf.Min(_tumble.Bounces - 1, Mathf.FloorToInt(u * _tumble.Bounces));
                    if (touchdowns > _bounceCount)
                    {
                        _bounceCount = touchdowns;
                        float kick = HandKick * WipeoutRules.SlideShare(u);
                        _handSpringLeft.Velocity += new Vector3(-0.6f, 0.75f, 0.3f) * kick;
                        _handSpringRight.Velocity += new Vector3(0.6f, 0.75f, 0.3f) * kick;
                    }
                    break;
                }
                case WipeoutPhase.Settle:
                    _crashRot = TumbleRotation(_tumble, 1f, _groundPitch);
                    _bounce = 0f;
                    break;
                case WipeoutPhase.GetUp:
                {
                    float u = _wipeU;
                    Quaternion pose = TumbleRotation(_tumble, 1f, _groundPitch);
                    // From the seat they come straight up over the board, not round onto their knees
                    if (!Slipped) pose = Quaternion.Slerp(pose, Quaternion.Euler(KneelPitch + 0.5f * _groundPitch, 0f, 0f), WipeoutRules.Knees(u));
                    pose = Quaternion.Slerp(pose, Quaternion.Euler(CrouchPitch, 0f, 0f), WipeoutRules.Push(u));
                    _crashRot = Quaternion.Slerp(pose, Quaternion.identity, WipeoutRules.Stand(u));
                    if (_tumble.Sink > 0f) _crashRot = Quaternion.Euler(0f, WipeoutRules.ShakeOff(u), 0f) * _crashRot;
                    _bounce = 0f;
                    break;
                }
                default:
                    _crashRot = Quaternion.Slerp(_crashRot, Quaternion.identity, 1f - Mathf.Exp(-8f * dt));
                    _bounce = 0f;
                    break;
            }

            // The board and the head lag the turn on their springs, then settle
            float lag = -turnRate * SwingPerTurnRate;
            bool rolling = _wipe == WipeoutPhase.Tumble && _tumble.Side != 0;
            bool pitching = _wipe == WipeoutPhase.Tumble && _tumble.Side == 0;
            _swingPitch.Step(pitching ? Mathf.Clamp(lag, -MaxSwingPitch, MaxSwingPitch) : 0f, SwingStiffness, SwingDamping, dt);
            _swingRoll.Step(rolling ? Mathf.Clamp(lag, -MaxSwingRoll, MaxSwingRoll) : 0f, SwingStiffness, SwingDamping, dt);
            _tumbleNod.Step(_wipe == WipeoutPhase.Tumble ? Mathf.Clamp(lag, -MaxNod, MaxNod) : 0f, NodStiffness, NodDamping, dt);
            _swingPitch.Value = Mathf.Clamp(_swingPitch.Value, -MaxSwingPitch, MaxSwingPitch);
            _swingRoll.Value = Mathf.Clamp(_swingRoll.Value, -MaxSwingRoll, MaxSwingRoll);
            _tumbleNod.Value = Mathf.Clamp(_tumbleNod.Value, -MaxNod, MaxNod);

            // Getting up the hands push on the snow, from the knees until halfway through the push up
            _plantWeight = _wipe == WipeoutPhase.GetUp && !Slipped
                ? WipeoutRules.Knees(_wipeU) * (1f - Clamp01((WipeoutRules.Push(_wipeU) - 0.5f) / 0.5f))
                : 0f;
        }

        /// <summary>
        /// The body's turn at tumble progress u: head over heels about the right axis (Side 0), or rolled
        /// onto a side about the forward axis with a little forward pitch; in the second half it comes
        /// to lie along the slope. In a dunk it does not turn; in a slip it sits down and goes round flat on
        /// the slope, wobbling.
        /// </summary>
        private static Quaternion TumbleRotation(in TumblePlan plan, float u, float groundPitch)
        {
            if (plan.Sink > 0f)
            {
                // Through the ice: upright and rocking in the water, then set down on hands and knees
                if (u >= 1f) return Quaternion.Euler(KneelPitch + 0.5f * groundPitch, 0f, 0f);
                float rock = Mathf.Sin(u * plan.Seconds * 7f);
                return Quaternion.Euler(-10f + 4f * rock, 0f, 7f * Mathf.Cos(u * plan.Seconds * 5f));
            }

            if (plan.Spin != 0f)
            {
                float sat = WipeoutRules.Sat(u);
                float wobble = SeatWobble * Mathf.Sin(u * 17f) * (1f - u) * sat;
                return Quaternion.Euler(groundPitch * sat, 0f, 0f)
                    * Quaternion.Euler(0f, plan.Spin * WipeoutRules.SpinShare(u), 0f)
                    * Quaternion.Euler(SeatPitch * sat, 0f, wobble);
            }

            float share = WipeoutRules.TurnShare(u);
            float lie = groundPitch * Mathf.SmoothStep(0f, 1f, (u - 0.5f) / 0.5f);
            if (plan.Side == 0) return Quaternion.Euler(plan.Turn * share + lie, 0f, 0f);
            return Quaternion.Euler(12f * share + lie, 0f, -plan.Turn * share);
        }

        // Slipped and spinning on the seat, or getting up from it
        private bool Slipped => _tumble.Spin != 0f;

        private static float Clamp01(float v) => v > 0f ? (v < 1f ? v : 1f) : 0f;   // NaN reads as 0

        private void UpdateChannels(in RiderPoseInput input, float dt)
        {
            bool airborne = !input.Grounded && !input.Grinding;
            _airTime = airborne ? _airTime + dt : 0f;
            _inView = ProceduralAnimation.Damp(_inView, input.LookFromView ? 1f : 0f, InViewRate, dt);
            float speedRatio = Mathf.Clamp01(input.SpeedKmh / 120f);
            float stance = StanceSign;

            float legBend;
            float hunch;
            float twist = 0f;
            float bodyRoll = 0f;
            float nod = 0f;
            float stanceYaw = 0f;                   // the board's turn away from its stance, degrees (+ = nose round to the right)
            Vector3 boardEuler = Vector3.zero;      // x: the leading end down; z: the rig's right edge up
            Vector3 boardOffset = Vector3.zero;
            Vector3 handLeft;
            Vector3 handRight;

            bool down = _wipe == WipeoutPhase.Tumble || _wipe == WipeoutPhase.Settle;
            bool gettingUp = _wipe == WipeoutPhase.GetUp;
            if (down)
            {
                // Tumbling: arms thrown up, then flailing, then sprawled as the slide stops; the legs
                // kick on their springs (TumbleLegBend at least, or they would stretch past the board)
                legBend = 0.6f;
                hunch = 10f;
                // Squared up, the feet go back behind the body (the heels toward the seat), so lying face
                // down the bent knees rest on the snow under the hips instead of propping them up
                if (!Slipped) boardOffset = new Vector3(0f, 0f, -HeelsBack * (1f - _stanceWeight));
                if (_wipe == WipeoutPhase.Tumble)
                {
                    float u = _wipeU;
                    float t = u * _tumble.Seconds;
                    legBend = TumbleLegBend + 0.25f * Mathf.Abs(Mathf.Sin(2f * Mathf.PI * 1.7f * t));
                    Vector3 flailLeft = new Vector3(-0.5f, 0.45f, 0.1f)
                        + new Vector3(0.25f * Mathf.Sin(t * 11f), 0.25f * Mathf.Cos(t * 9f), 0.15f * Mathf.Sin(t * 7f));
                    Vector3 flailRight = new Vector3(0.5f, 0.45f, 0.1f)
                        + new Vector3(0.25f * Mathf.Sin(t * 10f + 1.3f), 0.25f * Mathf.Cos(t * 8f + 0.7f), 0.15f * Mathf.Sin(t * 6f));
                    float flail = Mathf.SmoothStep(0f, 1f, u / 0.2f);
                    float sprawl = Mathf.SmoothStep(0f, 1f, (u - 0.6f) / 0.4f);
                    handLeft = Vector3.Lerp(Vector3.Lerp(FlingHand, flailLeft, flail), SprawlHand, sprawl);
                    handRight = Vector3.Lerp(Vector3.Lerp(Mirror(FlingHand), flailRight, flail), Mirror(SprawlHand), sprawl);
                    if (_tumble.Sink > 0f)
                    {
                        // In the water: both arms up out of it, paddling
                        float paddle = 0.16f * Mathf.Sin(t * 12f);
                        handLeft = FlingHand + new Vector3(0f, paddle, 0.1f);
                        handRight = Mirror(FlingHand) + new Vector3(0f, -paddle, 0.1f);
                    }
                }
                else
                {
                    handLeft = SprawlHand;
                    handRight = Mirror(SprawlHand);
                }

                if (Slipped)
                {
                    // Sat with the legs out ahead and the chest nearly upright over them, the arms flung wide by
                    // the spin and wheeling, then down beside the seat to stop
                    float u = _wipe == WipeoutPhase.Tumble ? _wipeU : 1f;
                    float t = u * _tumble.Seconds;
                    float sat = WipeoutRules.Sat(u);
                    float going = 1f - WipeoutRules.Push(u);
                    legBend = Mathf.Lerp(0.6f, SeatLegBend, sat);
                    hunch = Mathf.Lerp(0f, SeatHunch, sat);
                    Vector3 wheel = new Vector3(0f, 0.16f * Mathf.Sin(t * 19f), 0.12f * Mathf.Cos(t * 19f)) * going;
                    handLeft = Vector3.Lerp(FlingHand, Vector3.Lerp(SeatHand, SeatWideHand, going), sat) + wheel;
                    handRight = Vector3.Lerp(Mirror(FlingHand), Vector3.Lerp(Mirror(SeatHand), Mirror(SeatWideHand), going), sat) - wheel;
                }
            }
            else if (gettingUp)
            {
                // Onto the knees, push up off the hands into a crouch, stand side-on: the hands come off
                // the snow (RiderPose plants them) and swing forward, then out over the nose and tail
                float u = _wipeU;
                float push = WipeoutRules.Push(u);
                float stand = WipeoutRules.Stand(u);
                legBend = 0.6f;
                hunch = Mathf.Lerp(Mathf.Lerp(Slipped ? SeatHunch : 10f, 20f, WipeoutRules.Knees(u)), 6f, stand);
                Stance(ChargeLead, ChargeRear, out Vector3 chargeLeft, out Vector3 chargeRight);
                Stance(RideLead, RideRear, out Vector3 rideLeft, out Vector3 rideRight);
                handLeft = Vector3.Lerp(Vector3.Lerp(SprawlHand, chargeLeft, push), rideLeft, stand);
                handRight = Vector3.Lerp(Vector3.Lerp(Mirror(SprawlHand), chargeRight, push), rideRight, stand);
            }
            else if (input.Grinding)
            {
                // Boardslide: the board across the rail or box with the toes down the hill, the
                // hips turned most of the way with it and the shoulders square to the line of
                // travel, arms out wide against the wobble
                legBend = 0.3f;
                hunch = 6f;
                stanceYaw = -stance * GrindYaw;

                // Leaning over the side the meter's marker is on (+ the left): that side's hand drops,
                // the other flies up, and near the fall both go round and round
                boardEuler.z = input.Balance * GrindBoardRoll;
                float flail = Mathf.InverseLerp(GrindFlail, 1f, Mathf.Abs(input.Balance)) * GrindFlailReach * Mathf.Sign(input.Balance);
                float round = _time * 15f;
                var circle = new Vector3(0f, Mathf.Sin(round), Mathf.Cos(round)) * flail;
                var tip = new Vector3(-0.06f * Mathf.Abs(input.Balance), 0f, 0f);
                var drop = new Vector3(0f, 0.2f * input.Balance, 0f);
                Vector3 wide = Vector3.Lerp(RailHand, RailHandInView, _inView) + tip;
                handLeft = wide - drop + circle;
                handRight = Mirror(wide) + drop - circle;

                if (input.Charging)
                {
                    // Winding up an ollie off a box deck (a rail ollies the moment jump is pressed)
                    float charge = Mathf.Clamp01(input.Charge);
                    legBend = Mathf.Lerp(0.3f, 0.75f, charge);
                    hunch = 6f + 12f * charge;
                }
            }
            else if (airborne)
            {
                // Soft knees, the hands low and quiet over the nose and the tail once the pop has
                // thrown them up, drifting a little, each in its own time
                legBend = 0.3f;
                hunch = 8f;
                float since = (_airTime - PopHandPeak) / PopHandSpread;
                float pop = PopHandLift * Mathf.Exp(-since * since);
                float sway = AirHandSway * Mathf.Clamp01(_airTime / 0.4f);
                var leadDrift = new Vector3(0f, pop + sway * Mathf.Sin(_time * 4.4f) + InViewHandLift * _inView, 0.5f * sway * Mathf.Cos(_time * 3.1f));
                var rearDrift = new Vector3(0f, 0.8f * pop - sway * Mathf.Sin(_time * 4.4f + 0.6f), -0.5f * sway * Mathf.Cos(_time * 3.1f));
                Stance(AirLead + leadDrift, AirRear + rearDrift, out handLeft, out handRight);

                float spin = Mathf.Clamp(input.Spin, -1f, 1f);
                if (Mathf.Abs(spin) > 0.1f)
                {
                    // Lead with the shoulders: the front arm goes low across the belly, the back arm hangs behind
                    float side = Mathf.Sign(spin);
                    float amount = Mathf.Abs(spin);
                    Vector3 lead = side > 0f ? SpinAcross : Mirror(SpinAcross);
                    Vector3 trail = side > 0f ? SpinBehind : Mirror(SpinBehind);
                    twist = 30f * spin;
                    legBend = 0.4f;

                    if (side > 0f)
                    {
                        handLeft = Vector3.Lerp(handLeft, lead, amount);
                        handRight = Vector3.Lerp(handRight, trail, amount);
                    }
                    else
                    {
                        handRight = Vector3.Lerp(handRight, lead, amount);
                        handLeft = Vector3.Lerp(handLeft, trail, amount);
                    }
                }

                if (input.Flipping)
                {
                    // Tucked into a ball, hands on the shins
                    legBend = 0.85f;
                    hunch = 30f;
                    handLeft = new Vector3(-0.16f, 0f, 0.32f);
                    handRight = new Vector3(0.16f, 0f, 0.32f);
                }
            }
            else
            {
                // Riding: soft knees, lower and more forward as speed builds, on edge into carves
                legBend = 0.05f + 0.12f * speedRatio;
                hunch = 6f + 6f * speedRatio;
                bodyRoll = input.Lean * 0.25f;
                boardEuler.z = -input.Lean * 0.8f;

                // Lead hand out over the nose, rear hand back over the tail; the arm on the
                // outside of the turn rises. After a landing both come down a moment after the body
                var lift = new Vector3(0f, SteerHandLift * Mathf.Clamp(input.Steer, -1f, 1f) * stance, 0f);
                var give = new Vector3(0f, LandingHandLift * Mathf.Clamp(_compression.Value, 0f, 0.4f), 0f);
                Stance(RideLead + lift + give, RideRear - lift + give, out handLeft, out handRight);

                if (input.Charging)
                {
                    // Sinking into the knees, deeper the longer jump is held
                    float charge = Mathf.Clamp01(input.Charge);
                    legBend = Mathf.Lerp(0.3f, 0.8f, charge);
                    hunch = 12f + 10f * charge;
                    Stance(ChargeLead, ChargeRear, out handLeft, out handRight);
                }
                else if (input.Tucking)
                {
                    legBend = 0.5f;
                    hunch = 28f;
                    Stance(TuckLead, TuckRear, out handLeft, out handRight);
                }
                else if (input.Braking)
                {
                    // Heelside skid: the board turned across the fall line with the toes down the
                    // hill, dug in on the heel edge, weight back
                    legBend = 0.32f;
                    hunch = -8f;
                    stanceYaw = -stance * BrakeYaw;
                    boardEuler.z += stance * BrakeEdge;
                    Stance(BrakeLead + new Vector3(0f, InViewHandLift * _inView, 0f), BrakeRear, out handLeft, out handRight);
                }
            }

            if (input.Falling && _wipe == WipeoutPhase.None)
            {
                // Dropping into a crevasse: arms thrown up and flailing, knees up, leaning back
                float t = _time;
                legBend = 0.35f;
                hunch = -6f;
                handLeft = new Vector3(-0.38f, 0.78f, 0.12f)
                    + new Vector3(0.12f * Mathf.Sin(t * 13f), 0.1f * Mathf.Cos(t * 11f), 0.1f * Mathf.Sin(t * 9f));
                handRight = new Vector3(0.38f, 0.78f, 0.12f)
                    + new Vector3(0.12f * Mathf.Sin(t * 12f + 1.1f), 0.1f * Mathf.Cos(t * 10f + 0.4f), 0.1f * Mathf.Sin(t * 8f));
            }

            _grabbing = (airborne || input.Grinding) && _wipe == WipeoutPhase.None && !input.Falling && input.Grab != GrabType.None;
            if (_grabbing)
            {
                _grabStyle = GetGrabStyle(input.Grab, _switch);

                // In the air the knees come up to the chest; on a rail the board stays down, so squat
                legBend = Mathf.Max(legBend, airborne ? 0.95f : 0.6f);
                hunch = Mathf.Max(hunch, _grabStyle.Hunch);
                boardEuler.x += _grabStyle.BoardTweak.x;
                boardEuler.z += _grabStyle.BoardTweak.z;
                stanceYaw += _grabStyle.BoardTweak.y;
                if (airborne) boardOffset += _grabStyle.BoardOffset;
                // On a rail, keep half an eye on the rail ahead
                nod = airborne ? _grabStyle.Nod : _grabStyle.Nod * 0.5f;

                if (_grabStyle.RightHand) handLeft = Mirror(GrabFreeHand);
                else handRight = GrabFreeHand;
            }

            // Side-on: the chest and hips face round towards the toe edge and follow part of the
            // board's own turn. A head-over-heels tumble squares the body up, and getting up turns it
            // back side-on as it stands, in the stance it rode.
            float stanceTarget = 1f;
            if (_tumble.Side == 0 && down) stanceTarget = 0f;
            else if (_tumble.Side == 0 && gettingUp) stanceTarget = WipeoutRules.Stand(_wipeU);
            _stanceWeight = ProceduralAnimation.Damp(_stanceWeight, stanceTarget, StanceWeightRate, dt);
            float chestTarget = stance * ChestStanceYaw * _stanceWeight + ChestBoardFollow * stanceYaw;
            float hipsTarget = stance * HipsStanceYaw * _stanceWeight + HipsBoardFollow * stanceYaw;

            // Aiming turns the shoulders part of the way from the stance towards the look; an arm drawn
            // back to throw turns them away from it, and the throw brings them round, quickly
            float fromChest = KeepSide(Mathf.DeltaAngle(chestTarget, LookYawInRig()), _aimLook);
            _aimLook = fromChest;
            float aimTurn = Mathf.Max(_aimWeight, IsSwinging ? 1f : 0f);
            if (aimTurn > 0f)
            {
                // The rifle is held ahead, and so is what is thrown where it has to stay in view
                float drawn = _rifle ? 0f : 1f - _inView;
                float share = IsSwinging ? Mathf.Lerp(SwingTwistShare, _switch ? SwingTwistShareSwitch : SwingTwistShare, drawn)
                    : Mathf.Lerp(AimTwistShare, _switch ? DrawnTwistShareSwitch : DrawnTwistShare, drawn);
                float most = Mathf.Lerp(MaxAimTwist, MaxSwingTwist, drawn);
                twist += Mathf.Clamp(fromChest * share, -most, most) * aimTurn;
            }
            float throwing = _rifle ? 0f : ThrowSwing.Lean(_throwTime, _aimWeight) * (1f - _inView);
            _throwLean = ProceduralAnimation.Damp(_throwLean, throwing * (throwing > 0f ? SwingLean : DrawnLean),
                IsSwinging ? SwingTwistRate : InViewRate, dt);

            _legBend = ProceduralAnimation.Damp(_legBend, legBend, 12f, dt);
            if (down)
            {
                // The legs kick on a spring, never straighter than TumbleLegBend
                _legSpring.Step(legBend, LegStiffness, LegDamping, dt);
                _legBend = Mathf.Clamp(_legSpring.Value, TumbleLegBend, 1f);
            }
            else if (gettingUp)
            {
                // Knees right up, then a crouch, then the riding stance's soft knees
                float u = _wipeU;
                float bend = Mathf.Lerp(Slipped ? SeatLegBend : 0.6f, 1f, WipeoutRules.Knees(u));
                bend = Mathf.Lerp(bend, 0.75f, WipeoutRules.Push(u));
                _legBend = Mathf.Lerp(bend, 0.15f, WipeoutRules.Stand(u));
            }
            float groundTarget = input.Grounded || input.Grinding ? 1f : 0f;
            _groundBlend = ProceduralAnimation.Damp(_groundBlend, groundTarget, groundTarget > _groundBlend ? 30f : 8f, dt);
            _hunch = ProceduralAnimation.Damp(_hunch, hunch, 9f, dt);
            _twist = ProceduralAnimation.Damp(_twist, twist, IsSwinging ? SwingTwistRate : TwistRate, dt);
            _bodyRoll = ProceduralAnimation.Damp(_bodyRoll, bodyRoll, 8f, dt);
            _nod = ProceduralAnimation.Damp(_nod, nod, 10f, dt);
            _boardEuler = ProceduralAnimation.Damp(_boardEuler, boardEuler, 12f, dt);
            _boardOffset = ProceduralAnimation.Damp(_boardOffset, boardOffset, 12f, dt);
            // Squared up, the board turns across under the feet (toe edge ahead), so lying face down it
            // lies on its edge across the slope instead of standing on end in the snow
            _boardYaw = DampAngle(_boardYaw, stanceYaw + (_switch ? 180f : 0f) - stance * 90f * (1f - _stanceWeight),
                BoardYawRate, dt);
            _chestYaw = DampAngle(_chestYaw, chestTarget, StanceYawRate, dt);
            _hipsYaw = DampAngle(_hipsYaw, hipsTarget, StanceYawRate, dt);
            _kneeHintLeft = ProceduralAnimation.Damp(_kneeHintLeft, _switch ? Mirror(KneeHintRear) : KneeHintLead, KneeHintRate, dt);
            _kneeHintRight = ProceduralAnimation.Damp(_kneeHintRight, _switch ? Mirror(KneeHintLead) : KneeHintRear, KneeHintRate, dt);
            // Rails are triggers passed through at snow level, so the board climbs onto them;
            // a box's deck is already under the feet
            bool onRail = input.Grinding && !input.OnBox;
            _grindLift = ProceduralAnimation.Damp(_grindLift, onRail ? GrindLift : 0f, 12f, dt);
            _onBox = input.Grinding && input.OnBox;
            _balanceRoll = ProceduralAnimation.Damp(_balanceRoll, input.Grinding ? input.Balance * GrindRoll : 0f, 10f, dt);
            bool riding = input.Grounded && !input.Grinding && _wipe == WipeoutPhase.None;
            _onSnow = riding;
            _swayRoll = _wipe == WipeoutPhase.None && !float.IsNaN(input.SwayRoll) ? Mathf.Clamp(input.SwayRoll, -45f, 45f) : 0f;
            _chatter = ProceduralAnimation.Damp(_chatter, riding ? speedRatio * speedRatio * MaxChatter : 0f, 10f, dt);

            // The legs tremble once the jump is as big as it gets: the only sign of it besides the tick
            bool full = input.Charging && input.Charge >= 1f && input.Grounded && _wipe == WipeoutPhase.None;
            _tremble = ProceduralAnimation.Damp(_tremble, full ? FullTremble : 0f, 14f, dt);
            _handLeftTarget = handLeft;
            _handRightTarget = handRight;

            _compression.Step(0f, 180f, 18f, dt);
            _ollie = ProceduralAnimation.Damp(_ollie, 0f, 7f, dt);

            if (input.Flipping && _wipe == WipeoutPhase.None)
            {
                // Follow the trick's real rotation so the view flips exactly as scored
                _flipAngle = input.FlipAngle;
            }
            else
            {
                // Landed (or bailed): settle the nearest way back to upright
                _flipAngle = ProceduralAnimation.Damp(Mathf.DeltaAngle(0f, _flipAngle), 0f, 10f, dt);
            }
        }

        private RiderPose BuildPose(float dt)
        {
            var pose = new RiderPose();
            float stance = StanceSign;

            // Bent legs lower the hips on the ground and lift the board in the air; landing
            // compression always comes out of the hips so the board stays on the snow
            float legFold = _legBend * MaxFold;
            float compression = Mathf.Clamp(_compression.Value, -0.05f, MaxFold + 0.04f - legFold)
                + _tremble * Mathf.Sin(_time * 58f);
            float hipDrop = legFold * _groundBlend + compression;
            float fold = legFold + compression;

            // A wipeout's turn goes in front of the rest, so a 450 degree roll or an 800 degree
            // somersault never meets a gimbal; the sway rolls toward its side (+ the right)
            pose.RigPosition = new Vector3(0f, HipHeight - hipDrop + _grindLift + _restLift + _bounce, 0f);
            pose.RigRotation = _crashRot * Quaternion.Euler(_flipAngle, 0f, _balanceRoll - _swayRoll);

            // Board, with a little edge chatter at speed while it's on the snow. Its nose points
            // down the line of travel regular and back up it riding switch; the pitch is kept for
            // the leading end and the roll for the rig's right edge, so switch flips both signs.
            float chatter = _chatter * (Mathf.Sin(_time * 41f) * 0.6f + Mathf.Sin(_time * 23f + 1.7f) * 0.4f);
            // In a wipeout the board swings about the bindings on its springs, and hops under the feet
            // as the rider straps in
            float strap = _wipe == WipeoutPhase.GetUp ? StrapHop * WipeoutRules.Strap(_wipeU) : 0f;
            pose.BoardPosition = new Vector3(0f, _boardHeight - HipHeight + fold + strap, 0f) + _boardOffset;
            pose.BoardRotation = Quaternion.Euler(stance * (_boardEuler.x + _swingPitch.Value - 24f * _ollie), _boardYaw,
                stance * (_boardEuler.z + _swingRoll.Value) + chatter);

            // A box deck is solid: when a grab tweak or the balance lean tips the board, rest its
            // lowest edge on the deck (a nose or tail press) rather than burying that end. On the snow
            // a board on edge cuts EdgeBite into it; carved deeper, the body rides up onto the edge.
            // Rise at once so it never clips; ease back down afterwards so it never drops with a jolt.
            float deckRaise = 0f;
            if (_onBox || _onSnow)
            {
                float lowest = float.MaxValue;
                for (int corner = 0; corner < 4; corner++)
                {
                    var offset = new Vector3(
                        (corner & 1) == 0 ? -_boardHalfWidth : _boardHalfWidth,
                        0f,
                        (corner & 2) == 0 ? -_boardHalfLength : _boardHalfLength);
                    lowest = Mathf.Min(lowest, (pose.RigRotation * (pose.BoardPosition + pose.BoardRotation * offset)).y);
                }
                deckRaise = _onBox
                    ? Mathf.Max(0f, _boardHeight - (pose.RigPosition.y + lowest))
                    : Mathf.Max(0f, -EdgeBite - (pose.RigPosition.y + lowest));
            }
            _deckRaise = Mathf.Max(deckRaise, ProceduralAnimation.Damp(_deckRaise, deckRaise, 12f, dt));
            pose.RigPosition.y += _deckRaise;

            // Upper body: side-on, bent from the hips over the toe edge, and leaning into carves.
            // The hips go back over the heels as the chest bends forward.
            Quaternion chestTurn = Quaternion.Euler(0f, _chestYaw, 0f);
            Quaternion upper = Quaternion.Euler(0f, 0f, -_bodyRoll)
                               * Quaternion.Euler(0f, _chestYaw + _twist, 0f)
                               * Quaternion.Euler(_hunch, 0f, 0f);
            // A throw's lean is the whole torso's, to or from where the rider looks. The ball does not
            // feel it: where that starts from is worked out from the torso without
            Quaternion straight = upper;
            if (Mathf.Abs(_throwLean) > 0.01f)
            {
                float lookYawNow = LookYawInRig();
                upper = Quaternion.Euler(0f, lookYawNow, 0f) * Quaternion.Euler(_throwLean, 0f, 0f) * Quaternion.Euler(0f, -lookYawNow, 0f) * upper;
            }
            Vector3 pelvis = new Vector3(_bodyRoll * BodyShiftPerDegree, 0f, 0f)
                             - chestTurn * new Vector3(0f, 0f, HunchHipShift * Mathf.Sin(_hunch * Mathf.Deg2Rad));
            pose.Pelvis = pelvis;
            pose.Neck = pelvis + upper * new Vector3(0f, NeckHeight, 0f);
            pose.Head = pelvis + upper * new Vector3(0f, _eyeOffset - 0.02f, 0.02f);

            // The eyes follow part of the hunch (over the toes) and of the lean. The view looks
            // down the line of travel, trailing a heading snap until it has glided round.
            Quaternion cameraLean = Quaternion.Euler(0f, 0f, -_bodyRoll * CameraHunchFollow)
                                    * chestTurn * Quaternion.Euler(_hunch * CameraHunchFollow, 0f, 0f) * Quaternion.Inverse(chestTurn);
            pose.CameraPosition = pelvis + cameraLean * new Vector3(0f, _eyeOffset, 0.04f);
            // On a rail the body rolls a good deal further than the view should
            pose.CameraRotation = Quaternion.Euler(0f, 0f, -_balanceRoll * (1f - GrindViewShare))
                                  * Quaternion.Euler(0f, _viewYawOffset, 0f)
                                  * Quaternion.Euler(_nod + compression * LandingNodPerMetre, 0f, 0f);
            pose.ViewYaw = _viewYawOffset;

            // On the ground, keep the head out of the snow while tumbling or rolling a botched
            // flip upright (upside down, the eyes are well below the hips)
            float headHeight = pose.RigPosition.y + (pose.RigRotation * pose.CameraPosition).y;
            if (headHeight < MinHeadClearance && _wipe == WipeoutPhase.None)
            {
                pose.RigPosition.y += (MinHeadClearance - headHeight) * _groundBlend;
            }

            // Legs: the hips turn most of the way round with the stance and the feet stay in their
            // bindings, the left at the board's nose end (in front regular, behind riding switch)
            Quaternion hips = Quaternion.Euler(0f, _hipsYaw, 0f);
            pose.Hips = hips;
            pose.UpperBody = upper;
            pose.HipLeft = pelvis + hips * new Vector3(-HipHalfWidth, -0.03f, 0f);
            pose.HipRight = pelvis + hips * new Vector3(HipHalfWidth, -0.03f, 0f);
            Vector3 ankleLeft = pose.BoardPosition + pose.BoardRotation * new Vector3(-BindingHeelward, AnkleHeight, StanceHalfLength);
            Vector3 ankleRight = pose.BoardPosition + pose.BoardRotation * new Vector3(-BindingHeelward, AnkleHeight, -StanceHalfLength);
            pose.KneeHintLeft = hips * _kneeHintLeft;
            pose.KneeHintRight = hips * _kneeHintRight;
            pose.KneeLeft = ProceduralAnimation.SolveTwoBone(pose.HipLeft, ankleLeft, ThighLength, ShinLength,
                pose.KneeHintLeft, out pose.AnkleLeft);
            pose.KneeRight = ProceduralAnimation.SolveTwoBone(pose.HipRight, ankleRight, ThighLength, ShinLength,
                pose.KneeHintRight, out pose.AnkleRight);
            // Each boot across the board, toes to the toe edge, turned a little towards its own end
            pose.FootLeft = pose.BoardRotation * Quaternion.Euler(0f, 90f - BindingAngle, 0f);
            pose.FootRight = pose.BoardRotation * Quaternion.Euler(0f, 90f + BindingAngle, 0f);

            // Arms: a grabbing hand reaches for its spot on the board
            Vector3 handLeftTarget = _handLeftTarget;
            Vector3 handRightTarget = _handRightTarget;
            pose.IsGrabbing = _grabbing;
            if (_grabbing)
            {
                pose.GrabPoint = pose.BoardPosition + pose.BoardRotation * _grabStyle.GrabPoint;
                Vector3 grabLocal = Quaternion.Inverse(upper) * (pose.GrabPoint - pelvis);
                if (_grabStyle.RightHand) handRightTarget = grabLocal;
                else handLeftTarget = grabLocal;
            }

            // Where the rider looks, seen from the torso: the head turns to it (within a neck's
            // reach) and so does the throwing arm. Side-on, looking down the line of travel is
            // already well round from the chest; a look round behind stays on its side.
            Vector3 look = Quaternion.Euler(_lookPitch, LookYawInRig(), 0f) * Vector3.forward;
            Quaternion armAim = ArmAim(Quaternion.Inverse(upper) * look, _headLook, out float lookYaw, out float lookPitch);
            _headLook = lookYaw;
            // Riding, the head only half follows a look up or down (the chase camera looks down
            // at the rider); taking aim, it follows all the way
            float headPitch = lookPitch * Mathf.Lerp(0.5f, 1f, _aimWeight);
            _headYaw = Mathf.MoveTowards(_headYaw, Mathf.Clamp(lookYaw, -HeadYawLimit, HeadYawLimit), HeadTurnSpeed * dt);
            Quaternion headLook = Quaternion.Euler(Mathf.Clamp(headPitch, -40f, 45f), _headYaw, 0f);
            pose.HeadRotation = upper * Quaternion.Slerp(Quaternion.identity, headLook, _headWeight)
                                * Quaternion.Euler(_tumbleNod.Value, 0f, 0f);
            pose.ReleasePoint = pelvis + straight * (ThrowSwing.AimChest
                + ArmAim(Quaternion.Inverse(straight) * look, lookYaw, out _, out _) * ThrowSwing.Release);

            // Aiming draws the right hand back ready to throw, the left pointing the way (or has both
            // hands on the toy rifle), over whatever the arms were doing; a grab with the right lets go
            float kick = _shotTime >= 0f ? ProceduralAnimation.Envelope(_shotTime, 0.02f, 0.04f, RecoilDuration) : 0f;
            float handRate = HandRate;
            bool leftHandGrabbing = _grabbing && !_grabStyle.RightHand;
            if (_aimWeight > 0.001f)
            {
                Vector3 recoil = RecoilKick * kick;
                Vector3 hold = _rifle ? ThrowSwing.AimChest + armAim * (RifleGrip + recoil) : ThrowSwing.Ready(armAim, _inView);
                handRightTarget = Vector3.Lerp(handRightTarget, hold, _aimWeight);
                if (_rifle && !leftHandGrabbing)
                {
                    handLeftTarget = Vector3.Lerp(handLeftTarget, ForeHand(hold, armAim), _aimWeight);
                }
                else if (!leftHandGrabbing)
                {
                    Vector3 point = new Vector3(-ShoulderHalfWidth, ShoulderHeight, 0f) + armAim * PointHand;
                    handLeftTarget = Vector3.Lerp(handLeftTarget, point, _aimWeight * (1f - _inView));
                }
                handRate = Mathf.Lerp(HandRate, AimHandRate, _aimWeight);
            }

            if (_wipe == WipeoutPhase.Tumble || _wipe == WipeoutPhase.Settle)
            {
                // Down: the arms flop on their springs
                _handSpringLeft.Step(handLeftTarget, HandStiffness, HandDamping, dt);
                _handSpringRight.Step(handRightTarget, HandStiffness, HandDamping, dt);
                _handLeft = _handSpringLeft.Value;
                _handRight = _handSpringRight.Value;
            }
            else
            {
                _handLeft = ProceduralAnimation.Damp(_handLeft, handLeftTarget, handRate, dt);
                _handRight = ProceduralAnimation.Damp(_handRight, handRightTarget, handRate, dt);
            }

            if (_throwTime >= 0f)
            {
                // A throw is too quick to smooth: the hand follows the swing exactly, then eases
                // back to wherever the arm is wanted next. The other hand is pulled in against it
                _handRight = ThrowSwing.Hand(_throwTime, _swingFrom, armAim, handRightTarget);
                if (!leftHandGrabbing)
                {
                    float pull = ThrowSwing.Pull(_throwTime) * (1f - _inView);
                    _handLeft = Vector3.Lerp(_handLeft, PulledHand, pull * (1f - Mathf.Exp(-PullRate * dt)));
                }
            }

            pose.AimWeight = _aimWeight;
            pose.WeaponRotation = upper * armAim * Quaternion.Euler(-RecoilPitch * kick, 0f, 0f);

            // A hat to hold on to: the hand is put on the brim last of all, so that it stays there however
            // the head turns
            _handLeftShown = _hatHold.Weight > 0f ? HandOnHat(_hatHold, _handLeft, pose, _headYaw) : _handLeft;
            pose.HatWeight = _hatHold.Weight;
            pose.RightHandFree = _rightHandFree && _aimWeight < 0.05f && _throwTime < 0f;

            pose.ElbowHintLeft = upper * ElbowHint(_handLeftShown, -1f);
            pose.ElbowHintRight = upper * ElbowHint(_handRight, 1f);
            pose.ShoulderLeft = pelvis + upper * new Vector3(-ShoulderHalfWidth, ShoulderHeight, 0f);
            pose.ShoulderRight = pelvis + upper * new Vector3(ShoulderHalfWidth, ShoulderHeight, 0f);
            pose.ElbowLeft = ProceduralAnimation.SolveTwoBone(pose.ShoulderLeft, pelvis + upper * _handLeftShown,
                UpperArmLength, ForearmLength, pose.ElbowHintLeft, out pose.HandLeft);
            pose.ElbowRight = ProceduralAnimation.SolveTwoBone(pose.ShoulderRight, pelvis + upper * _handRight,
                UpperArmLength, ForearmLength, pose.ElbowHintRight, out pose.HandRight);

            RestOnTheSnow(ref pose, dt);
            if (_plantWeight > 0.001f) PlantHands(ref pose, upper);

            return pose;
        }

        /// <summary>
        /// Where the left hand is while it holds the hat, or is on its way to it: hand is where it would be
        /// otherwise, and the pose has its head. All in upper-body space.
        /// </summary>
        internal static Vector3 HandOnHat(in HatHold hold, Vector3 hand, in RiderPose pose, float headYaw)
        {
            Vector3 brim = Quaternion.Inverse(pose.UpperBody) * (HatBrim(pose, headYaw) - pose.Pelvis);
            Vec3 at = hold.Between(new Vec3(hand.x, hand.y, hand.z), new Vec3(brim.x, brim.y, brim.z));
            return new Vector3(at.X, at.Y, at.Z);
        }

        /// <summary>The place on the hat's brim for the left hand, in rig space, the head turned so far from the chest.</summary>
        public static Vector3 HatBrim(in RiderPose pose, float headYaw)
        {
            Vec3 grip = HatHold.Grip(headYaw);
            return pose.Head + pose.HeadRotation * new Vector3(grip.X, grip.Y, grip.Z);
        }

        /// <summary>
        /// In a wipeout the body lies on the snow: the rig is moved up or down so the lowest of its
        /// joints and board corners sits JointRest over the slope (the head HeadRest), the slope being
        /// the plane through the feet falling GroundPitch degrees ahead. It rises at once, so nothing
        /// sinks into the snow, and settles down onto it; as the rider stands it hands back to the
        /// riding height (the hands are left out while they push on the snow).
        /// </summary>
        private void RestOnTheSnow(ref RiderPose pose, float dt)
        {
            float target = 0f;
            if (_wipe != WipeoutPhase.None)
            {
                float slope = Mathf.Tan(_groundPitch * Mathf.Deg2Rad);
                float need = float.MinValue;
                need = Mathf.Max(need, Shortfall(pose, pose.Pelvis, JointRest, slope));
                need = Mathf.Max(need, Shortfall(pose, pose.Neck, JointRest, slope));
                need = Mathf.Max(need, Shortfall(pose, pose.Head, HeadRest, slope));
                need = Mathf.Max(need, Shortfall(pose, pose.CameraPosition, HeadRest, slope));
                need = Mathf.Max(need, Shortfall(pose, pose.HipLeft, JointRest, slope));
                need = Mathf.Max(need, Shortfall(pose, pose.HipRight, JointRest, slope));
                need = Mathf.Max(need, Shortfall(pose, pose.KneeLeft, JointRest, slope));
                need = Mathf.Max(need, Shortfall(pose, pose.KneeRight, JointRest, slope));
                need = Mathf.Max(need, Shortfall(pose, pose.AnkleLeft, JointRest, slope));
                need = Mathf.Max(need, Shortfall(pose, pose.AnkleRight, JointRest, slope));
                need = Mathf.Max(need, Shortfall(pose, pose.ShoulderLeft, JointRest, slope));
                need = Mathf.Max(need, Shortfall(pose, pose.ShoulderRight, JointRest, slope));
                if (_plantWeight <= 0.001f)
                {
                    need = Mathf.Max(need, Shortfall(pose, pose.ElbowLeft, JointRest, slope));
                    need = Mathf.Max(need, Shortfall(pose, pose.ElbowRight, JointRest, slope));
                    need = Mathf.Max(need, Shortfall(pose, pose.HandLeft, JointRest, slope));
                    need = Mathf.Max(need, Shortfall(pose, pose.HandRight, JointRest, slope));
                }
                for (int corner = 0; corner < 4; corner++)
                {
                    var offset = new Vector3(
                        (corner & 1) == 0 ? -_boardHalfWidth : _boardHalfWidth,
                        0f,
                        (corner & 2) == 0 ? -_boardHalfLength : _boardHalfLength);
                    need = Mathf.Max(need, Shortfall(pose, pose.BoardPosition + pose.BoardRotation * offset, JointRest, slope));
                }

                // need is measured with this frame's rest and bounce already in RigPosition; the
                // bounce goes on top of the rest, not into it
                target = _restLift + _bounce + need;
                if (_wipe == WipeoutPhase.GetUp) target *= 1f - WipeoutRules.Stand(_wipeU);
            }

            float rest;
            if (_wipe == WipeoutPhase.None) rest = ProceduralAnimation.Damp(_restLift, 0f, RestReturnRate, dt);
            else rest = Mathf.Max(target, ProceduralAnimation.Damp(_restLift, target, Slipped ? SeatFallRate : RestFallRate, dt));
            if (float.IsNaN(rest)) rest = 0f;

            pose.RigPosition.y += rest - _restLift;
            _restLift = rest;
        }

        // How far a rig-space point is below where it should rest: margin over the slope through the feet
        private static float Shortfall(in RiderPose pose, Vector3 rigPoint, float margin, float slope)
        {
            Vector3 root = pose.RigPosition + pose.RigRotation * rigPoint;
            float snow = -root.z * slope;
            return snow + margin - root.y;
        }

        /// <summary>
        /// Getting up, the hands push on the snow under the shoulders (as far as the arms reach), by
        /// _plantWeight: placed after the body has come to rest, so they meet the slope this frame.
        /// </summary>
        private void PlantHands(ref RiderPose pose, Quaternion upper)
        {
            float slope = Mathf.Tan(_groundPitch * Mathf.Deg2Rad);
            Vector3 left = Vector3.Lerp(pose.Pelvis + upper * _handLeft, PlantUnder(pose, pose.ShoulderLeft, slope), _plantWeight);
            Vector3 right = Vector3.Lerp(pose.Pelvis + upper * _handRight, PlantUnder(pose, pose.ShoulderRight, slope), _plantWeight);
            pose.ElbowLeft = ProceduralAnimation.SolveTwoBone(pose.ShoulderLeft, left,
                UpperArmLength, ForearmLength, pose.ElbowHintLeft, out pose.HandLeft);
            pose.ElbowRight = ProceduralAnimation.SolveTwoBone(pose.ShoulderRight, right,
                UpperArmLength, ForearmLength, pose.ElbowHintRight, out pose.HandRight);
        }

        // The snow under a rig-space shoulder, a little ahead of it, back in rig space
        private static Vector3 PlantUnder(in RiderPose pose, Vector3 shoulder, float slope)
        {
            Vector3 root = pose.RigPosition + pose.RigRotation * shoulder;
            float z = root.z + 0.08f;
            var onSnow = new Vector3(root.x, -z * slope + JointRest * 0.5f, z);
            return Quaternion.Inverse(pose.RigRotation) * (onSnow - pose.RigPosition);
        }

        /// <summary>A point on a damped spring (the DampedSpring rule on three axes): a hand flopping in a wipeout.</summary>
        private struct Spring3
        {
            public Vector3 Value;
            public Vector3 Velocity;

            private const float MaxSubStep = 1f / 120f;

            public void Step(Vector3 target, float stiffness, float damping, float deltaTime)
            {
                int steps = Mathf.Max(1, Mathf.CeilToInt(deltaTime / MaxSubStep));
                float h = deltaTime / steps;
                for (int i = 0; i < steps; i++)
                {
                    Vector3 acceleration = stiffness * (target - Value) - damping * Velocity;
                    Velocity += acceleration * h;
                    Value += Velocity * h;
                }
            }
        }

        /// <summary>
        /// Where the left hand holds the rifle, in upper-body space: under the handguard, or, when
        /// the rifle swings round to the right or behind, as far along it as the left arm reaches,
        /// so the hand stays on the rifle rather than reaching for the air in front of it.
        /// </summary>
        internal static Vector3 ForeHand(Vector3 grip, Quaternion armAim)
        {
            Vector3 along = armAim * (RifleFore - RifleGrip);
            Vector3 fromShoulder = grip - new Vector3(-ShoulderHalfWidth, ShoulderHeight, 0f);
            float reach = ForeArmReach * ForeArmReach;
            if ((fromShoulder + along).sqrMagnitude <= reach) return grip + along;

            // |fromShoulder + s * along| = reach: the furthest s along the rifle still in reach
            float a = along.sqrMagnitude;
            float b = Vector3.Dot(along, fromShoulder);
            float c = fromShoulder.sqrMagnitude - reach;
            float disc = b * b - a * c;
            float s = disc >= 0f && a > 1e-6f ? (Mathf.Sqrt(disc) - b) / a : MinForeHand;
            return grip + along * Mathf.Clamp(s, MinForeHand, 1f);
        }

        /// <summary>
        /// The turn from the chest that points the throwing arm along a look (both in upper-body space), as far as
        /// it goes, with that look's yaw and pitch in degrees. last is the yaw it had, so a look behind keeps its side.
        /// </summary>
        internal static Quaternion ArmAim(Vector3 look, float last, out float yaw, out float pitch)
        {
            yaw = KeepSide(Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg, last);
            pitch = -Mathf.Asin(Mathf.Clamp(look.y, -1f, 1f)) * Mathf.Rad2Deg;
            return Quaternion.Euler(Mathf.Clamp(pitch, -60f, 55f), Mathf.Clamp(yaw, -MaxArmYaw, MaxArmYaw), 0f);
        }

        /// <summary>
        /// Which way an elbow bends for a hand at a place in upper-body space (side: -1 left, 1 right). A low hand
        /// hangs, the elbow behind it; a raised one has the elbow out at the side (ElbowHintLeft, ElbowHintRight).
        /// With the one hint for both, hands at the waist would have the elbows stick out like wings.
        /// </summary>
        internal static Vector3 ElbowHint(Vector3 hand, float side)
        {
            float raised = Mathf.SmoothStep(0f, 1f, (hand.y - 0.15f) / 0.3f);
            return new Vector3(side * Mathf.Lerp(0.55f, 0.9f, raised), -0.7f, Mathf.Lerp(-1f, -0.5f, raised));
        }

        private static Vector3 Mirror(Vector3 local)
        {
            return new Vector3(-local.x, local.y, local.z);
        }

        // +1 regular, -1 riding switch
        private float StanceSign => _switch ? -1f : 1f;

        // The stance's lead and rear hand (or knee) targets, given for regular, onto the left and
        // right hands: riding switch the lead is the right, and the whole stance is mirrored
        private void Stance(Vector3 lead, Vector3 rear, out Vector3 left, out Vector3 right)
        {
            if (_switch)
            {
                left = Mirror(rear);
                right = Mirror(lead);
            }
            else
            {
                left = lead;
                right = rear;
            }
        }

        // The rider now rides the other way round. The board keeps its place: its tilt is kept
        // for the new leading end and the rig's right edge, which both swap over.
        private void FlipStance()
        {
            _switch = !_switch;
            _boardEuler = new Vector3(-_boardEuler.x, 0f, -_boardEuler.z);
            KeepViewInFront();
        }

        // A first-person view gliding round after a snap sweeps across the rider's front (the
        // toe-edge side), never behind the back, so the head can follow it without whipping
        // from one shoulder to the other
        private void KeepViewInFront()
        {
            float stance = StanceSign;
            if (_viewYawOffset * stance < -120f) _viewYawOffset += 360f * stance;
        }

        // Where the rider looks, degrees from the rig's forward
        private float LookYawInRig()
        {
            return _lookFromView ? Mathf.DeltaAngle(0f, _viewYawOffset + _lookYaw) : _lookYaw;
        }

        // Damp an angle the short way round, staying within -180..180
        private static float DampAngle(float current, float target, float rate, float dt)
        {
            return Mathf.DeltaAngle(0f, current + ProceduralAnimation.Damp(0f, Mathf.DeltaAngle(current, target), rate, dt));
        }

        // A look round past straight behind keeps turning the same way until it is well round
        // the other side, so the head and shoulders never whip across
        private static float KeepSide(float yaw, float last)
        {
            if (Mathf.Abs(yaw) > 150f && Mathf.Abs(last) > 90f && yaw * last < 0f) return Mathf.Sign(last) * 180f;
            return yaw;
        }

        private struct GrabStyle
        {
            public bool RightHand;      // the grabbing hand
            public Vector3 GrabPoint;   // board space, metres
            public Vector3 BoardTweak;  // degrees: x the leading end down, y the board's turn (+ = nose to the right), z the rig's right edge up
            public Vector3 BoardOffset; // rig space, metres
            public float Hunch;
            public float Nod;           // look down at the grab
        }

        /// <summary>
        /// A grab as held in the current stance. The table is regular (left foot forward, so the
        /// left is the lead hand); riding switch the other hand grabs, the grab point moves to
        /// the other end of the board and the board's tweak and lift are mirrored.
        /// </summary>
        private static GrabStyle GetGrabStyle(GrabType grab, bool ridingSwitch)
        {
            GrabStyle style = RegularGrabStyle(grab);
            if (ridingSwitch)
            {
                style.RightHand = !style.RightHand;
                style.GrabPoint.z = -style.GrabPoint.z;
                style.BoardTweak = new Vector3(style.BoardTweak.x, -style.BoardTweak.y, -style.BoardTweak.z);
                style.BoardOffset = Mirror(style.BoardOffset);
            }
            return style;
        }

        private static GrabStyle RegularGrabStyle(GrabType grab)
        {
            switch (grab)
            {
                case GrabType.Nose:
                    // Lead hand on the nose, the nose pulled up to it
                    return new GrabStyle
                    {
                        RightHand = false,
                        GrabPoint = new Vector3(0f, 0.03f, 0.68f),
                        BoardTweak = new Vector3(-26f, 0f, 0f),
                        BoardOffset = new Vector3(0.03f, 0.06f, 0.06f),
                        Hunch = 34f,
                        Nod = 26f
                    };
                case GrabType.Indy:
                    // Rear hand on the toe edge between the bindings
                    return new GrabStyle
                    {
                        RightHand = true,
                        GrabPoint = new Vector3(0.15f, 0f, 0f),
                        BoardTweak = new Vector3(0f, -8f, 18f),
                        BoardOffset = new Vector3(0.04f, 0.12f, -0.02f),
                        Hunch = 38f,
                        Nod = 40f
                    };
                case GrabType.Melon:
                    // Lead hand behind the front leg onto the heel edge
                    return new GrabStyle
                    {
                        RightHand = false,
                        GrabPoint = new Vector3(-0.15f, 0f, 0.08f),
                        BoardTweak = new Vector3(0f, 8f, -18f),
                        BoardOffset = new Vector3(0f, 0.12f, 0.12f),
                        Hunch = 38f,
                        Nod = 40f
                    };
                case GrabType.Stalefish:
                    // Rear hand behind the back leg onto the heel edge, tail kicked up and round
                    return new GrabStyle
                    {
                        RightHand = true,
                        GrabPoint = new Vector3(-0.13f, 0f, -0.28f),
                        BoardTweak = new Vector3(25f, -30f, -10f),
                        BoardOffset = new Vector3(0.05f, 0.22f, -0.02f),
                        Hunch = 15f,
                        Nod = 15f
                    };
                default:
                    return default;
            }
        }
    }
}

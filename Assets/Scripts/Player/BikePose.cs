using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Procedural;
using Shredsquatch.Tricks;

namespace Shredsquatch.Player
{
    /// <summary>Where the snow bike is drawn, rig space, and how far the bars are turned (+ = to the right).</summary>
    public struct BikePlace
    {
        public Vector3 Position;        // the snow under the middle of the frame
        public Quaternion Rotation;
        public float Steer;             // degrees
    }

    /// <summary>
    /// The rider on the snow bike: RiderPoseSolver's counterpart, which takes the same input and fills in
    /// the same RiderPose, so the body, the outfit and the camera need not know what is ridden. Seated,
    /// the hands on the grips and a little ski on each foot; the bars turn and the bike leans into a
    /// curve, the inside foot out on the snow. Up off the seat in the air, where the feet go on the pegs;
    /// a grab has its own way of letting go of the bike. It has no switch: landed backwards, it hops round.
    /// Pure math with no scene access, as the other.
    /// </summary>
    /// <remarks>
    /// In a wipeout the body is the board solver's, which knows how to tumble, lie and get up: the pose
    /// blends into it as the rider is thrown and out of it as he stands, while BikeThrow has the bike.
    /// The snow falls away ahead of the root and the skis lie along it (GroundPitch), except in first
    /// person, where only the bars show and they must stay in the view.
    /// </remarks>
    public sealed class BikePoseSolver
    {
        // The height the rider and the bike turn about in a flip, over the snow
        private const float RigHeight = 0.75f;

        // Hips (up, ahead) in bike space and the torso's bend, sitting, tucked, sinking before a jump and off the seat
        private static readonly Vector3 Seated = new Vector3(0f, 0.72f, -0.22f);
        private static readonly Vector3 Tucked = new Vector3(0f, 0.68f, -0.30f);
        private static readonly Vector3 Crouched = new Vector3(0f, 0.68f, -0.27f);
        private static readonly Vector3 Standing = new Vector3(0f, 0.86f, -0.16f);
        private const float SeatedBend = 14f, TuckedBend = 42f, CrouchedBend = 30f, StandingBend = 24f;

        /// <summary>The bars turn this far at full steer, and further across to brake.</summary>
        public const float MaxSteer = 22f, BrakeSteer = 25f;

        // Leaning: the bike's share of the physics' lean (less in first person, where the eyes would
        // swing a long way out), the torso's, and how much of the hips' way in the skis take back out
        private const float BikeLean = 0.7f, BikeLeanFirstPerson = 0.4f, BodyLean = 0.55f;
        private const float SkisOut = 0.35f;
        private const float FullLean = 44f;

        // The feet on the snow: how far out and ahead the ankles are, and what a lean moves them
        private const float FootOut = 0.27f, FootAhead = 0.14f;
        private const float InsideOut = 0.24f, InsideAhead = 0.10f;
        private const float BrakeToesUp = 18f, BrakeToesOut = 12f;

        private const float SkidYaw = 10f;             // the whole bike a little across as it brakes
        private const float AirLift = 0.10f;            // the bike pulled up under the rider
        private const float OlliePitch = 14f;           // nose up as it leaves the snow
        private const float SpinLead = 15f;             // the bars and the shoulders go first
        private const float GrindLift = 0.42f;          // up on a rail, as the board

        // A throw from the saddle, the left hand on the bars: the right shoulder back and the torso with it as
        // the arm is drawn, then round and down after the ball. Little enough that the left arm still reaches
        private const float DrawnTwist = 24f, SwingTwist = -16f;
        private const float DrawnBend = -8f, SwingBend = 10f;
        private const float InViewRate = 10f;
        private const float HopSeconds = 0.35f;         // round again after landing backwards
        private const float HopHeight = 0.14f;
        private const float SnapThreshold = 30f;        // smaller corrections of the heading are steering clamps
        private const float MaxDeltaTime = 0.05f;
        private const float MinLandingAirtime = 0.12f;
        private const float MaxSlope = 40f;
        private const float BlendSeconds = 0.25f;       // into and out of the wipeout's body
        private const float SkiBite = 0.035f;           // a ski on edge cuts this far into the snow
        private const float MinHeadClearance = 0.2f;

        // The point the bike turns about in the rider's hands in a grab, bike space
        private static readonly Vector3 GrabPivot = new Vector3(0f, 0.7f, 0f);
        private static readonly Vector3 FootRest = new Vector3(0f, SnowBikeArt.FootSkiAnkle, FootAhead);

        private static readonly Vector3 SteerAxis = Quaternion.Euler(-SnowBikeArt.SteerRake, 0f, 0f) * Vector3.up;
        private static readonly Vector3 SteerPoint = new Vector3(0f, SnowBikeArt.HeadY, SnowBikeArt.HeadZ);

        /// <summary>Everything that moves smoothly from one way of riding to the next.</summary>
        private struct Channels
        {
            public Vector3 Hips;            // bike space
            public float Bend, Twist, Nod;  // the torso forward and round, the view down
            public float BodyRoll;          // the torso's own lean, + to the right
            public Vector3 Tweak;           // the bike turned in the hands (degrees, as Euler), about GrabPivot
            public float Skid;              // degrees the bike stands across the way it goes
            public float Lift;              // the bike pulled up under the rider
            public float GripLeft, GripRight;   // 1 on the bars
            public Vector3 HandLeft, HandRight; // upper-body space, off the bars
            public float Seat;              // the right hand on the back of the seat
            public float Ski;               // the left hand on the front ski
            public float LegsOut;           // straight out behind
            public float LegsWide;          // off the snow and wide, along a rail

            public static Channels Damp(in Channels a, in Channels b, float rate, float dt)
            {
                float k = 1f - Mathf.Exp(-rate * dt);
                Channels c;
                c.Hips = Vector3.Lerp(a.Hips, b.Hips, k);
                c.Bend = Mathf.Lerp(a.Bend, b.Bend, k);
                c.Twist = Mathf.Lerp(a.Twist, b.Twist, k);
                c.Nod = Mathf.Lerp(a.Nod, b.Nod, k);
                c.BodyRoll = Mathf.Lerp(a.BodyRoll, b.BodyRoll, k);
                c.Tweak = Vector3.Lerp(a.Tweak, b.Tweak, k);
                c.Skid = Mathf.Lerp(a.Skid, b.Skid, k);
                c.Lift = Mathf.Lerp(a.Lift, b.Lift, k);
                float hands = 1f - Mathf.Exp(-16f * dt);
                c.GripLeft = Mathf.Lerp(a.GripLeft, b.GripLeft, hands);
                c.GripRight = Mathf.Lerp(a.GripRight, b.GripRight, hands);
                c.HandLeft = Vector3.Lerp(a.HandLeft, b.HandLeft, hands);
                c.HandRight = Vector3.Lerp(a.HandRight, b.HandRight, hands);
                c.Seat = Mathf.Lerp(a.Seat, b.Seat, hands);
                c.Ski = Mathf.Lerp(a.Ski, b.Ski, hands);
                c.LegsOut = Mathf.Lerp(a.LegsOut, b.LegsOut, k);
                c.LegsWide = Mathf.Lerp(a.LegsWide, b.LegsWide, k);
                return c;
            }
        }

        private readonly float _eyeOffset;          // the eyes over the hips
        private readonly RiderPoseSolver _tumbler;  // the body in a wipeout

        private Channels _at;
        private float _lean;            // the bike's, + to the right
        private float _steer;
        private float _air;             // 0 the skis on the snow, 1 in the air
        private float _rail;
        private float _slope;
        private float _firstPerson;
        private float _ollie;
        private DampedSpring _compression;
        private float _flip;
        private float _raise;           // what keeps the skis and the head out of the snow
        private float _sway;
        private float _wobble;
        private float _time;

        private float _hopYaw;          // degrees the bike is turned from the way it goes, hopping back round
        private float _hopFrom;
        private float _hopTime = HopSeconds;
        private float _viewYaw;

        private float _lookYaw, _lookPitch, _headYaw;
        private bool _lookFromView;
        private float _aimWeight, _throwTime = -1f, _shotTime = -1f, _sinceShot;
        private Vector3 _swingFrom;
        private float _throwLean;       // -1 drawn back to throw, 1 bent after the ball
        private float _inView;          // 1 = through the rider's own eyes, where the drawn arm must keep to the view
        private bool _rifle;
        private HatHold _hatHold;       // the left hand off the bars, to a hat that would blow off

        private float _riding = 1f;     // 1 on the bike, 0 the wipeout's body
        private bool _down;             // a wipeout is on

        public RiderPose Pose { get; private set; }
        public BikePlace Bike { get; private set; }

        /// <param name="eyeHeight">The eyes over the snow standing on the board, as for RiderPoseSolver.</param>
        /// <param name="tumbler">The board's solver, which draws the body in a wipeout.</param>
        public BikePoseSolver(float eyeHeight, RiderPoseSolver tumbler)
        {
            _eyeOffset = eyeHeight - RiderPoseSolver.HipHeight;
            _tumbler = tumbler;
            Reset();
        }

        /// <summary>Sitting on the bike, both feet down, with nothing in progress (a new run, a respawn).</summary>
        public void Reset()
        {
            _at = Ride();
            _lean = _steer = _air = _rail = _slope = _firstPerson = _ollie = _flip = _raise = _sway = _wobble = 0f;
            _compression.Reset();
            _hopYaw = _hopFrom = 0f;
            _hopTime = HopSeconds;
            _viewYaw = 0f;
            _lookYaw = _lookPitch = _headYaw = 0f;
            _lookFromView = false;
            _aimWeight = _throwLean = _inView = 0f;
            _throwTime = _shotTime = -1f;
            _sinceShot = RiderPoseSolver.RifleHoldTime;
            _hatHold.Reset();
            _riding = 1f;
            _down = false;
            Pose = Build(0f, out BikePlace bike);
            Bike = bike;
        }

        /// <summary>Off the snow: the nose comes up.</summary>
        public void Jump()
        {
            _ollie = 1f;
        }

        /// <summary>The knees and the spring take a landing; more airtime takes more.</summary>
        public void Land(float airTime)
        {
            if (airTime < MinLandingAirtime) return;
            _compression.Velocity += Mathf.Clamp(0.9f + airTime * 1.7f, 0.9f, 4.2f);
        }

        /// <summary>
        /// The physics turned the heading. Landed backwards, the bike is still the wrong way round: it hops
        /// about in HopSeconds, and the first-person view glides round with it.
        /// </summary>
        public void CorrectHeading(float deltaDegrees)
        {
            if (Mathf.Abs(deltaDegrees) < SnapThreshold) return;
            float turn = Mathf.DeltaAngle(0f, deltaDegrees);
            _viewYaw = Mathf.DeltaAngle(0f, _viewYaw - turn);
            _hopYaw = Mathf.DeltaAngle(0f, _hopYaw - turn);
            _hopFrom = _hopYaw;
            _hopTime = 0f;
            if (!_lookFromView) _lookYaw = Mathf.DeltaAngle(0f, _lookYaw - turn);
        }

        /// <summary>The wipeout that follows slams the rider sideways.</summary>
        public void EdgeCatch() => _tumbler.EdgeCatch();

        /// <summary>One overarm throw with the right hand, as on the board; the left stays on the bars.</summary>
        public void Throw()
        {
            _throwTime = 0f;
            _swingFrom = HandFromBody(Pose.HandRight);
        }

        /// <summary>The toy rifle's recoil.</summary>
        public void Shoot()
        {
            _shotTime = 0f;
            _sinceShot = 0f;
        }

        public RiderPose Step(in RiderPoseInput input, float deltaTime)
        {
            float dt = Mathf.Clamp(deltaTime, 0f, MaxDeltaTime);
            _time += dt;

            StepWipeout(input, dt);
            StepLook(input, dt);
            StepRide(input, dt);

            RiderPose pose = Build(dt, out BikePlace bike);
            if (_riding < 1f) pose = Tumbling(input, pose, deltaTime, ref bike);
            Pose = pose;
            Bike = bike;
            return pose;
        }

        #region Wipeout

        private static bool Wiped(in RiderPoseInput input) => input.Crashed || input.Recovering || input.Wipeout != WipeoutPhase.None;

        private void StepWipeout(in RiderPoseInput input, float dt)
        {
            bool wiped = Wiped(input);
            if (wiped && !_down) _tumbler.Reset();      // the body goes from the bike, so it starts from standing
            _down = wiped;

            float back = input.Wipeout == WipeoutPhase.GetUp ? WipeoutRules.Stand(input.WipeoutProgress) : 0f;
            if (wiped) _riding = Mathf.Max(back, Mathf.MoveTowards(_riding, 0f, dt / BlendSeconds));
            else _riding = Mathf.MoveTowards(_riding, 1f, dt / BlendSeconds);
        }

        private RiderPose Tumbling(in RiderPoseInput input, in RiderPose seated, float deltaTime, ref BikePlace bike)
        {
            RiderPoseInput body = input;
            body.Switch = false;
            body.SwayRoll = 0f;
            RiderPose tumble = _tumbler.Step(body, deltaTime);
            float share = Mathf.SmoothStep(0f, 1f, _riding);
            RiderPose pose = Blend(tumble, seated, share);

            // The bike in the world, not in the hands of a body that rolls over and over
            WipeoutPhase phase = input.Wipeout;
            if (phase == WipeoutPhase.None && input.Crashed) phase = WipeoutPhase.Settle;
            BikeThrowPlace thrown = BikeThrow.At(phase, input.WipeoutProgress, input.Tumble.Side, input.Tumble.Seconds, input.Tumble.Sink, input.Tumble.Spin);
            float slope = Mathf.Clamp(float.IsNaN(input.GroundPitch) ? 0f : input.GroundPitch, -60f, 60f);
            var at = new Vector3(thrown.X, thrown.Y - thrown.Z * Mathf.Tan(slope * Mathf.Deg2Rad), thrown.Z);
            Quaternion turn = Quaternion.Euler(slope, 0f, 0f) * Quaternion.Euler(0f, thrown.Yaw, 0f) * Quaternion.Euler(0f, 0f, -thrown.Roll);

            float own = phase == WipeoutPhase.None ? share : 1f - thrown.Away;
            Vector3 under = seated.RigPosition + seated.RigRotation * bike.Position;
            Quaternion underTurn = seated.RigRotation * bike.Rotation;
            at = Vector3.Lerp(at, under, own);
            turn = Quaternion.Slerp(turn, underTurn, own);

            Quaternion toRig = Quaternion.Inverse(pose.RigRotation);
            bike.Position = toRig * (at - pose.RigPosition);
            bike.Rotation = toRig * turn;
            pose.BoardPosition = bike.Position;
            pose.BoardRotation = bike.Rotation;
            return pose;
        }

        internal static RiderPose Blend(in RiderPose a, in RiderPose b, float k)
        {
            RiderPose c = b;
            c.RigPosition = Vector3.Lerp(a.RigPosition, b.RigPosition, k);
            c.RigRotation = Quaternion.Slerp(a.RigRotation, b.RigRotation, k);
            c.CameraPosition = Vector3.Lerp(a.CameraPosition, b.CameraPosition, k);
            c.CameraRotation = Quaternion.Slerp(a.CameraRotation, b.CameraRotation, k);
            c.ViewYaw = Mathf.Lerp(a.ViewYaw, b.ViewYaw, k);
            c.Pelvis = Vector3.Lerp(a.Pelvis, b.Pelvis, k);
            c.Neck = Vector3.Lerp(a.Neck, b.Neck, k);
            c.Head = Vector3.Lerp(a.Head, b.Head, k);
            c.HipLeft = Vector3.Lerp(a.HipLeft, b.HipLeft, k);
            c.KneeLeft = Vector3.Lerp(a.KneeLeft, b.KneeLeft, k);
            c.AnkleLeft = Vector3.Lerp(a.AnkleLeft, b.AnkleLeft, k);
            c.HipRight = Vector3.Lerp(a.HipRight, b.HipRight, k);
            c.KneeRight = Vector3.Lerp(a.KneeRight, b.KneeRight, k);
            c.AnkleRight = Vector3.Lerp(a.AnkleRight, b.AnkleRight, k);
            c.ShoulderLeft = Vector3.Lerp(a.ShoulderLeft, b.ShoulderLeft, k);
            c.ElbowLeft = Vector3.Lerp(a.ElbowLeft, b.ElbowLeft, k);
            c.HandLeft = Vector3.Lerp(a.HandLeft, b.HandLeft, k);
            c.ShoulderRight = Vector3.Lerp(a.ShoulderRight, b.ShoulderRight, k);
            c.ElbowRight = Vector3.Lerp(a.ElbowRight, b.ElbowRight, k);
            c.HandRight = Vector3.Lerp(a.HandRight, b.HandRight, k);
            c.UpperBody = Quaternion.Slerp(a.UpperBody, b.UpperBody, k);
            c.Hips = Quaternion.Slerp(a.Hips, b.Hips, k);
            c.HeadRotation = Quaternion.Slerp(a.HeadRotation, b.HeadRotation, k);
            c.WeaponRotation = Quaternion.Slerp(a.WeaponRotation, b.WeaponRotation, k);
            c.AimWeight = Mathf.Lerp(a.AimWeight, b.AimWeight, k);
            c.FootLeft = Quaternion.Slerp(a.FootLeft, b.FootLeft, k);
            c.FootRight = Quaternion.Slerp(a.FootRight, b.FootRight, k);
            c.KneeHintLeft = Vector3.Lerp(a.KneeHintLeft, b.KneeHintLeft, k);
            c.KneeHintRight = Vector3.Lerp(a.KneeHintRight, b.KneeHintRight, k);
            c.ElbowHintLeft = Vector3.Lerp(a.ElbowHintLeft, b.ElbowHintLeft, k);
            c.ElbowHintRight = Vector3.Lerp(a.ElbowHintRight, b.ElbowHintRight, k);
            c.ReleasePoint = Vector3.Lerp(a.ReleasePoint, b.ReleasePoint, k);
            c.IsGrabbing = false;
            return c;
        }

        #endregion

        #region Looking, aiming and throwing

        private void StepLook(in RiderPoseInput input, float dt)
        {
            float inRig = LookYawInRig();
            _viewYaw = ProceduralAnimation.Damp(_viewYaw, 0f, 9f, dt);
            if (input.LookFromView != _lookFromView)
            {
                _lookFromView = input.LookFromView;
                _lookYaw = _lookFromView ? Mathf.DeltaAngle(0f, inRig - _viewYaw) : inRig;
            }

            bool busy = _down || input.Falling;
            if (busy) _throwTime = _shotTime = -1f;
            if (_throwTime >= 0f && (_throwTime += dt) >= ThrowSwing.Duration) _throwTime = -1f;
            if (_shotTime >= 0f && (_shotTime += dt) >= RiderPoseSolver.RecoilDuration) _shotTime = -1f;
            _sinceShot = Mathf.Min(_sinceShot + dt, RiderPoseSolver.RifleHoldTime + 1f);

            Vector3 look = input.AimDirection.sqrMagnitude > 0.000001f ? input.AimDirection.normalized : Vector3.forward;
            float yaw = Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg;
            float pitch = Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(look.y, -1f, 1f)) * Mathf.Rad2Deg, -70f, 70f);
            _lookYaw = DampAngle(_lookYaw, yaw, 12f, dt);
            _lookPitch = ProceduralAnimation.Damp(_lookPitch, pitch, 12f, dt);

            _rifle = input.Rifle;
            float aim = !busy && (input.Aiming || (_rifle && _sinceShot < RiderPoseSolver.RifleHoldTime)) ? 1f : 0f;
            _aimWeight = ProceduralAnimation.Damp(_aimWeight, aim, aim > _aimWeight ? 14f : 8f, dt);
            _inView = ProceduralAnimation.Damp(_inView, input.LookFromView ? 1f : 0f, InViewRate, dt);
            float lean = _rifle ? 0f : ThrowSwing.Lean(_throwTime, _aimWeight) * (1f - _inView);
            _throwLean = ProceduralAnimation.Damp(_throwLean, lean, _throwTime >= 0f ? 20f : InViewRate, dt);

            // One hand stays on the bars: not while the other throws, nor in anything done with the bike
            bool leftFree = !busy && !input.LookFromView && !input.Flipping && !input.Grinding && !_rifle
                && input.Grab == GrabType.None && _aimWeight < 0.05f && _throwTime < 0f;
            _hatHold.Step(input.HoldsHat && leftFree, input.SpeedKmh, dt);
        }

        private float LookYawInRig() => _lookFromView ? Mathf.DeltaAngle(0f, _viewYaw + _lookYaw) : _lookYaw;

        internal static float DampAngle(float current, float target, float rate, float dt)
        {
            return Mathf.DeltaAngle(0f, current + ProceduralAnimation.Damp(0f, Mathf.DeltaAngle(current, target), rate, dt));
        }

        // A rig-space point in upper-body space, as the last pose had the torso
        private Vector3 HandFromBody(Vector3 rigPoint) => Quaternion.Inverse(Pose.UpperBody) * (rigPoint - Pose.Pelvis);

        #endregion

        #region Riding

        private static Channels Ride()
        {
            return new Channels
            {
                Hips = Seated,
                Bend = SeatedBend,
                GripLeft = 1f,
                GripRight = 1f,
                HandLeft = new Vector3(-0.3f, 0.3f, 0.4f),
                HandRight = new Vector3(0.3f, 0.3f, 0.4f)
            };
        }

        private void StepRide(in RiderPoseInput input, float dt)
        {
            bool airborne = !input.Grounded && !input.Grinding && !_down;
            float speed = Mathf.Clamp01(input.SpeedKmh / 120f);
            float steer = Mathf.Clamp(input.Steer, -1f, 1f);
            Channels to = Ride();
            float bars = MaxSteer * steer;
            float lean = 0f;

            if (input.Grinding)
            {
                // Along the rail on both skis, the feet up and wide, wobbling with the balance
                to.Hips = new Vector3(0f, 0.76f, -0.20f);
                to.Bend = 10f;
                to.LegsWide = 1f;
                to.BodyRoll = -10f * input.Balance;
                lean = -14f * input.Balance;       // + balance is tilting left, + lean is right
                bars = -12f * input.Balance;
                // Close to coming off, the bars and the body are thrown about
                float flail = Mathf.InverseLerp(RiderPoseSolver.GrindFlail, 1f, Mathf.Abs(input.Balance));
                bars += 14f * flail * Mathf.Sin(_time * 19f);
                to.BodyRoll += 9f * flail * Mathf.Sin(_time * 15f);
                if (input.Charging) to.Hips = Vector3.Lerp(to.Hips, Crouched, Mathf.Clamp01(input.Charge));
            }
            else if (airborne)
            {
                float spin = Mathf.Clamp(input.Spin, -1f, 1f);
                to.Hips = Standing;
                to.Bend = StandingBend;
                to.Lift = AirLift;
                to.Twist = SpinLead * spin;
                to.BodyRoll = 6f * spin;
                bars = SpinLead * (Mathf.Abs(spin) > 0.1f ? spin : steer);
                if (input.Flipping)
                {
                    // Rolled up over the bars
                    to.Hips = new Vector3(0f, 0.76f, -0.22f);
                    to.Bend = 44f;
                }
            }
            else
            {
                // On the seat, lower and further forward as it goes faster; off it a little on fast snow
                lean = input.Lean;
                to.BodyRoll = BodyLean * input.Lean;
                to.Bend = SeatedBend + 5f * speed;
                to.Twist = 8f * steer;
                if (input.Charging)
                {
                    float charge = Mathf.Clamp01(input.Charge);
                    to.Hips = Vector3.Lerp(Seated, Crouched, charge);
                    to.Bend = Mathf.Lerp(SeatedBend, CrouchedBend, charge);
                }
                else if (input.Tucking)
                {
                    to.Hips = Tucked;
                    to.Bend = TuckedBend;
                }
                else if (input.Braking)
                {
                    // The bars across, the weight back, the heels dug in
                    to.Hips = new Vector3(0f, 0.73f, -0.25f);
                    to.Bend = 8f;
                    float across = steer < -0.1f ? -1f : 1f;
                    to.Skid = SkidYaw * across;
                    to.Twist = 34f * across;
                    bars = BrakeSteer * across;
                }
            }

            if (input.Falling && !_down)
            {
                // Down a crevasse: the arms thrown up, the feet still on the pegs
                to.Bend = -4f;
                to.GripLeft = to.GripRight = 0f;
                to.HandLeft = new Vector3(-0.38f + 0.12f * Mathf.Sin(_time * 13f), 0.78f + 0.1f * Mathf.Cos(_time * 11f), 0.12f);
                to.HandRight = new Vector3(0.38f + 0.12f * Mathf.Sin(_time * 12f + 1.1f), 0.78f + 0.1f * Mathf.Cos(_time * 10f + 0.4f), 0.12f);
            }
            else if ((airborne || input.Grinding) && input.Grab != GrabType.None)
            {
                Grab(input.Grab, airborne, ref to);
            }

            // Turning to throw or to aim takes the shoulders part of the way round
            float turnTo = Mathf.Max(_aimWeight, _throwTime >= 0f ? 1f : 0f);
            if (turnTo > 0f) to.Twist += Mathf.Clamp(LookYawInRig() * 0.4f, -45f, 45f) * turnTo;

            _at = Channels.Damp(_at, to, 10f, dt);
            float firstPerson = input.LookFromView ? 1f : 0f;
            _firstPerson = ProceduralAnimation.Damp(_firstPerson, firstPerson, 6f, dt);
            _lean = ProceduralAnimation.Damp(_lean, float.IsNaN(lean) ? 0f : lean, 14f, dt);
            _steer = ProceduralAnimation.Damp(_steer, bars, 10f, dt);
            _air = ProceduralAnimation.Damp(_air, airborne ? 1f : 0f, airborne ? 9f : 30f, dt);
            _rail = ProceduralAnimation.Damp(_rail, input.Grinding && !input.OnBox ? GrindLift : 0f, 12f, dt);

            // In the air the slope under the bike is left behind; on a rail or a deck the root goes along it
            float slope = float.IsNaN(input.GroundPitch) || !input.Grounded ? 0f : Mathf.Clamp(input.GroundPitch, -MaxSlope, MaxSlope);
            _slope = ProceduralAnimation.Damp(_slope, slope * (1f - firstPerson), input.Grounded ? 12f : 5f, dt);

            bool riding = input.Grounded && !input.Grinding && !_down;
            _wobble = ProceduralAnimation.Damp(_wobble, riding ? speed * speed : 0f, 10f, dt);
            _sway = !_down && !float.IsNaN(input.SwayRoll) ? Mathf.Clamp(input.SwayRoll, -45f, 45f) : 0f;
            _compression.Step(0f, 170f, 17f, dt);
            _ollie = ProceduralAnimation.Damp(_ollie, 0f, 6f, dt);
            _flip = input.Flipping && !_down ? input.FlipAngle : ProceduralAnimation.Damp(Mathf.DeltaAngle(0f, _flip), 0f, 10f, dt);

            if (_hopTime < HopSeconds)
            {
                _hopTime = Mathf.Min(_hopTime + dt, HopSeconds);
                _hopYaw = _hopFrom * (1f - Mathf.SmoothStep(0f, 1f, _hopTime / HopSeconds));
            }
        }

        // Four ways to let go of a snow bike in the air. On a rail it stays down on its skis.
        private static void Grab(GrabType grab, bool airborne, ref Channels to)
        {
            float free = airborne ? 1f : 0.35f;
            switch (grab)
            {
                case GrabType.Nose:
                    // Ski Grab: the bike laid over flat, the left hand down to its front ski
                    if (!airborne) goto case GrabType.Melon;
                    to.Tweak = new Vector3(0f, -14f, -72f);
                    to.Hips = new Vector3(0.02f, 0.80f, -0.18f);
                    to.Lift = 0.16f;
                    to.Bend = 56f;
                    to.BodyRoll = -14f;
                    to.GripLeft = 0f;
                    to.Ski = 1f;
                    to.Nod = 16f;
                    break;
                case GrabType.Indy:
                    // Seat Grab: up off it, one hand down behind
                    to.Tweak = new Vector3(14f, 0f, 0f) * free;
                    to.Hips = new Vector3(0f, 0.80f, airborne ? 0.02f : -0.05f);
                    to.Lift = airborne ? 0.14f : 0f;
                    to.Bend = 10f;
                    to.BodyRoll = 17f;
                    to.Twist = 26f;
                    to.GripRight = 0f;
                    to.Seat = 1f;
                    break;
                case GrabType.Melon:
                    // No Hands: sitting up straight with both arms out wide
                    to.Tweak = new Vector3(-9f, 0f, 0f) * free;
                    to.Hips = new Vector3(0f, 0.73f, -0.22f);
                    to.Bend = -4f;
                    to.GripLeft = to.GripRight = 0f;
                    to.HandLeft = new Vector3(-0.66f, 0.66f, 0.10f);
                    to.HandRight = new Vector3(0.66f, 0.66f, 0.10f);
                    break;
                default:
                    // Flyer: hands on the bars, everything else straight out behind
                    if (!airborne) goto case GrabType.Indy;
                    to.Tweak = new Vector3(4f, 0f, 0f);
                    to.Hips = new Vector3(0f, 1.06f, -0.36f);
                    to.Lift = 0.04f;
                    to.Bend = 74f;
                    to.LegsOut = 1f;
                    break;
            }
        }

        #endregion

        #region The pose

        private RiderPose Build(float dt, out BikePlace bike)
        {
            var pose = new RiderPose();
            Channels at = _at;
            float compression = Mathf.Clamp(_compression.Value, -0.04f, 0.16f);

            // Everything is put together over the snow under the root, then handed over in rig space
            // The bike leans about its skis, which go out a little so the rider comes in less
            float share = Mathf.Lerp(BikeLean, BikeLeanFirstPerson, _firstPerson);
            float roll = _lean * share + _sway;
            float sin = Mathf.Sin(roll * Mathf.Deg2Rad);
            Quaternion leaned = Quaternion.Euler(0f, 0f, -roll);
            var skis = new Vector3(-sin * SkisOut * Seated.y, at.Lift, 0f);

            float chatter = _wobble * (Mathf.Sin(_time * 37f) * 0.6f + Mathf.Sin(_time * 23f + 1.7f) * 0.4f);
            Quaternion tweak = Quaternion.Euler(at.Tweak.x - OlliePitch * _ollie, at.Tweak.y, at.Tweak.z);
            Quaternion frame = Quaternion.Euler(0f, at.Skid, 0f) * leaned * tweak;
            Vector3 origin = skis + leaned * (GrabPivot - tweak * GrabPivot);
            float steer = _steer + 0.8f * chatter;
            Quaternion bars = frame * Quaternion.AngleAxis(steer, SteerAxis);
            Vector3 head = origin + frame * SteerPoint;

            // The hips on the seat (or over it), the torso bent forward and leaning less than the bike.
            // Up in the air the bike is tweaked, not the rider.
            Vector3 hips = at.Hips;
            float drop = Mathf.Min(compression, Mathf.Max(0.02f, hips.y - 0.64f));
            hips.y -= drop - 0.004f * chatter;
            var rider = new Vector3(skis.x, 0f, 0f);
            Vector3 pelvis = rider + leaned * hips;
            float bend = Mathf.Max(at.Bend + 70f * drop - 0.5f * _slope, -8f);
            Quaternion straight = Upper(at.BodyRoll, at.Twist, bend);
            Quaternion upper = _throwLean < 0f
                ? Upper(at.BodyRoll, at.Twist - DrawnTwist * _throwLean, bend - DrawnBend * _throwLean)
                : Upper(at.BodyRoll, at.Twist + SwingTwist * _throwLean, bend + SwingBend * _throwLean);

            pose.Pelvis = pelvis;
            pose.Neck = pelvis + upper * new Vector3(0f, RiderPoseSolver.NeckHeight, 0f);
            pose.Head = pelvis + upper * new Vector3(0f, _eyeOffset - 0.02f, 0.02f);
            pose.UpperBody = upper;
            Quaternion seat = Quaternion.Euler(0f, 0f, -0.5f * roll) * Quaternion.Euler(0f, 0.3f * at.Twist, 0f);
            pose.Hips = seat;
            pose.HipLeft = pelvis + seat * new Vector3(-RiderPoseSolver.HipHalfWidth, -0.03f, 0f);
            pose.HipRight = pelvis + seat * new Vector3(RiderPoseSolver.HipHalfWidth, -0.03f, 0f);

            Leg(-1f, roll, skis, origin, frame, pose.Pelvis, pose.HipLeft, out pose.KneeLeft, out pose.AnkleLeft, out pose.FootLeft, out pose.KneeHintLeft);
            Leg(1f, roll, skis, origin, frame, pose.Pelvis, pose.HipRight, out pose.KneeRight, out pose.AnkleRight, out pose.FootRight, out pose.KneeHintRight);

            Arms(ref pose, dt, upper, straight, pelvis, origin, frame, head, bars);
            Eyes(ref pose, dt, upper, pelvis, at.Nod + compression * 18f);

            bike.Position = origin;
            bike.Rotation = frame;
            bike.Steer = steer;
            pose.BoardPosition = origin + frame * new Vector3(0f, 0.05f, 0f);
            pose.BoardRotation = frame;

            Settle(ref pose, ref bike, dt);
            return pose;
        }

        private Quaternion Upper(float roll, float twist, float bend)
        {
            return Quaternion.Euler(0f, 0f, -roll - _sway) * Quaternion.Euler(0f, twist, 0f) * Quaternion.Euler(bend, 0f, 0f);
        }

        private void Leg(float side, float roll, Vector3 skis, Vector3 origin, Quaternion frame, Vector3 pelvis, Vector3 hip,
            out Vector3 knee, out Vector3 ankle, out Quaternion foot, out Vector3 hint)
        {
            // On the snow: the foot on the inside of a curve goes out and a little back
            float inside = Mathf.Clamp(roll * side / (FullLean * BikeLean), 0f, 1.25f);
            float braking = Mathf.Clamp01(Mathf.Abs(_at.Skid) / SkidYaw);
            Vector3 onSnow = skis + FootRest;
            onSnow.y = FootRest.y;
            onSnow.x += side * (FootOut + InsideOut * inside);
            onSnow.z += -InsideAhead * inside + 0.10f * braking;
            Quaternion snowFoot = Quaternion.Euler(-BrakeToesUp * braking, side * (4f + BrakeToesOut * braking), -0.6f * roll);
            onSnow.y += RiderBodyArt.SoleDepth * 0.5f * braking;    // on the heels of the little skis

            // Off it: on the pegs, or up and wide along a rail
            Vector3 onPeg = origin + frame * new Vector3(side * SnowBikeArt.PegX, SnowBikeArt.PegAnkleY, SnowBikeArt.PegAnkleZ);
            Quaternion pegFoot = frame * Quaternion.Euler(4f, side * 8f, 0f);
            Vector3 wide = origin + frame * new Vector3(side * 0.44f, 0.36f, 0.22f);
            Quaternion wideFoot = frame * Quaternion.Euler(-10f, side * 14f, side * 12f);
            Vector3 behind = pelvis + new Vector3(side * 0.10f, -0.03f, -0.80f);
            Quaternion behindFoot = Quaternion.Euler(143f, 0f, 0f);

            float off = Mathf.Max(_air, Mathf.Clamp01(_at.Lift / AirLift));
            Vector3 at = Vector3.Lerp(Vector3.Lerp(onSnow, onPeg, off), wide, _at.LegsWide);
            foot = Quaternion.Slerp(Quaternion.Slerp(snowFoot, pegFoot, off), wideFoot, _at.LegsWide);
            at = Vector3.Lerp(at, behind, _at.LegsOut);
            foot = Quaternion.Slerp(foot, behindFoot, _at.LegsOut);

            // The knees go forward and out, further out on the inside of a curve
            hint = Vector3.Lerp(new Vector3(side * (0.45f + 0.8f * inside + 0.5f * off), 0.5f, 1f), new Vector3(side * 0.2f, -1f, 0.1f), _at.LegsOut);
            knee = ProceduralAnimation.SolveTwoBone(hip, at, RiderPoseSolver.ThighLength, RiderPoseSolver.ShinLength, hint, out ankle);
        }

        // straight is the torso as it would be without a throw's lean, which the ball does not feel
        private void Arms(ref RiderPose pose, float dt, Quaternion upper, Quaternion straight, Vector3 pelvis, Vector3 origin, Quaternion frame,
            Vector3 head, Quaternion bars)
        {
            Vector3 gripLeft = head + bars * (new Vector3(-SnowBikeArt.GripX, SnowBikeArt.GripY, SnowBikeArt.GripZ) - SteerPoint);
            Vector3 gripRight = head + bars * (new Vector3(SnowBikeArt.GripX, SnowBikeArt.GripY, SnowBikeArt.GripZ) - SteerPoint);
            Quaternion fromBody = Quaternion.Inverse(upper);
            Vector3 left = Vector3.Lerp(pelvis + upper * _at.HandLeft, gripLeft, Snug(_at.GripLeft));
            Vector3 right = Vector3.Lerp(pelvis + upper * _at.HandRight, gripRight, Snug(_at.GripRight));

            Vector3 ski = head + bars * (new Vector3(-0.045f, 0.03f, 0.46f) - SteerPoint);
            Vector3 seat = origin + frame * new Vector3(0.07f, 0.60f, -0.37f);
            left = Vector3.Lerp(left, ski, Snug(_at.Ski));
            right = Vector3.Lerp(right, seat, Snug(_at.Seat));
            pose.IsGrabbing = _at.Ski > 0.5f || _at.Seat > 0.5f;
            pose.GrabPoint = _at.Ski > _at.Seat ? ski : seat;

            // Where the rider looks, seen from the torso, as on the board
            Vector3 look = Quaternion.Euler(_lookPitch, LookYawInRig() - _hopYaw, 0f) * Vector3.forward;
            Quaternion arm = RiderPoseSolver.ArmAim(fromBody * look, 0f, out float yaw, out float pitch);
            float kick = _shotTime >= 0f ? ProceduralAnimation.Envelope(_shotTime, 0.02f, 0.04f, RiderPoseSolver.RecoilDuration) : 0f;

            // The right hand off the bars to throw (both to hold the toy rifle)
            if (_aimWeight > 0.001f)
            {
                Vector3 hold = _rifle
                    ? ThrowSwing.AimChest + arm * (RiderPoseSolver.RifleGrip + RiderPoseSolver.RecoilKick * kick)
                    : ThrowSwing.Ready(arm, _inView);
                float weight = Snug(_aimWeight);
                right = Vector3.Lerp(right, pelvis + upper * hold, weight);
                if (_rifle && _at.Ski < 0.5f) left = Vector3.Lerp(left, pelvis + upper * RiderPoseSolver.ForeHand(hold, arm), weight);
            }

            if (_throwTime >= 0f)
            {
                // Over, down and back to the bars (or to be drawn again)
                right = pelvis + upper * ThrowSwing.Hand(_throwTime, _swingFrom, arm, fromBody * (right - pelvis));
            }

            pose.AimWeight = _aimWeight;
            pose.WeaponRotation = upper * arm * Quaternion.Euler(-RiderPoseSolver.RecoilPitch * kick, 0f, 0f);
            pose.ReleasePoint = pelvis + straight * (ThrowSwing.AimChest
                + RiderPoseSolver.ArmAim(Quaternion.Inverse(straight) * look, 0f, out _, out _) * ThrowSwing.Release);

            // The head turns to the look within a neck's reach, level in a curve
            _headYaw = Mathf.MoveTowards(_headYaw, Mathf.Clamp(yaw, -RiderPoseSolver.HeadYawLimit, RiderPoseSolver.HeadYawLimit), 720f * dt);
            float headPitch = pitch * Mathf.Lerp(0.8f, 1f, _aimWeight);
            pose.HeadRotation = upper * Quaternion.Euler(Mathf.Clamp(headPitch, -62f, 45f), _headYaw, 0f);

            // One hand off the bars for a tall hat
            if (_hatHold.Weight > 0f)
            {
                pose.HatWeight = _hatHold.Weight;
                left = pelvis + upper * RiderPoseSolver.HandOnHat(_hatHold, fromBody * (left - pelvis), pose, _headYaw);
            }

            pose.ShoulderLeft = pelvis + upper * new Vector3(-RiderPoseSolver.ShoulderHalfWidth, RiderPoseSolver.ShoulderHeight, 0f);
            pose.ShoulderRight = pelvis + upper * new Vector3(RiderPoseSolver.ShoulderHalfWidth, RiderPoseSolver.ShoulderHeight, 0f);
            // The elbows are out at the sides here, however low the bars
            pose.ElbowHintLeft = upper * RiderPoseSolver.ElbowHintLeft;
            pose.ElbowHintRight = upper * RiderPoseSolver.ElbowHintRight;
            pose.ElbowLeft = ProceduralAnimation.SolveTwoBone(pose.ShoulderLeft, left,
                RiderPoseSolver.UpperArmLength, RiderPoseSolver.ForearmLength, pose.ElbowHintLeft, out pose.HandLeft);
            pose.ElbowRight = ProceduralAnimation.SolveTwoBone(pose.ShoulderRight, right,
                RiderPoseSolver.UpperArmLength, RiderPoseSolver.ForearmLength, pose.ElbowHintRight, out pose.HandRight);
        }

        private void Eyes(ref RiderPose pose, float dt, Quaternion upper, Vector3 pelvis, float nod)
        {
            // The view follows a third of the torso's bend and lean, as the board's does
            Quaternion lean = Quaternion.Euler(0f, 0f, -_at.BodyRoll * 0.3f) * Quaternion.Euler(Mathf.Min(_at.Bend, 45f) * 0.3f, 0f, 0f);
            pose.CameraPosition = pelvis + lean * new Vector3(0f, _eyeOffset, 0.04f);
            pose.CameraRotation = Quaternion.Euler(0f, _viewYaw, 0f) * Quaternion.Euler(nod, 0f, 0f);
            pose.ViewYaw = _viewYaw;
        }

        // From over the root to rig space: the rig turns about the middle of rider and bike in a flip, lies
        // along the slope, and is lifted off the snow by whatever would sink into it
        private void Settle(ref RiderPose pose, ref BikePlace bike, float dt)
        {
            Quaternion turn = Quaternion.Euler(0f, _hopYaw, 0f);
            var down = new Vector3(0f, -RigHeight, 0f);
            float hop = _hopTime < HopSeconds ? HopHeight * Mathf.Sin(Mathf.PI * _hopTime / HopSeconds) : 0f;

            Vector3 camera = pose.CameraPosition;
            Move(ref pose, turn, down);
            pose.CameraPosition = camera + down;
            bike.Position = turn * bike.Position + down;
            bike.Rotation = turn * bike.Rotation;
            pose.BoardPosition = turn * pose.BoardPosition + down;
            pose.BoardRotation = bike.Rotation;

            Quaternion along = Quaternion.Euler(_slope, 0f, 0f);
            pose.RigRotation = along * Quaternion.Euler(_flip, 0f, 0f);
            pose.RigPosition = along * new Vector3(0f, RigHeight, 0f) + new Vector3(0f, _rail + hop, 0f);

            // On the snow (or a deck) the ends of the skis stay on top of it: the tail, as the nose comes up
            float need = 0f;
            if (_air < 0.5f)
            {
                float fall = Mathf.Tan(_slope * Mathf.Deg2Rad), floor = _rail;
                for (int corner = 0; corner < 4; corner++)
                {
                    var end = new Vector3((corner & 1) == 0 ? -0.05f : 0.05f, (corner & 2) == 0 ? 0.02f : 0.06f,
                        (corner & 2) == 0 ? SnowBikeArt.TailZ : SnowBikeArt.TipZ);
                    Vector3 p = pose.RigPosition + pose.RigRotation * (bike.Position + bike.Rotation * end);
                    need = Mathf.Max(need, floor - SkiBite - p.z * fall - p.y);
                }
                Vector3 eyes = pose.RigPosition + pose.RigRotation * pose.CameraPosition;
                need = Mathf.Max(need, MinHeadClearance - eyes.y);
            }
            _raise = Mathf.Max(need, ProceduralAnimation.Damp(_raise, need, 12f, dt));
            pose.RigPosition.y += _raise;
        }

        internal static void Move(ref RiderPose pose, Quaternion turn, Vector3 by)
        {
            pose.Pelvis = turn * pose.Pelvis + by;
            pose.Neck = turn * pose.Neck + by;
            pose.Head = turn * pose.Head + by;
            pose.HipLeft = turn * pose.HipLeft + by;
            pose.KneeLeft = turn * pose.KneeLeft + by;
            pose.AnkleLeft = turn * pose.AnkleLeft + by;
            pose.HipRight = turn * pose.HipRight + by;
            pose.KneeRight = turn * pose.KneeRight + by;
            pose.AnkleRight = turn * pose.AnkleRight + by;
            pose.ShoulderLeft = turn * pose.ShoulderLeft + by;
            pose.ElbowLeft = turn * pose.ElbowLeft + by;
            pose.HandLeft = turn * pose.HandLeft + by;
            pose.ShoulderRight = turn * pose.ShoulderRight + by;
            pose.ElbowRight = turn * pose.ElbowRight + by;
            pose.HandRight = turn * pose.HandRight + by;
            pose.GrabPoint = turn * pose.GrabPoint + by;
            pose.ReleasePoint = turn * pose.ReleasePoint + by;
            pose.UpperBody = turn * pose.UpperBody;
            pose.Hips = turn * pose.Hips;
            pose.HeadRotation = turn * pose.HeadRotation;
            pose.WeaponRotation = turn * pose.WeaponRotation;
            pose.FootLeft = turn * pose.FootLeft;
            pose.FootRight = turn * pose.FootRight;
            pose.KneeHintLeft = turn * pose.KneeHintLeft;
            pose.KneeHintRight = turn * pose.KneeHintRight;
            pose.ElbowHintLeft = turn * pose.ElbowHintLeft;
            pose.ElbowHintRight = turn * pose.ElbowHintRight;
        }

        // A hand that has all but got there is there
        internal static float Snug(float weight) => Mathf.Clamp01(weight * 1.02f - 0.01f);

        #endregion
    }
}

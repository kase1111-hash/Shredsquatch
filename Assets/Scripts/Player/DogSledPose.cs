using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Procedural;
using Shredsquatch.Sleighs;

namespace Shredsquatch.Player
{
    /// <summary>Where the dogsled under the rider is, seen from the player's root: its middle on the snow, and how it is turned.</summary>
    public struct SledPlace
    {
        public Vector3 Position;
        public Quaternion Rotation;

        /// <summary>0 to 1: a foot kicks along (DogSledRules.Kick).</summary>
        public float Kick;
    }

    /// <summary>
    /// The rider on the runners of a dogsled: RiderPoseSolver's counterpart, with the same input and the same RiderPose. The boots on the
    /// two footboards and the hands on the handlebar, knees and elbows loose and the weight in the bends; low behind the bar in a crouch,
    /// a boot on the brake between the runners with the weight back, a foot off to kick along from a stand and up a rise. The left hand
    /// stays on the bar while the right one throws. Everything is measured from where the sled is drawn (DogTeamRig), so boots and hands
    /// are on it however it lies. In a wipeout and down a crevasse the body is the board solver's, as on the bike. Pure math.
    /// </summary>
    public sealed class DogSledPoseSolver
    {
        // The height the rig is measured from, over the boards
        private const float RigHeight = 0.75f;

        // Hips (up, ahead) from the boards and the torso's bend
        private static readonly Vector3 Standing = new Vector3(0f, 0.80f, -0.08f);
        private static readonly Vector3 Crouched = new Vector3(0f, 0.56f, -0.24f);
        private static readonly Vector3 Braking = new Vector3(0f, 0.72f, -0.17f);
        private const float StandingBend = 13f, CrouchedBend = 40f, BrakingBend = 18f, KickBend = 7f;

        private const float MaxLean = 26f, BodyLean = 0.5f, HipsPerDegree = 0.0042f, HipsAheadPerDegree = 0.005f;
        private const float KickSeconds = 0.95f;
        private const float HandInset = 0.03f, BarTop = 0.02f;
        private const float MaxSlope = 26f, Upright = 0.65f;    // of the slope under the sled: the body stands up from it as it can
        private const float BlendSeconds = 0.25f, MaxDeltaTime = 0.05f, MinLandingAirtime = 0.12f;
        private const float DrawnTwist = 20f, SwingTwist = -14f, DrawnBend = -6f, SwingBend = 9f;

        private struct Channels
        {
            public Vector3 Hips;
            public float Bend, Twist, Roll, Kick, Brake, Air;
        }

        private readonly float _eyeOffset;
        private readonly RiderPoseSolver _tumbler;

        private Channels _at;
        private float _slope, _time, _kickTime;
        private DampedSpring _compression;
        private float _lookYaw, _lookPitch, _headYaw;
        private float _aimWeight, _throwTime = -1f, _shotTime = -1f, _sinceShot, _throwLean;
        private Vector3 _swingFrom;
        private bool _rifle, _down;
        private HatHold _hatHold;
        private float _riding = 1f;     // 1 on the sled, 0 the wipeout's body

        public RiderPose Pose { get; private set; }

        /// <param name="eyeHeight">The eyes over the snow standing on the board, as for RiderPoseSolver.</param>
        /// <param name="tumbler">The board's solver, which draws the body in a wipeout.</param>
        public DogSledPoseSolver(float eyeHeight, RiderPoseSolver tumbler)
        {
            _eyeOffset = eyeHeight - RiderPoseSolver.HipHeight;
            _tumbler = tumbler;
            Reset();
        }

        /// <summary>A sled on level snow with its boards at the root, for as long as there is none to stand on.</summary>
        public static SledPlace Level => new SledPlace { Position = new Vector3(0f, 0f, -DogTeamRig.BoardZ), Rotation = Quaternion.identity };

        public void Reset()
        {
            _at = new Channels { Hips = Standing, Bend = StandingBend };
            _slope = _time = _kickTime = 0f;
            _compression.Reset();
            _lookYaw = _lookPitch = _headYaw = 0f;
            _aimWeight = _throwLean = 0f;
            _throwTime = _shotTime = -1f;
            _sinceShot = RiderPoseSolver.RifleHoldTime;
            _hatHold.Reset();
            _riding = 1f;
            _down = false;
            Pose = Build(0f, Level);
        }

        /// <summary>The knees take a landing; more airtime takes more.</summary>
        public void Land(float airTime)
        {
            if (airTime < MinLandingAirtime) return;
            _compression.Velocity += Mathf.Clamp(0.9f + airTime * 1.7f, 0.9f, 4.2f);
        }

        /// <summary>One overarm throw with the right hand.</summary>
        public void Throw()
        {
            _throwTime = 0f;
            _swingFrom = Quaternion.Inverse(Pose.UpperBody) * (Pose.HandRight - Pose.Pelvis);
        }

        /// <summary>The toy rifle's recoil.</summary>
        public void Shoot()
        {
            _shotTime = 0f;
            _sinceShot = 0f;
        }

        public RiderPose Step(in RiderPoseInput input, in SledPlace sled, float deltaTime)
        {
            float dt = Mathf.Clamp(deltaTime, 0f, MaxDeltaTime);
            _time += dt;

            bool wiped = input.Crashed || input.Recovering || input.Wipeout != WipeoutPhase.None || input.Falling;
            if (wiped && !_down) _tumbler.Reset();
            _down = wiped;
            float back = input.Wipeout == WipeoutPhase.GetUp ? WipeoutRules.Stand(input.WipeoutProgress) : 0f;
            _riding = wiped ? Mathf.Max(back, Mathf.MoveTowards(_riding, 0f, dt / BlendSeconds)) : Mathf.MoveTowards(_riding, 1f, dt / BlendSeconds);

            StepLook(input, dt);
            StepRide(input, sled, dt);

            RiderPose pose = Build(dt, sled);
            if (_riding < 1f)
            {
                RiderPoseInput body = input;
                body.Switch = false;
                body.SwayRoll = 0f;
                pose = BikePoseSolver.Blend(_tumbler.Step(body, deltaTime), pose, Mathf.SmoothStep(0f, 1f, _riding));
            }
            Pose = pose;
            return pose;
        }

        private void StepLook(in RiderPoseInput input, float dt)
        {
            if (_down) _throwTime = _shotTime = -1f;
            if (_throwTime >= 0f && (_throwTime += dt) >= ThrowSwing.Duration) _throwTime = -1f;
            if (_shotTime >= 0f && (_shotTime += dt) >= RiderPoseSolver.RecoilDuration) _shotTime = -1f;
            _sinceShot = Mathf.Min(_sinceShot + dt, RiderPoseSolver.RifleHoldTime + 1f);

            Vector3 look = input.AimDirection.sqrMagnitude > 0.000001f ? input.AimDirection.normalized : Vector3.forward;
            _lookYaw = BikePoseSolver.DampAngle(_lookYaw, Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg, 12f, dt);
            _lookPitch = ProceduralAnimation.Damp(_lookPitch, Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(look.y, -1f, 1f)) * Mathf.Rad2Deg, -70f, 70f), 12f, dt);

            _rifle = input.Rifle;
            float aim = !_down && (input.Aiming || (_rifle && _sinceShot < RiderPoseSolver.RifleHoldTime)) ? 1f : 0f;
            _aimWeight = ProceduralAnimation.Damp(_aimWeight, aim, aim > _aimWeight ? 14f : 8f, dt);
            _throwLean = ProceduralAnimation.Damp(_throwLean, _rifle ? 0f : ThrowSwing.Lean(_throwTime, _aimWeight), _throwTime >= 0f ? 20f : 10f, dt);

            bool leftFree = !_down && !_rifle && !input.Braking && _aimWeight < 0.05f && _throwTime < 0f;
            _hatHold.Step(input.HoldsHat && leftFree, input.SpeedKmh, dt);
        }

        private void StepRide(in RiderPoseInput input, in SledPlace sled, float dt)
        {
            bool airborne = !input.Grounded && !_down, crouched = input.Tucking && !input.Braking;
            float kick = airborne || _down ? 0f : Mathf.Clamp01(sled.Kick);
            float lean = Mathf.Clamp(float.IsNaN(input.Lean) ? 0f : input.Lean, -MaxLean, MaxLean);

            var to = new Channels
            {
                Hips = input.Braking ? Braking : crouched ? Crouched : Standing,
                Bend = input.Braking ? BrakingBend : crouched ? CrouchedBend : StandingBend + KickBend * kick,
                Roll = lean,
                Twist = 7f * Mathf.Clamp(input.Steer, -1f, 1f),
                Kick = kick,
                Brake = input.Braking && !airborne ? 1f : 0f,
                Air = airborne ? 1f : 0f
            };
            if (airborne)
            {
                // The knees give, and the sled comes up after them
                to.Hips.y = Mathf.Min(to.Hips.y, 0.72f);
                to.Bend += 6f;
            }
            float turnTo = Mathf.Max(_aimWeight, _throwTime >= 0f ? 1f : 0f);
            to.Twist += Mathf.Clamp(_lookYaw * 0.35f, -38f, 38f) * turnTo;

            float k = 1f - Mathf.Exp(-8f * dt);
            _at.Hips = Vector3.Lerp(_at.Hips, to.Hips, k);
            _at.Bend = Mathf.Lerp(_at.Bend, to.Bend, k);
            _at.Roll = Mathf.Lerp(_at.Roll, to.Roll, k);
            _at.Twist = Mathf.Lerp(_at.Twist, to.Twist, k);
            _at.Kick = Mathf.Lerp(_at.Kick, to.Kick, 1f - Mathf.Exp(-5f * dt));
            _at.Brake = Mathf.Lerp(_at.Brake, to.Brake, 1f - Mathf.Exp(-10f * dt));
            _at.Air = Mathf.Lerp(_at.Air, to.Air, k);

            // From one kick to the next only while one is going on: they begin with a foot on its board
            _kickTime = _at.Kick > 0.03f ? _kickTime + dt / KickSeconds : 0f;
            Vector3 ahead = sled.Rotation * Vector3.forward;
            float slope = Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(ahead.y, -1f, 1f)) * Mathf.Rad2Deg, -MaxSlope, MaxSlope);
            _slope = ProceduralAnimation.Damp(_slope, slope, 10f, dt);
            _compression.Step(0f, 170f, 17f, dt);
        }

        // Put together over the sled's boards, in the sled's own space
        private RiderPose Build(float dt, in SledPlace sled)
        {
            var pose = new RiderPose();
            float drop = Mathf.Clamp(_compression.Value, -0.04f, 0.18f), roll = _at.Roll;
            float kick = _at.Kick * (1f - _at.Brake), kicking = ((int)(_kickTime * 0.25f) & 1) == 0 ? 1f : -1f;
            Kick(_kickTime - Mathf.Floor(_kickTime), out float kickY, out float kickZ, out float tip);

            // Upright on a hill, as far as the hands reach the bar
            float stand = Upright * _slope;
            Vector3 hips = _at.Hips;
            hips.y = Mathf.Max(0.42f, hips.y - drop - 0.07f * kick * Mathf.Max(0f, -kickZ) * 2f);
            hips.x = roll * HipsPerDegree - 0.05f * kick * kicking + 0.01f * Mathf.Sin(1.9f * _time);
            hips.z = Mathf.Clamp(hips.z + HipsAheadPerDegree * Mathf.Abs(roll) - hips.y * Mathf.Tan(0.5f * stand * Mathf.Deg2Rad), -0.27f, 0.16f);
            float bend = Mathf.Max(-4f, _at.Bend - 0.6f * stand + 70f * Mathf.Max(0f, drop));

            Quaternion straight = Upper(roll, _at.Twist, bend);
            Quaternion upper = _throwLean < 0f
                ? Upper(roll, _at.Twist - DrawnTwist * _throwLean, bend - DrawnBend * _throwLean)
                : Upper(roll, _at.Twist + SwingTwist * _throwLean, bend + SwingBend * _throwLean);

            pose.Pelvis = hips;
            pose.Neck = hips + upper * new Vector3(0f, RiderPoseSolver.NeckHeight, 0f);
            pose.Head = hips + upper * new Vector3(0f, _eyeOffset - 0.02f, 0.02f);
            pose.UpperBody = upper;
            Quaternion seat = Quaternion.Euler(0f, 0.3f * _at.Twist, -0.35f * roll);
            pose.Hips = seat;
            pose.HipLeft = hips + seat * new Vector3(-RiderPoseSolver.HipHalfWidth, -0.03f, 0f);
            pose.HipRight = hips + seat * new Vector3(RiderPoseSolver.HipHalfWidth, -0.03f, 0f);
            Leg(-1f, kick, kicking, kickY, kickZ, tip, roll, pose.HipLeft, out pose.KneeLeft, out pose.AnkleLeft, out pose.FootLeft, out pose.KneeHintLeft);
            Leg(1f, kick, kicking, kickY, kickZ, tip, roll, pose.HipRight, out pose.KneeRight, out pose.AnkleRight, out pose.FootRight, out pose.KneeHintRight);

            Arms(ref pose, dt, upper, straight);

            Quaternion eyes = Quaternion.Euler(0f, 0f, -0.3f * roll) * Quaternion.Euler(Mathf.Min(bend, 45f) * 0.3f, 0f, 0f);
            pose.CameraPosition = hips + eyes * new Vector3(0f, _eyeOffset, 0.04f);
            pose.CameraRotation = Quaternion.identity;
            pose.BoardRotation = Quaternion.identity;

            // To the rig, which stands where the sled's boards are
            var down = new Vector3(0f, -RigHeight, 0f);
            BikePoseSolver.Move(ref pose, Quaternion.identity, down);
            pose.CameraPosition += down;
            pose.BoardPosition = down;
            pose.RigRotation = sled.Rotation;
            pose.RigPosition = sled.Position + sled.Rotation * new Vector3(0f, DogTeamRig.BoardY + RigHeight, DogTeamRig.BoardZ);
            return pose;
        }

        private static Quaternion Upper(float roll, float twist, float bend)
            => Quaternion.Euler(0f, 0f, -BodyLean * roll) * Quaternion.Euler(0f, twist, 0f) * Quaternion.Euler(bend, 0f, 0f);

        private void Leg(float side, float kick, float kicking, float kickY, float kickZ, float tip, float roll, Vector3 hip,
            out Vector3 knee, out Vector3 ankle, out Quaternion foot, out Vector3 hint)
        {
            var at = new Vector3(side * DogTeamRig.RunnerHalf, RiderBodyArt.SoleDepth, -0.02f);
            float toes = 0f, off = side == kicking ? kick : 0f, brake = side > 0f ? _at.Brake : 0f;
            if (off > 0f)
            {
                // Beside the runner, down on the snow and back along it
                var onSnow = new Vector3(side * 0.42f, RiderBodyArt.SoleDepth + kickY - DogTeamRig.BoardY * (kickY > 0.03f ? 0.4f : 1f), kickZ);
                at = Vector3.Lerp(at, onSnow, off);
                toes = tip * off;
            }
            // The claw's plate is between the runners
            at = Vector3.Lerp(at, new Vector3(0.03f, RiderBodyArt.SoleDepth + 0.02f, -0.04f), brake);
            foot = Quaternion.Euler(toes, side * 7f * (1f - brake), 0f);
            float inside = Mathf.Clamp(roll * side / MaxLean, 0f, 1f);
            hint = new Vector3(side * (0.22f + 0.45f * inside), 0f, 1f);
            knee = ProceduralAnimation.SolveTwoBone(hip, at, RiderPoseSolver.ThighLength, RiderPoseSolver.ShinLength, hint, out ankle);
        }

        // Off the board, down on the snow, back along it and up again: how high, how far along, and degrees the toes go down
        private static void Kick(float t, out float y, out float z, out float tip)
        {
            if (t < 0.25f)
            {
                float u = t / 0.25f;
                z = 0.14f * u;
                y = 0.1f * Mathf.Sin(Mathf.PI * u);
                tip = 0f;
            }
            else if (t < 0.6f)
            {
                float u = (t - 0.25f) / 0.35f;
                z = 0.14f - 0.6f * u;
                y = 0f;
                tip = 28f * u;
            }
            else
            {
                float u = (t - 0.6f) / 0.4f, ease = Mathf.SmoothStep(0f, 1f, u);
                z = -0.46f * (1f - ease);
                y = 0.17f * Mathf.Sin(Mathf.PI * u);
                tip = 28f * (1f - ease);
            }
        }

        private void Arms(ref RiderPose pose, float dt, Quaternion upper, Quaternion straight)
        {
            Vector3 pelvis = pose.Pelvis;
            var bar = new Vector3(DogTeamRig.GripX + HandInset, DogTeamRig.GripY - DogTeamRig.BoardY + BarTop, DogTeamRig.GripZ - DogTeamRig.BoardZ);
            var left = new Vector3(-bar.x, bar.y, bar.z);
            Vector3 right = bar;
            Quaternion fromBody = Quaternion.Inverse(upper);

            Vector3 look = Quaternion.Euler(_lookPitch, _lookYaw, 0f) * Vector3.forward;
            Quaternion arm = RiderPoseSolver.ArmAim(fromBody * look, 0f, out float yaw, out float pitch);
            float recoil = _shotTime >= 0f ? ProceduralAnimation.Envelope(_shotTime, 0.02f, 0.04f, RiderPoseSolver.RecoilDuration) : 0f;
            if (_aimWeight > 0.001f)
            {
                Vector3 hold = _rifle
                    ? ThrowSwing.AimChest + arm * (RiderPoseSolver.RifleGrip + RiderPoseSolver.RecoilKick * recoil)
                    : ThrowSwing.Ready(arm, 0f);
                float weight = BikePoseSolver.Snug(_aimWeight);
                right = Vector3.Lerp(right, pelvis + upper * hold, weight);
                if (_rifle) left = Vector3.Lerp(left, pelvis + upper * RiderPoseSolver.ForeHand(hold, arm), weight);
            }
            if (_throwTime >= 0f) right = pelvis + upper * ThrowSwing.Hand(_throwTime, _swingFrom, arm, fromBody * (right - pelvis));

            pose.AimWeight = _aimWeight;
            pose.WeaponRotation = upper * arm * Quaternion.Euler(-RiderPoseSolver.RecoilPitch * recoil, 0f, 0f);
            pose.ReleasePoint = pelvis + straight * (ThrowSwing.AimChest
                + RiderPoseSolver.ArmAim(Quaternion.Inverse(straight) * look, 0f, out _, out _) * ThrowSwing.Release);

            _headYaw = Mathf.MoveTowards(_headYaw, Mathf.Clamp(yaw, -RiderPoseSolver.HeadYawLimit, RiderPoseSolver.HeadYawLimit), 720f * dt);
            pose.HeadRotation = upper * Quaternion.Euler(Mathf.Clamp(pitch * Mathf.Lerp(0.8f, 1f, _aimWeight), -62f, 45f), _headYaw, 0f);

            if (_hatHold.Weight > 0f)
            {
                pose.HatWeight = _hatHold.Weight;
                left = pelvis + upper * RiderPoseSolver.HandOnHat(_hatHold, fromBody * (left - pelvis), pose, _headYaw);
            }

            pose.ShoulderLeft = pelvis + upper * new Vector3(-RiderPoseSolver.ShoulderHalfWidth, RiderPoseSolver.ShoulderHeight, 0f);
            pose.ShoulderRight = pelvis + upper * new Vector3(RiderPoseSolver.ShoulderHalfWidth, RiderPoseSolver.ShoulderHeight, 0f);
            pose.ElbowHintLeft = upper * RiderPoseSolver.ElbowHintLeft;
            pose.ElbowHintRight = upper * RiderPoseSolver.ElbowHintRight;
            pose.ElbowLeft = ProceduralAnimation.SolveTwoBone(pose.ShoulderLeft, left,
                RiderPoseSolver.UpperArmLength, RiderPoseSolver.ForearmLength, pose.ElbowHintLeft, out pose.HandLeft);
            pose.ElbowRight = ProceduralAnimation.SolveTwoBone(pose.ShoulderRight, right,
                RiderPoseSolver.UpperArmLength, RiderPoseSolver.ForearmLength, pose.ElbowHintRight, out pose.HandRight);
        }
    }
}

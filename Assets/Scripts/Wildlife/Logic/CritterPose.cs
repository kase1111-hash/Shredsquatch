using System;
using Shredsquatch.Art;
using Shredsquatch.Npc;

namespace Shredsquatch.Wildlife
{
    /// <summary>
    /// Procedural poses for the four-legged animals on the shared rig (CritterRig). Step takes
    /// what the animal is doing (CritterMotion, clamped here so a brain never has to), eases
    /// each kind of movement in and out, runs the gait and solves every bone.
    ///
    /// Gaits blend by speed: a four-beat walk, a trot on diagonal pairs and a gallop, each foot
    /// on the snow for its share of the stride and lifted through the rest; the stride rate
    /// follows the speed so a planted foot moves back under the body as fast as the animal
    /// moves forward (up to MaxRate; faster, the feet spend less of the stride down, and flat
    /// out they slide a little). Long strides run the body lower so the feet reach the snow,
    /// and a leg never snaps straight. Gaits change over a moment. Over the gait: the head
    /// looks (shared between the neck and the head, clamped), grazes or rises in alarm; the
    /// animal lies down (the fox curls nose to tail, an elk folds its legs under, the bear sits
    /// back), rears up on its hind legs, stumbles with its front end buckling, toboggans on its
    /// belly, or tucks its legs in a leap.
    ///
    /// Output per bone in the animal's own space (+Z the way it faces, the snow at y = 0): the
    /// joint position, the bone's axis (its +Y) and its front (its +Z), square to each other.
    /// Feet that came down during the last Step are listed for prints.
    /// </summary>
    public sealed class CritterPose
    {
        public readonly Vec3[] Position = new Vec3[CritterRig.BoneCount];
        public readonly Vec3[] Axis = new Vec3[CritterRig.BoneCount];
        public readonly Vec3[] Front = new Vec3[CritterRig.BoneCount];

        public const float MaxSpeed = 40f;
        public const float MaxTurnRate = 6f;
        public const float MaxLookPitch = 0.7f;
        public const float MaxStep = 0.1f;

        private const float Deg = MathF.PI / 180f;

        // How quickly the gait can go from a walk to a trot or from a trot to a gallop (a second)
        private const float GaitChange = 2f;

        // Past this share of its length a leg reaches out ever more slowly toward the next, so
        // its knee straightens gradually instead of snapping across
        private const float SoftReach = 0.97f;
        private const float FullReach = 0.998f;

        // Long strides: the body runs lower so the feet reach the snow at both ends of a stance
        // (up to this share of its height), and flat out each foot spends less of the stride down
        private const float MaxCrouch = 0.08f;
        private const float MinDuty = 0.15f;

        private static readonly Vec3 Up = NpcMath.Up;
        private static readonly Vec3 Fwd = NpcMath.Forward;
        private static readonly Vec3 Right = NpcMath.Right;
        private static readonly Vec3 Down = new Vec3(0f, -1f, 0f);
        private static readonly Vec3 Back = new Vec3(0f, 0f, -1f);

        // Walk (lateral four-beat), trot (diagonal pairs): where each foot comes down in the stride
        private static readonly float[] WalkOffset = { 0.25f, 0.75f, 0f, 0.5f };
        private static readonly float[] TrotOffset = { 0.5f, 1f, 0f, 0.5f };

        // The fox's tail, three bones: below straight back (degrees) standing, alert and running
        private static readonly float[] FoxTailHang = { 33f, 44f, 56f };
        private static readonly float[] FoxTailAlert = { 5f, 0f, -5f };
        private static readonly float[] FoxTailRun = { 12f, 6f, 2f };
        private const float WagDegrees = 48f, WagsASecond = 3.4f;     // the dog's
        private static readonly float[] FoxCurlYaw = { 32f, 110f, 168f };
        private static readonly float[] FoxCurlPitch = { 3f, 0f, 14f };

        // A stamping forefoot (the right one): how long one stamp takes, by when it is highest and by when it is down
        // again (shares of it), and how high and how far ahead it goes (shares of the leg)
        public const float StampSeconds = 0.5f;
        private const float StampTop = 0.5f;
        public const float StampDown = 0.62f;
        private const float StampHigh = 0.24f;
        private const float StampAhead = 0.14f;
        private const int StampLeg = 1;

        // Ears on bones of their own flick now and then, one after the other
        private const float EarFlickEvery = 4.3f;
        private const float EarFlickSeconds = 0.3f;

        private readonly CritterShape _shape;
        private readonly Vec3[] _hint = new Vec3[CritterRig.LegCount];
        private readonly Vec3[] _foot = new Vec3[CritterRig.LegCount];
        private readonly Vec3[] _footfalls = new Vec3[CritterRig.LegCount];
        private readonly int[] _footfallLegs = new int[CritterRig.LegCount];
        private readonly float[] _offset = new float[CritterRig.LegCount];

        private bool _snap = true;

        // Gait of the current step
        private float _phase;
        private float _gait;
        private float _duty;
        private float _sweep;
        private float _lift;
        private float _bob;
        private float _crouch;
        private float _walk;
        private float _trot;
        private float _gallop;
        private float _moving;
        private float _stamp;       // how far into a stamp, 0..1

        public CritterPose(CritterKind kind)
        {
            Kind = kind;
            _shape = CritterRig.Shape(kind);
            for (int i = 0; i < CritterRig.BoneCount; i++)
            {
                Axis[i] = Up;
                Front[i] = Fwd;
            }
            Solve();
        }

        public CritterKind Kind { get; }

        public CritterShape Shape => _shape;

        /// <summary>Where the animal is in its stride, 0..1.</summary>
        public float Phase => _phase;

        /// <summary>Seconds of Steps so far (wobbles, flaps).</summary>
        public float Time { get; private set; }

        // Each kind of movement as it shows now, eased in and out from what was asked
        public float Speed { get; private set; }
        public float TurnRate { get; private set; }
        public float LookYaw { get; private set; }
        public float LookPitch { get; private set; }
        public float Graze { get; private set; }
        public float Alert { get; private set; }
        public float Lie { get; private set; }
        public float Rear { get; private set; }
        public float Stumble { get; private set; }
        public float Slide { get; private set; }
        public float Air { get; private set; }
        public float EarsBack { get; private set; }
        public float Threat { get; private set; }
        public float Stamp { get; private set; }

        /// <summary>Feet that came down on the snow during the last Step.</summary>
        public int FootfallCount { get; private set; }

        /// <summary>Where a footfall came down: on the snow under that foot as the step left it (the animal's own space).</summary>
        public Vec3 Footfall(int index)
        {
            return index >= 0 && index < FootfallCount ? _footfalls[index] : Vec3.Zero;
        }

        /// <summary>Which leg a footfall was (0 front left, 1 front right, 2 hind left, 3 hind right).</summary>
        public int FootfallLeg(int index)
        {
            return index >= 0 && index < FootfallCount ? _footfallLegs[index] : 0;
        }

        /// <summary>The sole of a foot after the last solve (the animal's own space).</summary>
        public Vec3 Foot(int leg)
        {
            return _foot[Math.Clamp(leg, 0, CritterRig.LegCount - 1)];
        }

        /// <summary>The next Step goes straight to its pose instead of easing into it.</summary>
        public void Snap()
        {
            _snap = true;
        }

        /// <summary>A copy of motion with every value made finite and kept to what a body can show.</summary>
        public static CritterMotion Clamp(in CritterMotion motion)
        {
            CritterMotion m = motion;
            m.Speed = Finite(m.Speed, 0f, MaxSpeed);
            m.TurnRate = Finite(m.TurnRate, -MaxTurnRate, MaxTurnRate);
            m.LookYaw = Wrap(m.LookYaw);
            m.LookPitch = Finite(m.LookPitch, -MaxLookPitch, MaxLookPitch);
            m.Graze = Finite(m.Graze, 0f, 1f);
            m.Alert = Finite(m.Alert, 0f, 1f);
            m.Lie = Finite(m.Lie, 0f, 1f);
            m.Rear = Finite(m.Rear, 0f, 1f);
            m.Stumble = Finite(m.Stumble, 0f, 1f);
            m.Slide = Finite(m.Slide, 0f, 1f);
            m.EarsBack = Finite(m.EarsBack, 0f, 1f);
            m.Threat = Finite(m.Threat, 0f, 1f);
            m.Stamp = Finite(m.Stamp, 0f, 1f);
            return m;
        }

        /// <summary>
        /// Advance by dt seconds (clamped to 0..MaxStep) doing what motion says, and solve the
        /// pose. Lists the feet that came down meanwhile.
        /// </summary>
        public void Step(float dt, in CritterMotion motion)
        {
            dt = Finite(dt, 0f, MaxStep);
            CritterMotion m = Clamp(motion);
            bool snap = _snap;
            Ease(dt, m);
            Time += dt;
            if (Time > 3600f) Time -= 3600f;

            AdvanceGait(dt, m.Speed, snap);
            AdvanceStamp(dt);
            Solve();
            PlaceFootfalls();
        }

        #region Easing

        private void Ease(float dt, in CritterMotion m)
        {
            float air = m.Airborne ? 1f : 0f;
            if (_snap)
            {
                _snap = false;
                Speed = m.Speed;
                TurnRate = m.TurnRate;
                LookYaw = m.LookYaw;
                LookPitch = m.LookPitch;
                Graze = m.Graze;
                Alert = m.Alert;
                Lie = m.Lie;
                Rear = m.Rear;
                Stumble = m.Stumble;
                Slide = m.Slide;
                Air = air;
                EarsBack = m.EarsBack;
                Threat = m.Threat;
                Stamp = m.Stamp;
                return;
            }

            float follow = 1f - MathF.Exp(-6f * dt);
            Speed += (m.Speed - Speed) * follow;
            TurnRate += (m.TurnRate - TurnRate) * follow;
            LookYaw = Toward(LookYaw, m.LookYaw, 5f * dt);
            LookPitch = Toward(LookPitch, m.LookPitch, 3f * dt);
            Graze = Toward(Graze, m.Graze, 2.5f * dt);
            Alert = Toward(Alert, m.Alert, 4f * dt);
            Lie = Toward(Lie, m.Lie, 1.6f * dt);
            Rear = Toward(Rear, m.Rear, 5f * dt);
            Stumble = Toward(Stumble, m.Stumble, 7f * dt);
            Slide = Toward(Slide, m.Slide, 3f * dt);
            Air = Toward(Air, air, 6f * dt);
            EarsBack = Toward(EarsBack, m.EarsBack, 6f * dt);
            Threat = Toward(Threat, m.Threat, 5f * dt);
            Stamp = Toward(Stamp, m.Stamp, 8f * dt);
        }

        #endregion

        #region Gait

        private void AdvanceGait(float dt, float speed, bool snap)
        {
            CritterShape s = _shape;

            // Turning on the spot still steps the feet round
            float step = speed + MathF.Abs(TurnRate) * s.SpineHeight * 0.5f;

            // The gait for this speed (0 walk, 1 trot, 2 gallop), changed over a moment so the feet
            // shift to their new beat without skipping
            float gait = Smooth01((step - s.WalkTop) / Math.Max(0.01f, s.TrotFrom - s.WalkTop))
                + Smooth01((step - s.TrotTop) / Math.Max(0.01f, s.GallopFrom - s.TrotTop));
            _gait = snap ? gait : Toward(_gait, gait, GaitChange * dt);
            float trot = Math.Min(_gait, 1f);
            float gallop = Math.Max(_gait - 1f, 0f);
            _walk = 1f - trot;
            _trot = trot * (1f - gallop);
            _gallop = trot * gallop;

            _duty = Blend(s.Duty);
            float sweepMax = Blend(s.Sweep);
            float rateMin = Blend(s.Rate);
            _lift = Blend(s.Lift);
            _bob = Blend(s.Bob);
            for (int leg = 0; leg < CritterRig.LegCount; leg++)
            {
                _offset[leg] = _walk * WalkOffset[leg] + _trot * TrotOffset[leg] + _gallop * s.GallopOffset[leg];
            }

            // Slow: small steps at a slow rate; faster: longer strides, then a quicker rate
            float slow = 0.6f * sweepMax * rateMin / Math.Max(0.05f, _duty);
            float rate = Math.Max(rateMin * Clamp01(step / Math.Max(0.01f, slow)), step * _duty / Math.Max(0.01f, sweepMax));
            rate = Math.Min(rate, s.MaxRate) * (1f + 0.8f * Ease01(Stumble));
            if (rate > 1e-4f)
            {
                // Past the quickest rate each foot spends less of the stride down (to MinDuty),
                // keeping its sweep; faster still the sweep grows, and then the feet slide a little
                _duty = Math.Max(Math.Min(_duty, MinDuty), Math.Min(_duty, sweepMax * rate / step));
                _sweep = Math.Min(step * _duty / rate, sweepMax * 1.6f);
            }
            else
            {
                _sweep = 0.6f * sweepMax;
            }
            _crouch = Crouch();
            float moving = Smooth01(step / (0.25f * s.Scale));
            _moving = snap ? moving : Toward(_moving, moving, 4f * dt);

            float before = _phase;
            float advance = rate * dt;
            _phase = Frac(_phase + advance);

            FootfallCount = 0;
            if (advance <= 0f || Grounded() < 0.5f) return;

            for (int leg = 0; leg < CritterRig.LegCount; leg++)
            {
                float was = Frac(before + _offset[leg]);
                float now = Frac(_phase + _offset[leg]);
                if (now >= was) continue;

                // Where it stands is known once the legs are solved (PlaceFootfalls)
                _footfallLegs[FootfallCount] = leg;
                FootfallCount++;
            }
        }

        /// <summary>The stamping foot goes up and down on its own clock; each time it strikes the snow is a footfall.</summary>
        private void AdvanceStamp(float dt)
        {
            if (Stamp <= 0f)
            {
                _stamp = 0f;
                return;
            }

            float before = _stamp;
            _stamp += dt / StampSeconds;
            bool down = before < StampDown && _stamp >= StampDown;
            if (_stamp >= 1f) _stamp = Frac(_stamp);
            if (!down || Stamping() < 0.5f || FootfallCount >= CritterRig.LegCount) return;
            _footfallLegs[FootfallCount] = StampLeg;
            FootfallCount++;
        }

        /// <summary>How much of a stamp shows: only an animal standing on its feet stamps.</summary>
        private float Stamping()
        {
            return Ease01(Stamp) * (1f - _moving) * (1f - Ease01(Lie)) * (1f - Ease01(Rear)) * (1f - Ease01(Slide)) * (1f - Ease01(Air));
        }

        /// <summary>How high the stamping foot is, 0..1: up smoothly, struck down fast, then still.</summary>
        private float StampLift()
        {
            if (_stamp < StampTop) return Smooth01(_stamp / StampTop);
            if (_stamp >= StampDown) return 0f;
            float u = (_stamp - StampTop) / (StampDown - StampTop);
            return 1f - u * u;
        }

        /// <summary>
        /// Each foot that came down this step leaves its print under the sole as solved, not at the
        /// front of its sweep: by now the foot is up to a frame of travel into its stance, and a
        /// stumble or a stride longer than the leg puts it elsewhere again.
        /// </summary>
        private void PlaceFootfalls()
        {
            for (int i = 0; i < FootfallCount; i++)
            {
                Vec3 foot = _foot[_footfallLegs[i]];
                _footfalls[i] = new Vec3(foot.X, 0f, foot.Z);
            }
        }

        /// <summary>How far the body runs lower so each leg reaches the snow at both ends of its stance.</summary>
        private float Crouch()
        {
            CritterShape s = _shape;
            float half = 0.5f * _sweep;
            float need = 0f;
            for (int leg = 0; leg < CritterRig.LegCount; leg += 2)
            {
                float reach = SoftReach * (s.Upper(leg) + s.Lower(leg));
                float height = s.SpineHeight + s.Socket(leg).Y + _bob - s.GallopDrop * _gallop;
                need = Math.Max(need, height - MathF.Sqrt(Math.Max(0f, reach * reach - half * half)));
            }
            return Math.Min(need, MaxCrouch * s.SpineHeight);
        }

        /// <summary>How much the feet are stepping on the snow (not lying, rearing, sliding or in the air), 0..1.</summary>
        private float Grounded()
        {
            return _moving * (1f - Ease01(Lie)) * (1f - Ease01(Rear)) * (1f - Ease01(Slide)) * (1f - Ease01(Air));
        }

        private float Blend(float[] perGait)
        {
            return _walk * perGait[0] + _trot * perGait[1] + _gallop * perGait[2];
        }

        private float FootX(int leg, Vec3 socket)
        {
            return socket.X + CritterRig.Side(leg) * 0.03f * _shape.Scale * Ease01(Alert);
        }

        /// <summary>A foot's place in the gait, in the animal's own space, before any other pose blends over it.</summary>
        private Vec3 GaitFoot(int leg, float stepping)
        {
            Vec3 socket = _shape.Socket(leg);
            float p = Frac(_phase + _offset[leg]);
            float z;
            float y = 0f;
            if (p < _duty)
            {
                float u = p / Math.Max(1e-4f, _duty);
                z = _sweep * (0.5f - u);
            }
            else
            {
                float u = (p - _duty) / Math.Max(1e-4f, 1f - _duty);
                z = _sweep * (-0.5f + Smooth01(u));
                y = _lift * MathF.Sin(MathF.PI * u);
            }
            return new Vec3(FootX(leg, socket), y * stepping, socket.Z + z * stepping);
        }

        #endregion

        #region Solve

        private struct Frame
        {
            public Vec3 O, R, U, F;

            public Vec3 Point(Vec3 p)
            {
                return O + R * p.X + U * p.Y + F * p.Z;
            }

            public Vec3 Dir(Vec3 d)
            {
                return R * d.X + U * d.Y + F * d.Z;
            }
        }

        private static Frame MakeFrame(Vec3 origin, float yaw, float pitch, float roll)
        {
            Frame f;
            f.O = origin;
            f.R = Turn(Right, yaw, pitch, roll);
            f.U = Turn(Up, yaw, pitch, roll);
            f.F = Turn(Fwd, yaw, pitch, roll);
            return f;
        }

        // Roll about +Z (+ leans right), then pitch about +X (+ nose down), then yaw about +Y (+ turns right)
        private static Vec3 Turn(Vec3 v, float yaw, float pitch, float roll)
        {
            return NpcMath.YawY(NpcMath.PitchX(NpcMath.RollZ(v, roll), pitch), yaw);
        }

        private void Solve()
        {
            CritterShape s = _shape;
            float sc = s.Scale;
            bool fox = Kind == CritterKind.Fox;
            bool bear = Kind == CritterKind.Bear;

            float graze = Ease01(Graze);
            float alert = Ease01(Alert) * (1f - graze);
            float lie = Ease01(Lie);
            float rear = Ease01(Rear);
            float stumble = Ease01(Stumble);
            float slide = Ease01(Slide);
            float air = Ease01(Air);
            float stepping = Grounded();
            float gallop = _gallop * stepping;
            float cycle = MathF.PI * 2f * _phase;

            // --- The trunk's turn (degrees): gallop rocking and the spine's flex, the lean into turns
            float lean = Math.Clamp(TurnRate * Speed * 0.025f, -0.2f, 0.2f) / Deg;
            float pitch = 3f * gallop * MathF.Sin(cycle + 1f) + 4f * graze - 2f * alert;
            float roll = lean * (1f - lie);
            float flex = s.Flex * gallop * MathF.Sin(cycle);
            float chestPitch = flex;
            float hipsPitch = -flex;
            float chestYaw = 0f;
            float hipsYaw = 0f;

            if (lie > 0f)
            {
                pitch = Lerp(pitch, bear ? -48f : 0f, lie);
                chestPitch = Lerp(chestPitch, bear ? -8f : 0f, lie);
                hipsPitch = Lerp(hipsPitch, 0f, lie);
                if (fox)
                {
                    chestYaw = Lerp(chestYaw, -38f, lie);
                    hipsYaw = Lerp(hipsYaw, 38f, lie);
                }
            }
            if (slide > 0f)
            {
                pitch = Lerp(pitch, 4f, slide);
                chestPitch = Lerp(chestPitch, 0f, slide);
                hipsPitch = Lerp(hipsPitch, 0f, slide);
                roll = Lerp(roll, lean * 1.5f, slide);
            }
            if (rear > 0f)
            {
                pitch = Lerp(pitch, -RearPitch(), rear);
                chestPitch = Lerp(chestPitch, -6f, rear);
                hipsPitch = Lerp(hipsPitch, 0f, rear);
            }
            if (stumble > 0f)
            {
                pitch += 9f * stumble;
                chestPitch += 4f * stumble;
                roll += 14f * stumble * MathF.Sin(Time * 4.2f);
            }
            if (air > 0f)
            {
                pitch = Lerp(pitch, -6f, air);
            }

            float roll0 = roll * Deg;
            Frame hips = MakeFrame(Vec3.Zero, hipsYaw * Deg, (pitch + hipsPitch) * Deg, roll0);
            Frame chest = MakeFrame(Vec3.Zero, chestYaw * Deg, (pitch + chestPitch) * Deg, roll0);

            // --- Where the trunk sits: the gait's bob, then each pose's own height or anchor
            // Twice a stride at a walk or trot, once at a gallop
            float bob = _bob * stepping * Lerp(MathF.Cos(cycle * 2f), MathF.Sin(cycle), _gallop);
            Vec3 origin = new Vec3(0f, s.SpineHeight + bob - (s.GallopDrop * _gallop + _crouch * (1f - stumble)) * stepping - 0.02f * sc * graze - 0.015f * sc * alert, 0f);
            if (lie > 0f)
            {
                Vec3 rest;
                if (fox) rest = new Vec3(0f, 0.125f, 0f);
                else if (bear) rest = Anchor(hips, new Vec3(0f, -0.3f, -0.52f), new Vec3(0f, 0.08f, -0.32f));
                else rest = new Vec3(0f, 0.52f * sc, 0f);
                origin = NpcMath.Lerp(origin, rest, lie);
            }
            if (slide > 0f)
            {
                origin = NpcMath.Lerp(origin, new Vec3(0f, s.Belly, 0f), slide);
            }
            if (rear > 0f)
            {
                Vec3 hip = new Vec3(0f, s.HindSocket.Y, s.HindSocket.Z);
                origin = NpcMath.Lerp(origin, Anchor(hips, hip, new Vec3(0f, 0.97f * s.HindLeg, s.HindSocket.Z)), rear);
            }
            if (stumble > 0f)
            {
                origin = origin + Up * (-0.05f * s.FrontLeg * stumble);
            }
            hips.O = origin;
            chest.O = origin;

            Set(CritterBone.Hips, origin, hips.U, hips.F);
            Set(CritterBone.Chest, origin, chest.U, chest.F);

            SolveLegs(hips, chest, stepping, lie, rear, stumble, slide, air);
            SolveHead(chest, chestYaw, pitch + chestPitch, graze, alert, lie, rear, stumble, slide, air, gallop);
            SolveTail(hips, graze, alert, lie, slide, gallop, stepping);
        }

        /// <summary>Where the trunk's origin goes so that a point of the trunk (local, in frame's turn) lands on a spot.</summary>
        private static Vec3 Anchor(Frame frame, Vec3 local, Vec3 spot)
        {
            return spot - frame.Dir(local);
        }

        private float RearPitch()
        {
            switch (Kind)
            {
                case CritterKind.Bear: return 84f;
                case CritterKind.Fox: return 62f;
                default: return 58f;
            }
        }

        private void SolveLegs(Frame hips, Frame chest, float stepping, float lie, float rear, float stumble, float slide, float air)
        {
            CritterShape s = _shape;
            float sc = s.Scale;
            bool fox = Kind == CritterKind.Fox;
            bool bear = Kind == CritterKind.Bear;

            for (int leg = 0; leg < CritterRig.LegCount; leg++)
            {
                bool front = CritterRig.IsFront(leg);
                float side = CritterRig.Side(leg);
                Frame trunk = front ? chest : hips;
                Vec3 socketLocal = s.Socket(leg);
                float length = s.Upper(leg) + s.Lower(leg);

                Vec3 target = GaitFoot(leg, stepping);
                Vec3 hint = trunk.Dir(new Vec3(0f, 0f, s.Knee(leg)));

                if (leg == StampLeg && Stamp > 0f)
                {
                    float up = StampLift() * Stamping() * length;
                    target = target + new Vec3(0f, StampHigh * up, StampAhead * up);
                }

                if (lie > 0f)
                {
                    Vec3 rest;
                    Vec3 restHint;
                    if (fox)
                    {
                        // Folded inside the curl: front paws under the chin, hind feet under the belly
                        rest = front ? chest.Point(new Vec3(side * 0.045f - 0.07f, -0.12f, 0.38f)) : hips.Point(new Vec3(side * 0.09f, -0.12f, -0.1f));
                        restHint = front ? chest.Dir(new Vec3(side, 0.3f, 0f)) : hips.Dir(new Vec3(side * 0.3f, 1f, 0.3f));
                    }
                    else if (bear)
                    {
                        // Sitting back: front paws resting in front of the belly, hind feet out in front
                        rest = front ? chest.Point(new Vec3(side * 0.2f, -0.55f, 0.4f)) : new Vec3(side * 0.3f, 0f, -0.02f);
                        restHint = trunk.Dir(new Vec3(0f, 0f, s.Knee(leg)));
                    }
                    else
                    {
                        // Legs folded under: front knees forward, hocks back
                        rest = front ? chest.Point(socketLocal + new Vec3(side * 0.02f, -0.3f, -0.16f) * sc) : hips.Point(new Vec3(side * 0.25f, -0.45f, -0.33f) * sc);
                        restHint = front ? chest.Dir(new Vec3(0f, -0.3f, 1f)) : hips.Dir(Back);
                    }
                    target = NpcMath.Lerp(target, rest, lie);
                    hint = NpcMath.Lerp(hint, restHint, lie);
                }

                if (slide > 0f)
                {
                    // Tobogganing: forelegs stretched out in front, hind legs trailing, paws off the snow
                    Vec3 swept = front
                        ? chest.Point(socketLocal + new Vec3(side * 0.15f * length, -0.28f * length, 0.92f * length))
                        : hips.Point(socketLocal + new Vec3(side * 0.08f * length, -0.2f * length, -0.95f * length));
                    target = NpcMath.Lerp(target, swept, slide);
                    hint = NpcMath.Lerp(hint, trunk.Dir(new Vec3(side, 0.5f, 0f)), slide);
                }

                if (rear > 0f && front)
                {
                    // Up on the hind legs, the front paws held up in front
                    Vec3 raised = chest.Point(socketLocal + new Vec3(-side * 0.1f * length, -0.6f * length, 0.3f * length));
                    target = NpcMath.Lerp(target, raised, rear);
                }

                if (stumble > 0f && front)
                {
                    // The front end buckles: the front feet stop and fold under the shoulders
                    Vec3 shoulder = chest.Point(socketLocal);
                    Vec3 under = new Vec3(shoulder.X - side * 0.05f * length, 0f, shoulder.Z - 0.15f * length);
                    target = NpcMath.Lerp(target, under, stumble);
                }

                if (air > 0f)
                {
                    Vec3 tucked = front
                        ? chest.Point(socketLocal + new Vec3(0f, -0.45f * length, -0.12f * length))
                        : hips.Point(socketLocal + new Vec3(0f, -0.5f * length, -0.5f * length));
                    target = NpcMath.Lerp(target, tucked, air);
                }

                if (target.Y < 0f) target.Y = 0f;
                _hint[leg] = NpcMath.Normalize(hint, trunk.F);

                Vec3 socket = trunk.Point(socketLocal);
                target = InReach(socket, target, length);
                NpcMath.TwoBone(socket, target, s.Upper(leg), s.Lower(leg), _hint[leg], out Vec3 knee, out Vec3 end);
                _foot[leg] = end;
                SetLeg(CritterRig.Upper(leg), socket, knee, trunk.R);
                SetLeg(CritterRig.Lower(leg), knee, end, trunk.R);

                SolvePaw(leg, end, trunk.F);
            }
        }

        /// <summary>
        /// A foot's target, drawn in toward its socket as the leg nears full stretch: the leg
        /// reaches out ever more slowly and never quite straightens, so its knee can't snap.
        /// </summary>
        private static Vec3 InReach(Vec3 socket, Vec3 target, float length)
        {
            Vec3 to = target - socket;
            float distance = to.Length;
            float soft = SoftReach * length;
            if (distance <= soft) return target;
            float room = (FullReach - SoftReach) * length;
            float reach = soft + room * (1f - MathF.Exp((soft - distance) / room));
            return socket + to * (reach / distance);
        }

        /// <summary>
        /// The paw or hoof: flat on the snow while it bears weight, going with its leg as it
        /// lifts, and never tipping its toes, heel or side into the snow on the way.
        /// </summary>
        private void SolvePaw(int leg, Vec3 sole, Vec3 trunkFront)
        {
            CritterShape s = _shape;
            int lower = (int)CritterRig.Lower(leg);
            Vec3 level = NpcMath.Normalize(new Vec3(trunkFront.X, 0f, trunkFront.Z), Fwd);
            float planted = 1f - Smooth01(sole.Y / s.PawToe);
            Vec3 axis = Down;
            Vec3 front = level;
            for (int pass = 0; pass < 3; pass++)
            {
                axis = NpcMath.Normalize(NpcMath.Lerp(Axis[lower], Down, planted), Down);
                front = NpcMath.Square(NpcMath.Lerp(Front[lower], level, planted), axis, level);
                float side = Vec3.Cross(axis, front).Y;
                float low = Math.Min(front.Y * s.PawToe, -front.Y * s.PawHeel) - MathF.Abs(side) * s.PawWidth * 0.5f;
                if (planted >= 1f || sole.Y + low >= -1e-3f) break;
                planted = 1f - (1f - planted) * Clamp01(sole.Y / -low) * 0.9f;
            }
            Set(CritterRig.Paw(leg), sole, axis, front);
        }

        private void SolveHead(Frame chest, float chestYaw, float chestPitch, float graze, float alert, float lie,
            float rear, float stumble, float slide, float air, float gallop)
        {
            CritterShape s = _shape;
            bool fox = Kind == CritterKind.Fox;

            // Look: the neck and the head share the turn, each up to its own reach
            float reach = s.NeckYaw + s.HeadYaw;
            float look = Math.Clamp(LookYaw / Deg, -reach, reach) * (1f - graze);
            float neckYaw = look * s.NeckYaw / Math.Max(1f, reach);
            float headYaw = look - neckYaw;
            float lookPitch = LookPitch / Deg;

            // Degrees above the level for the neck, below it for the snout
            float neckPitch = s.NeckPitch - 0.5f * chestPitch - 0.4f * lookPitch;
            float headDown = s.HeadDown + 0.6f * lookPitch;
            float headRoll = 0f;

            neckPitch -= 15f * gallop;
            headDown -= 8f * gallop;
            neckPitch = Lerp(neckPitch, -s.GrazeNeck, graze);
            headDown = Lerp(headDown, s.GrazeHead, graze);
            neckPitch += 15f * alert;
            headDown -= 12f * alert;
            float threat = Ease01(Threat);
            if (threat > 0f)
            {
                // Down and forward, the brow (and what grows on it) first
                neckPitch = Lerp(neckPitch, -24f, threat);
                headDown = Lerp(headDown, 48f, threat);
            }
            if (Stamp > 0f) headDown += 9f * StampLift() * Stamping();

            if (lie > 0f)
            {
                if (fox)
                {
                    // Curled: the neck runs round to the left, the head lies back along the flank
                    neckYaw = Lerp(neckYaw, -62f, lie);
                    headYaw = Lerp(headYaw, -50f, lie);
                    neckPitch = Lerp(neckPitch, -20f, lie);
                    headDown = Lerp(headDown, 22f, lie);
                    headRoll = Lerp(headRoll, -70f, lie);
                }
                else
                {
                    neckPitch = Lerp(neckPitch, Kind == CritterKind.Bear ? 30f : s.NeckPitch, lie);
                }
            }
            if (slide > 0f)
            {
                // Chin down, nose forward
                neckPitch = Lerp(neckPitch, -22f, slide);
                headDown = Lerp(headDown, 12f, slide);
            }
            if (rear > 0f)
            {
                neckPitch = Lerp(neckPitch, 62f, rear);
                headDown = Lerp(headDown, -4f, rear);
            }
            if (stumble > 0f)
            {
                neckPitch = Lerp(neckPitch, -25f, stumble);
                headDown = Lerp(headDown, 35f, stumble);
                headRoll += 25f * stumble * MathF.Sin(Time * 4.2f + 1.3f);
            }
            if (air > 0f)
            {
                neckPitch += 6f * air;
            }

            float yaw = (chestYaw + neckYaw) * Deg;
            float up = neckPitch * Deg;
            Vec3 neckBase = chest.Point(s.NeckBase);
            Vec3 neckAxis = NpcMath.YawY(NpcMath.PitchX(Fwd, -up), yaw);
            Vec3 throat = NpcMath.YawY(NpcMath.PitchX(Down, -up), yaw);
            Set(CritterBone.Neck, neckBase, neckAxis, throat);

            Vec3 head = neckBase + neckAxis * s.NeckLength;
            float headTurn = yaw + headYaw * Deg;
            float down = headDown * Deg;
            float lean = headRoll * Deg + chest.R.Y * -0.5f;
            Vec3 snout = Turn(Fwd, headTurn, down, lean);
            Vec3 headUp = Turn(Up, headTurn, down, lean);
            Set(CritterBone.Head, head, headUp, snout);
            if (s.EarLength > 0f) SolveEars(alert, gallop);
        }

        /// <summary>
        /// Ears on bones of their own (CritterRig.Ear): out to the sides at ease, with a flick now and then, up and
        /// forward on guard, flat back along the neck when it has had enough.
        /// </summary>
        private void SolveEars(float alert, float gallop)
        {
            const int h = (int)CritterBone.Head;
            Frame head;
            head.O = Position[h];
            head.U = Axis[h];
            head.F = Front[h];
            head.R = Vec3.Cross(head.U, head.F);

            float flat = Math.Max(Ease01(EarsBack), 0.6f * gallop);
            for (int side = -1; side <= 1; side += 2)
            {
                float t = (Time + (side < 0 ? 0f : 0.37f * EarFlickEvery)) % EarFlickEvery / EarFlickSeconds;
                float flick = t < 1f ? 0.55f * MathF.Sin(MathF.PI * t) * (1f - alert) * (1f - flat) : 0f;
                Vec3 axis = NpcMath.Lerp(new Vec3(side * 0.8f, 0.55f, -0.1f), new Vec3(side * 0.42f, 0.9f, 0.12f), alert);
                axis = NpcMath.Lerp(axis, new Vec3(side * 0.42f, 0.1f, -0.9f), Math.Max(flat, flick));
                Vec3 open = NpcMath.Lerp(new Vec3(side * 0.3f, -0.1f, 1f), new Vec3(side, -0.4f, 0.3f), flat);
                Vec3 a = head.Dir(NpcMath.Normalize(axis, Up));
                Set(CritterRig.Ear(side), head.Point(new Vec3(side * _shape.EarSocket.X, _shape.EarSocket.Y, _shape.EarSocket.Z)), a,
                    NpcMath.Square(head.Dir(open), a, head.F));
            }
        }

        private void SolveTail(Frame hips, float graze, float alert, float lie, float slide, float gallop, float stepping)
        {
            CritterShape s = _shape;
            Vec3 at = hips.Point(s.TailSocket);
            float swish = 15f * Math.Max(_trot, _gallop) * stepping * MathF.Sin(MathF.PI * 2f * _phase);

            int bones = s.EarLength > 0f ? 1 : CritterRig.TailBones;     // the others are its ears
            for (int i = 0; i < bones; i++)
            {
                float hang;
                float yaw = 0f;
                if (Kind == CritterKind.Fox)
                {
                    hang = FoxTailHang[i];
                    hang = Lerp(hang, FoxTailRun[i], Math.Max(gallop, _trot * stepping));
                    hang = Lerp(hang, FoxTailAlert[i], alert);
                    hang = Lerp(hang, FoxTailHang[i] + 3f, graze);
                    yaw = i > 0 ? swish * i * 0.6f : 0f;
                    if (lie > 0f)
                    {
                        hang = Lerp(hang, FoxCurlPitch[i], lie);
                        yaw = Lerp(yaw, FoxCurlYaw[i], lie);
                    }
                }
                else if (Kind == CritterKind.Dog)
                {
                    // Up over its back and going from side to side, the tip further than the root; it streams back when it runs
                    float run = Math.Max(gallop, 0.35f * _trot * stepping);
                    hang = Lerp(s.TailHang - 16f * i - 50f * alert, -8f, run);
                    yaw = WagDegrees * (0.55f + 0.4f * i) * (1f - gallop) * (1f - 0.7f * lie) * MathF.Sin(MathF.PI * 2f * WagsASecond * Time - 0.5f * i);
                }
                else
                {
                    // Elk lift the tail to flash the pale rump when alarmed; a running tail streams back
                    hang = s.TailHang + 8f * i;
                    hang = Lerp(hang, 20f, gallop);
                    hang = Lerp(hang, Kind == CritterKind.Bear ? 10f : -60f, alert);
                    hang = Lerp(hang, s.TailHang + 25f, lie);
                }
                hang = Lerp(hang, 5f, slide);

                Vec3 local = NpcMath.YawY(NpcMath.PitchX(Back, -hang * Deg), yaw * Deg);
                Vec3 axis = NpcMath.Normalize(hips.Dir(local), Down);
                axis = RestOnSnow(at, axis, s.TailLength(i), s.TailRadius, hips.F);
                Set(CritterRig.Tail(i), at, axis, NpcMath.Square(Up, axis, Fwd));
                at = at + axis * s.TailLength(i);
            }
        }

        /// <summary>A bone's direction, lifted so that its far end rests on the snow instead of going into it.</summary>
        private static Vec3 RestOnSnow(Vec3 from, Vec3 axis, float length, float radius, Vec3 trunkFront)
        {
            if (length <= 0f || from.Y + axis.Y * length >= radius) return axis;
            float y = Math.Clamp((radius - from.Y) / length, -1f, 1f);
            Vec3 flat = NpcMath.Normalize(new Vec3(axis.X, 0f, axis.Z), new Vec3(-trunkFront.X, 0f, -trunkFront.Z));
            flat = NpcMath.Normalize(flat, Back);
            return NpcMath.Normalize(flat * MathF.Sqrt(1f - y * y) + Up * y, axis);
        }

        private void SetLeg(CritterBone bone, Vec3 from, Vec3 to, Vec3 right)
        {
            Vec3 axis = NpcMath.Normalize(to - from, Down);
            Vec3 front = Vec3.Cross(axis, right);
            front = front.Length > 1e-3f ? front * (1f / front.Length) : NpcMath.Square(Fwd, axis, Up);
            Set(bone, from, axis, front);
        }

        private void Set(CritterBone bone, Vec3 position, Vec3 axis, Vec3 front)
        {
            int i = (int)bone;
            axis = NpcMath.Normalize(axis, Up);
            Position[i] = position;
            Axis[i] = axis;
            Front[i] = NpcMath.Square(front, axis, Fwd);
        }

        #endregion

        #region Numbers

        private static float Finite(float value, float min, float max)
        {
            if (float.IsNaN(value) || float.IsInfinity(value)) return Math.Max(min, Math.Min(max, 0f));
            return value < min ? min : value > max ? max : value;
        }

        // An angle in -pi..pi (anything not finite is straight ahead)
        private static float Wrap(float angle)
        {
            if (float.IsNaN(angle) || float.IsInfinity(angle)) return 0f;
            float wrapped = (float)Math.IEEERemainder(angle, Math.PI * 2.0);
            return float.IsNaN(wrapped) ? 0f : wrapped;
        }

        private static float Toward(float value, float target, float maxDelta)
        {
            if (value < target) return Math.Min(target, value + maxDelta);
            return Math.Max(target, value - maxDelta);
        }

        private static float Frac(float x)
        {
            float f = x - MathF.Floor(x);
            return f >= 1f ? 0f : f;
        }

        private static float Clamp01(float x)
        {
            return x < 0f ? 0f : x > 1f ? 1f : x;
        }

        private static float Smooth01(float x)
        {
            x = Clamp01(x);
            return x * x * (3f - 2f * x);
        }

        private static float Ease01(float x)
        {
            return Smooth01(x);
        }

        private static float Lerp(float a, float b, float t)
        {
            return a + (b - a) * t;
        }

        #endregion
    }
}

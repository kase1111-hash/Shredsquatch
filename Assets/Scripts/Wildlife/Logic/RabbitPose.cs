using System;
using Shredsquatch.Art;

namespace Shredsquatch.Wildlife
{
    /// <summary>What a rabbit is doing this frame, in the terms its body is posed from; all zero is a rabbit sitting still.</summary>
    public struct RabbitMotion
    {
        /// <summary>Over the snow the way it faces, m/s: sets how fast, how far and how high it hops.</summary>
        public float Speed;

        /// <summary>-1..1: how hard it turns; + leans it to its right.</summary>
        public float Lean;

        /// <summary>0..1: up on its haunches, ears straight up.</summary>
        public float Alert;

        /// <summary>Where the head looks from the way the body faces, radians, + to the right.</summary>
        public float LookYaw;

        /// <summary>0..1: through its dive into the snow (0: not diving).</summary>
        public float Dive;

        /// <summary>The snow has dropped away under it: it hangs in the air, stretched out.</summary>
        public bool Airborne;
    }

    /// <summary>
    /// The rabbit's body posed by code, every frame: a loaf with a twitching nose, up on its
    /// haunches with its ears straight up, or hopping: off the long hind feet, stretched out in the
    /// air, down on the forepaws, the hind feet swung past them. The ears hang behind the body and
    /// flop at each landing; a binky twists it in the air. The hop's height is in the pose, so the
    /// root stays on the snow. Bones are in the root's space (root on the snow, facing +Z);
    /// Axis and Front are a bone's +Y and +Z. No garbage.
    /// </summary>
    public sealed class RabbitPose
    {
        /// <summary>The share of a hop spent in the air, and when in it the forefeet and then the hind feet come down.</summary>
        public const float Flight = 0.62f;
        private const float HindDown = 0.79f;

        private const float Degrees = MathF.PI / 180f;
        private const float EarStep = 1f / 120f;
        private const float EarStiff = 21f;
        private const float EarDamping = 0.3f;

        public const float BinkyDegrees = 40f;
        private const float BinkyLift = 0.14f;

        // The hop, as (part of the hop, value) keys, 0 as the hind feet leave the snow. Pitches are
        // degrees, nose up +; swings forward +
        private static readonly float[] BodyPitch = { 0f, 24f, 0.3f, 4f, 0.62f, -20f, 0.74f, -24f, 0.88f, 6f, 1f, 24f };
        private static readonly float[] ChestPitch = { 0f, -8f, 0.25f, -3f, 0.5f, -5f, 0.62f, -8f, 0.78f, -26f, 0.9f, -20f, 1f, -8f };
        private static readonly float[] Rump = { 0f, 0.035f, 0.3f, 0.02f, 0.62f, 0.03f, 0.74f, 0.07f, 0.86f, 0.025f, 1f, 0.035f };
        private static readonly float[] ForeSwing = { 0f, 15f, 0.15f, 78f, 0.5f, 66f, 0.62f, 24f, 0.76f, -42f, 0.84f, -58f, 0.93f, -20f, 1f, 15f };
        private static readonly float[] HindZ = { 0f, -0.15f, 0.12f, -0.2f, 0.42f, -0.19f, 0.62f, -0.03f, 0.79f, 0.16f, 0.88f, 0.04f, 1f, -0.15f };
        private static readonly float[] HindDrop = { 0f, 0.4f, 0.1f, 0f, 0.62f, 0f, 0.79f, 1f, 0.88f, 1f, 1f, 0.4f };
        private static readonly float[] ToeTurn = { 0f, 72f, 0.12f, 150f, 0.42f, 140f, 0.62f, 40f, 0.74f, 0f, 0.86f, 0f, 1f, 72f };

        /// <summary>Each bone's place and its +Y and +Z, in RabbitBone order.</summary>
        public readonly Vec3[] Position = new Vec3[RabbitRig.BoneCount];
        public readonly Vec3[] Axis = new Vec3[RabbitRig.BoneCount];
        public readonly Vec3[] Front = new Vec3[RabbitRig.BoneCount];

        private readonly Vec3[] _footfalls = new Vec3[4];
        private readonly bool[] _footfallHind = new bool[4];

        private readonly float[] _ear = new float[2];
        private readonly float[] _earRate = new float[2];

        private float _time;
        private float _phase;
        private float _run;
        private float _alert;
        private float _lean;
        private float _look;
        private float _lift;
        private float _binky;
        private float _binkyTurn = 1f;
        private float _lastBody;
        private float _diveFrom;
        private bool _diving;
        private bool _snap = true;

        /// <summary>A place and a way to face.</summary>
        private struct Frame
        {
            public Vec3 P, R, U, F;

            public Vec3 At(Vec3 local) => P + R * local.X + U * local.Y + F * local.Z;

            /// <summary>A frame at local in this one, turned right by yaw, then nose up by pitch, then leaning right by roll.</summary>
            public Frame Child(Vec3 local, float pitch, float yaw, float roll)
            {
                float cy = MathF.Cos(yaw), sy = MathF.Sin(yaw);
                float cp = MathF.Cos(pitch), sp = MathF.Sin(pitch);
                float cr = MathF.Cos(roll), sr = MathF.Sin(roll);

                Vec3 r = R * cy - F * sy;
                Vec3 f = F * cy + R * sy;
                Vec3 front = f * cp + U * sp;
                Vec3 up = U * cp - f * sp;
                return new Frame { P = At(local), R = r * cr - up * sr, U = up * cr + r * sr, F = front };
            }
        }

        /// <summary>How far through a hop it is, 0..1 (0: the hind feet leave the snow).</summary>
        public float Phase => _phase;

        /// <summary>A hop began during the last Step.</summary>
        public bool HopStarted { get; private set; }

        /// <summary>Feet that came down during the last Step.</summary>
        public int FootfallCount { get; private set; }

        /// <summary>Where footfall index came down, in the root's space.</summary>
        public Vec3 Footfall(int index) => _footfalls[index];

        /// <summary>Footfall index is a hind foot (a long print) rather than a forefoot (a round one).</summary>
        public bool IsHind(int index) => _footfallHind[index];

        /// <summary>How far the ears are laid back, degrees: 0 straight up from the head (left, right).</summary>
        public float EarBack(int ear) => _ear[ear];

        /// <summary>The next Step jumps straight to its pose instead of blending (after a spawn).</summary>
        public void Snap()
        {
            _snap = true;
            _phase = 0f;
            _binky = 0f;
            _diving = false;
        }

        /// <summary>The hop it is in is a binky: a twist in the air, a little higher; turn is the way round, -1 or 1.</summary>
        public void Binky(float turn)
        {
            _binky = 1f;
            _binkyTurn = turn < 0f ? -1f : 1f;
        }

        /// <summary>Startled: up it goes at once, twisting, whatever it was doing.</summary>
        public void Leap(float turn)
        {
            if (_phase <= 0f || _phase >= 0.5f * Flight) _phase = 0.01f;
            Binky(turn);
        }

        /// <summary>Advance by dt seconds and pose every bone.</summary>
        public void Step(float dt, in RabbitMotion motion)
        {
            HopStarted = false;
            FootfallCount = 0;
            if (!(dt >= 0f)) dt = 0f;
            dt = Math.Min(dt, 0.1f);
            _time = (_time + dt) % 1000f;

            float speed = motion.Speed > 0f ? Math.Min(motion.Speed, 100f) : 0f;
            bool moving = speed > 0.4f;

            float before = _phase;
            bool held = motion.Airborne && _phase > 0.3f && _phase < Flight;
            if ((moving || _phase > 0f) && !held && motion.Dive <= 0f)
            {
                _phase += RabbitRules.HopRate(speed) * dt;
                if (_phase >= 1f)
                {
                    // Standing still it finishes its hop and sits down
                    _phase = moving ? _phase - 1f : 0f;
                    if (moving) StartHop();
                }
                else if (before <= 0f)
                {
                    StartHop();
                }
            }

            Ease(ref _run, moving || _phase > 0f || motion.Dive > 0f ? 1f : 0f, 12f, dt);
            Ease(ref _alert, moving ? 0f : Clamp01(motion.Alert), 11f, dt);
            Ease(ref _lean, Math.Clamp(Finite(motion.Lean), -1f, 1f), 10f, dt);
            Ease(ref _look, Math.Clamp(Finite(motion.LookYaw), -1.9f, 1.9f), 9f, dt);

            float dive = Clamp01(motion.Dive);
            float body = Place(speed, dive);
            float rise = dt > 1e-5f && !_snap ? (body - _lastBody) / dt : 0f;
            _lastBody = body;

            MoveEars(dt, rise, dive);
            _snap = false;

            if (dive > 0f || motion.Airborne) return;
            if (Crossed(before, Flight)) Land(RabbitBone.Forepaws, false);
            if (Crossed(before, HindDown)) Land(RabbitBone.HindL, true);
        }

        private void StartHop()
        {
            HopStarted = true;
            _binky = 0f;
        }

        // The feet of one landing: the forepaws a little apart, or the two hind feet side by side
        private void Land(RabbitBone bone, bool hind)
        {
            for (int s = 0; s < 2; s++)
            {
                Vec3 at;
                if (hind)
                {
                    int foot = (int)RabbitBone.HindL + s;
                    at = Position[foot] + Front[foot] * (0.5f * RabbitRig.FootLength * RabbitRig.Scale);
                }
                else
                {
                    // One forepaw lands a little behind the other
                    float x = (s == 0 ? -1f : 1f) * RabbitRig.ForeX * RabbitRig.Scale;
                    at = Position[(int)bone] - Axis[(int)bone] * (RabbitRig.ForeLength * RabbitRig.Scale);
                    at = new Vec3(at.X + x, 0f, at.Z - s * 0.12f);
                }
                _footfalls[FootfallCount] = new Vec3(at.X, 0f, at.Z);
                _footfallHind[FootfallCount] = hind;
                FootfallCount++;
            }
        }

        #region The pose

        // Every bone but the ears; returns how high the body is, for the ears to hang behind
        private float Place(float speed, float dive)
        {
            float p = _phase;
            float run = _run;
            float still = 1f - run;
            float size = run * (0.45f + 0.55f * Clamp01(speed / 9f));

            if (dive > 0f && !_diving)
            {
                _diving = true;
                _diveFrom = _lift;
            }
            if (dive > 0f) p = 0.12f + 0.25f * dive;

            float q = p < Flight ? p / Flight : 0f;
            float air = p < Flight ? 4f * q * (1f - q) : 0f;
            float twist = _binky * (p < Flight ? MathF.Sin(MathF.PI * q) : 0f);
            _lift = run * air * (RabbitRules.HopHeight(speed) + BinkyLift * _binky);

            float pitch = size * Key(BodyPitch, p) + still * Lerp(15f, 64f, _alert);
            float height = RabbitRig.PelvisHeight + size * Key(Rump, p) + still * (0.02f * _alert + 0.003f * MathF.Sin(_time * 3.1f));
            float lift = _lift / RabbitRig.Scale;
            if (dive > 0f)
            {
                // Up, over and in: the ears go first and the white tail last
                lift = _diveFrom / RabbitRig.Scale * Clamp01(1f - 3f * dive) + 2.19f * dive - 3.05f * dive * dive;
                pitch = Lerp(22f, -88f, Smooth(Clamp01(dive / 0.72f)));
            }

            float roll = (25f * _lean * run + BinkyDegrees * twist * _binkyTurn) * Degrees;
            float yaw = 0.6f * BinkyDegrees * twist * _binkyTurn * Degrees;

            // Sitting its feet are under it; running the body hangs between them. It leans about the snow
            var root = new Frame { R = new Vec3(1f, 0f, 0f), U = Vec3.Up, F = new Vec3(0f, 0f, 1f) };
            Frame ground = dive > 0f ? root : root.Child(Vec3.Zero, 0f, 0f, roll * (1f - _binky));
            float sway = twist > 0f ? roll : 0f;
            Frame body = ground.Child(new Vec3(0f, height + lift, Lerp(-0.075f, -0.09f, run)), pitch * Degrees, yaw, sway);

            float bend = size * Key(ChestPitch, p) + still * Lerp(-10f, 6f, _alert);
            if (dive > 0f) bend = Lerp(-4f, -14f, dive);
            float look = still * _look;
            Frame chest = body.Child(RabbitRig.Waist, bend * Degrees, -0.5f * yaw, 0f);

            // The head stays nearly level whatever the body does; the nose twitches in spells
            float spell = MathF.Sin(_time * 1.3f) + MathF.Sin(_time * 0.47f + 1f);
            float twitch = still * (spell > 0.2f ? 2.2f * MathF.Sin(_time * 52f) : 0f);
            Frame head = dive > 0f
                ? chest.Child(RabbitRig.Neck, Lerp(-10f, 20f, dive) * Degrees, 0f, 0f)
                : ground.Child(Vec3.Zero, (0.2f * (pitch + bend) + 3f * still + twitch) * Degrees, look + 0.2f * yaw, 0.5f * sway);
            head.P = chest.At(RabbitRig.Neck);

            // Forelegs: down to the snow, swinging in the hop, dangling when it sits up
            float swing = size * Key(ForeSwing, p) + still * Lerp(4f, 34f, _alert);
            if (dive > 0f) swing = 70f;
            Frame shoulders = chest.Child(RabbitRig.Shoulders, 0f, 0f, 0f);
            Frame fore = root.Child(Vec3.Zero, swing * Degrees, 0f, dive > 0f ? 0f : roll);
            if (dive > 0f) fore = chest.Child(Vec3.Zero, swing * Degrees, 0f, 0f);
            fore.P = shoulders.P;

            Set(RabbitBone.Body, body);
            Set(RabbitBone.Chest, chest);
            Set(RabbitBone.Head, head);
            Set(RabbitBone.Forepaws, fore);

            Frame tail = body.Child(RabbitRig.Tail, (size * 25f + still * 4f * MathF.Sin(_time * 7f)) * Degrees, 0f, 0f);
            Set(RabbitBone.Scut, tail);

            for (int s = 0; s < 2; s++)
            {
                float side = s == 0 ? -1f : 1f;
                PlaceHind(ground, body, s, side, p, size, twist, dive);
            }

            if (dive <= 0f)
            {
                float sole = LowestFore();
                if (sole < 0f) Raise(RabbitBone.Forepaws, -sole);
                for (int bone = (int)RabbitBone.HindL; bone <= (int)RabbitBone.HindR; bone++)
                {
                    float low = LowestHind(bone);
                    if (low < 0f) Raise((RabbitBone)bone, -low);
                }
            }
            return body.P.Y;
        }

        private void PlaceHind(in Frame ground, in Frame body, int index, float side, float p, float size, float twist, float dive)
        {
            var bone = (RabbitBone)((int)RabbitBone.HindL + index);

            if (dive > 0f)
            {
                // Kicked out behind, soles up: the last of it to go
                Frame kick = body.Child(new Vec3(side * 0.062f, -0.045f, -0.075f), -150f * Degrees, 0f, 0f);
                Set(bone, kick);
                return;
            }

            // One foot leads the other a touch, as a rabbit's do
            float q = p + 0.02f * index;
            if (q >= 1f) q -= 1f;
            float reach = Key(HindZ, q);
            var planted = new Vec3(side * (RabbitRig.HindX + 0.012f * size), 0f, Lerp(-0.06f, reach - 0.05f, size));

            // In the air it hangs from the haunch, trailing and then swinging through
            Vec3 hung = body.At(new Vec3(side * 0.062f, -0.055f, Math.Clamp(reach + 0.06f, -0.085f, 0.09f)));
            float down = Lerp(1f, Key(HindDrop, q), size);
            float toes = size * Key(ToeTurn, q);
            Frame foot = ground.Child(planted, -toes * Degrees, side * 8f * (1f - size) * Degrees + 0.5f * twist * _binkyTurn, 0f);
            foot.P = Vec3.Lerp(hung, foot.P, down);
            Set(bone, foot);
        }

        // Springs hung from the head: laid back by a jump, thrown up by the fall, flopping at each landing
        private void MoveEars(float dt, float rise, float dive)
        {
            float still = 1f - _run;
            float rest = still * Lerp(44f, -3f, _alert) + _run * 46f;
            float target = rest + _run * Math.Clamp(13f * rise, -42f, 30f);
            if (dive > 0f) target = 70f;

            for (int s = 0; s < 2; s++)
            {
                // Sitting, one ear or the other flicks now and then
                float flick = MathF.Sin(_time * (s == 0 ? 0.83f : 0.61f) + 2f * s);
                float to = target + still * (flick > 0.985f ? 24f : 0f);
                if (_snap)
                {
                    _ear[s] = to;
                    _earRate[s] = 0f;
                }

                // The right ear is a little slower, so they never move as one
                float stiff = EarStiff * (s == 0 ? 1f : 0.86f);
                for (float left = dt; left > 0f; left -= EarStep)
                {
                    float h = Math.Min(left, EarStep);
                    _earRate[s] += (stiff * stiff * (to - _ear[s]) - 2f * EarDamping * stiff * _earRate[s]) * h;
                    _ear[s] += _earRate[s] * h;
                }
                if (_ear[s] < -20f || _ear[s] > 88f)
                {
                    _ear[s] = Math.Clamp(_ear[s], -20f, 88f);
                    _earRate[s] = 0f;
                }

                float side = s == 0 ? -1f : 1f;
                int h0 = (int)RabbitBone.Head;
                var head = new Frame { P = Unscaled(Position[h0]), U = Axis[h0], F = Front[h0] };
                head.R = Vec3.Cross(head.U, head.F);
                float spread = side * Lerp(15f, 9f, _alert * still) * Degrees;
                Frame ear = head.Child(new Vec3(side * RabbitRig.EarX, RabbitRig.EarY, RabbitRig.EarZ), _ear[s] * Degrees, 0f, spread);
                Set(s == 0 ? RabbitBone.EarL : RabbitBone.EarR, ear);
            }
        }

        private void Set(RabbitBone bone, in Frame frame)
        {
            int i = (int)bone;
            Position[i] = frame.P * RabbitRig.Scale;
            Axis[i] = frame.U;
            Front[i] = frame.F;
        }

        private static Vec3 Unscaled(Vec3 v) => v * (1f / RabbitRig.Scale);

        private void Raise(RabbitBone bone, float by)
        {
            Vec3 at = Position[(int)bone];
            Position[(int)bone] = new Vec3(at.X, at.Y + by, at.Z);
        }

        // The lowest corner of the forepaws
        private float LowestFore()
        {
            const int i = (int)RabbitBone.Forepaws;
            Vec3 up = Axis[i], front = Front[i], right = Vec3.Cross(up, front);
            float paw = Position[i].Y - RabbitRig.Scale * RabbitRig.ForeLength * up.Y;
            return paw - RabbitRig.Scale * (RabbitRig.ForeX + 0.015f) * MathF.Abs(right.Y) - RabbitRig.Scale * 0.025f * MathF.Abs(front.Y);
        }

        // The lowest corner of a hind foot's sole
        private float LowestHind(int i)
        {
            Vec3 up = Axis[i], front = Front[i], right = Vec3.Cross(up, front);
            float heel = -0.021f * front.Y;
            float toe = RabbitRig.FootLength * front.Y;
            float top = Math.Min(0f, 0.045f * up.Y);
            return Position[i].Y + RabbitRig.Scale * (Math.Min(heel, toe) + top - 0.027f * MathF.Abs(right.Y));
        }

        #endregion

        private bool Crossed(float before, float mark)
        {
            return before < mark && (_phase >= mark || _phase < before);
        }

        private void Ease(ref float value, float target, float rate, float dt)
        {
            value = _snap ? target : value + (target - value) * (1f - MathF.Exp(-rate * dt));
        }

        // The value at p between the keys (part, value, part, value...), eased from key to key
        private static float Key(float[] keys, float p)
        {
            for (int i = 2; i < keys.Length; i += 2)
            {
                if (p > keys[i]) continue;
                float from = keys[i - 2];
                float t = Clamp01((p - from) / (keys[i] - from));
                return Lerp(keys[i - 1], keys[i + 1], Smooth(t));
            }
            return keys[keys.Length - 1];
        }

        private static float Finite(float v) => float.IsNaN(v) || float.IsInfinity(v) ? 0f : v;

        private static float Clamp01(float v) => v > 0f ? Math.Min(v, 1f) : 0f;

        private static float Smooth(float t) => t * t * (3f - 2f * t);

        private static float Lerp(float a, float b, float t) => a + (b - a) * t;
    }
}

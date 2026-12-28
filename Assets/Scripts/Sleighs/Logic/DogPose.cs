using System;
using Shredsquatch.Art;
using Shredsquatch.Npc;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Sleighs
{
    /// <summary>What a sled dog does when it is not running.</summary>
    public enum DogRest
    {
        Stand,
        Sit,
        Lie
    }

    /// <summary>What a sled dog is doing this frame.</summary>
    public struct DogMotion
    {
        /// <summary>Over the snow (m/s), and turning (radians a second, + to the right).</summary>
        public float Speed, TurnRate;

        /// <summary>Where it turns its head (radians, + to the right).</summary>
        public float LookYaw;

        /// <summary>0..1, standing: it cannot wait to be off, hops in its harness and wags.</summary>
        public float Eager;

        public DogRest Rest;

        /// <summary>Off a lip: stretched out in a leap.</summary>
        public bool Airborne;
    }

    /// <summary>
    /// A sled dog's gaits and poses: a walk, a trot, and the lope a team keeps up all day, with both its moments in the air, stretched out
    /// after the push of the hind legs and gathered up after the front ones'. Its feet go back under it as fast as the snow does, as long
    /// as its legs can move so quickly. Standing it pants and hops to be off; it can sit and lie as well. In its own space: +Z the way
    /// it faces, the snow at y = 0. No engine, and nothing allocated a frame.
    /// </summary>
    public sealed class DogPose
    {
        public readonly Vec3[] Position = new Vec3[DogTeamRig.DogBones];
        public readonly Vec3[] Axis = new Vec3[DogTeamRig.DogBones];
        public readonly Vec3[] Front = new Vec3[DogTeamRig.DogBones];

        private const float Deg = MathF.PI / 180f, Turn = 2f * MathF.PI;

        /// <summary>From here on it lopes (m/s); up to there it walks.</summary>
        public const float LopeFrom = 5.2f, WalkTo = 1.2f;

        // The quickest a leg goes round (strides a second), and the least of a stride a foot is down for
        private const float MostRate = 3.9f, LeastDuty = 0.13f;

        // When in the stride each foot comes down (front left, front right, hind left, hind right): walk, trot, lope
        private static readonly float[] WalkTouch = { 0.25f, 0.75f, 0f, 0.5f }, TrotTouch = { 0.5f, 1f, 0f, 0.5f }, LopeTouch = { 0.45f, 0.57f, 0f, 0.11f };

        private readonly CritterShape _shape = DogTeamRig.Dog;
        private readonly Vec3[] _footfalls = new Vec3[4];
        private readonly Vec3[] _foot = new Vec3[4];
        private readonly float _own;

        private float _phase, _time, _speed, _turn, _look, _eager, _sit, _lie, _air, _gait, _moving;
        private bool _snap = true;

        /// <summary>own: 0 to 1, this dog's own way: a little quicker or slower than the others, and never in step with them.</summary>
        public DogPose(float own)
        {
            _own = own;
            Reset();
        }

        /// <summary>How far the tail curls up over the back: 1 a husky's, 0 straight.</summary>
        public float Curl = 1f;

        public void Reset()
        {
            _phase = Frac(_own * 7.31f);
            _time = _own * 41f;
            _snap = true;
            Step(0f, default);
            _snap = true;
        }

        public float Phase => _phase;

        /// <summary>Strides a second at a speed (m/s).</summary>
        public static float Rate(float speed)
        {
            return speed < 0.05f ? 0f : MathF.Min(MostRate, speed < LopeFrom ? 0.9f + 0.42f * speed : 2.1f + 0.105f * speed);
        }

        /// <summary>Feet that came down during the last step, and where on the snow.</summary>
        public int FootfallCount { get; private set; }
        public Vec3 Footfall(int i) => _footfalls[i];
        public Vec3 Foot(int leg) => _foot[leg];

        public void Step(float dt, in DogMotion motion)
        {
            dt = Math.Max(0f, Math.Min(0.1f, dt));
            Follow(dt, motion);
            _time = (_time + dt) % 3600f;

            float rate = Rate(_speed) * (0.965f + 0.07f * _own), before = _phase;
            _phase = Frac(_phase + rate * dt);
            Solve(rate);

            FootfallCount = 0;
            if (rate <= 0f || dt <= 0f || _air > 0.3f || _sit + _lie > 0.3f) return;
            for (int leg = 0; leg < 4; leg++)
            {
                float touch = Touch(leg);
                if (Frac(_phase - touch) < Frac(before - touch)) _footfalls[FootfallCount++] = new Vec3(_foot[leg].X, 0f, _foot[leg].Z);
            }
        }

        private void Follow(float dt, in DogMotion m)
        {
            float sit = m.Rest == DogRest.Sit ? 1f : 0f, lie = m.Rest == DogRest.Lie ? 1f : 0f, air = m.Airborne ? 1f : 0f;
            float gait = m.Speed < WalkTo ? 0f : m.Speed < LopeFrom ? 1f : 2f, moving = m.Speed > 0.05f ? 1f : 0f;
            if (_snap)
            {
                _snap = false;
                _speed = m.Speed;
                _turn = m.TurnRate;
                _look = m.LookYaw;
                _eager = m.Eager;
                _sit = sit;
                _lie = lie;
                _air = air;
                _gait = gait;
                _moving = moving;
                return;
            }
            float ease = 1f - MathF.Exp(-7f * dt);
            _speed += (m.Speed - _speed) * ease;
            if (m.Speed <= 0f && _speed < 0.05f) _speed = 0f;
            _turn += (m.TurnRate - _turn) * ease;
            _look += (m.LookYaw - _look) * ease;
            _eager = Toward(_eager, m.Eager, 2f * dt);
            _sit = Toward(_sit, sit, 1.6f * dt);
            _lie = Toward(_lie, lie, 1.3f * dt);
            _air = Toward(_air, air, 6f * dt);
            _gait = Toward(_gait, gait, 2.5f * dt);
            _moving = Toward(_moving, moving, 4f * dt);
        }

        private float Touch(int leg)
        {
            return _gait < 1f ? NpcMath.Lerp(WalkTouch[leg], TrotTouch[leg], _gait) : NpcMath.Lerp(TrotTouch[leg], LopeTouch[leg], _gait - 1f);
        }

        // Of a number for the walk, one for the trot and one for the lope
        private float Of(float walk, float trot, float lope) => _gait < 1f ? NpcMath.Lerp(walk, trot, _gait) : NpcMath.Lerp(trot, lope, _gait - 1f);

        private void Solve(float rate)
        {
            float sit = Smooth(_sit), lie = Smooth(_lie), air = Smooth(_air), still = Math.Max(sit, lie);
            float going = Smooth(_moving) * (1f - still) * (1f - air), lope = Math.Max(0f, _gait - 1f) * going, eager = Smooth(_eager) * (1f - _moving) * (1f - still) * (1f - air);
            float round = Turn * _phase;

            // The trunk: at a lope it rocks from the hind legs to the front ones, stretches after the one and gathers up after the other
            float pitch = -6.5f * lope * MathF.Cos(round - 0.7f), flex = 11f * lope * MathF.Cos(round - Turn * 0.86f);
            float up = Of(0.006f, 0.014f, 0.026f) * going * MathF.Cos(2f * round - Turn * 0.7f) - 0.02f * lope;

            // It cannot wait: up on its hind legs a little, and down, now and then
            float hop = MathF.Sin(Turn * (1.7f + 0.3f * _own) * _time + 9f * _own), spell = Smooth(1.6f * MathF.Sin(0.9f * _time + 17f * _own) + 0.2f);
            float rears = eager * spell * Math.Max(0f, hop);
            pitch -= 10f * rears;
            up += 0.02f * rears;

            float roll = Math.Max(-0.2f, Math.Min(0.2f, _turn * _speed * 0.02f)) / Deg * (1f - still);
            pitch = NpcMath.Lerp(pitch, -31f, sit);
            pitch = NpcMath.Lerp(pitch, 0f, lie);
            pitch = NpcMath.Lerp(pitch, 0f, air);
            flex = NpcMath.Lerp(flex, -5f, air);

            var hips = new Trunk(pitch - flex, roll);
            var chest = new Trunk(pitch + flex, roll);
            float height = _shape.SpineHeight + up;
            height = NpcMath.Lerp(height, 0.305f, sit);
            height = NpcMath.Lerp(height, 0.185f, lie);
            hips.At = chest.At = new Vec3(0f, height, 0.02f * lope * MathF.Sin(round));
            Set((int)DogBone.Hips, hips.At, hips.Up, hips.Ahead);
            Set((int)DogBone.Chest, chest.At, chest.Up, chest.Ahead);

            float duty = Math.Max(LeastDuty, Math.Min(Of(0.62f, 0.48f, 0.3f), Of(0.3f, 0.4f, 0.44f) * rate / Math.Max(0.05f, _speed)));
            float sweep = rate > 0f ? Math.Min(Of(0.3f, 0.4f, 0.44f), _speed * duty / rate) : 0f;
            for (int leg = 0; leg < 4; leg++) SolveLeg(leg, leg < 2 ? chest : hips, duty, sweep, rate, going, sit, lie, air, rears);

            SolveHead(chest, pitch + flex, lope, going, eager, sit, lie);
            SolveTail(hips, lope, going, eager, sit, lie);
        }

        private void SolveLeg(int leg, in Trunk trunk, float duty, float sweep, float rate, float going, float sit, float lie, float air, float rears)
        {
            bool front = leg < 2;
            float side = CritterRig.Side(leg);
            Vec3 socket = _shape.Socket(leg), root = trunk.Point(socket);

            // Under its joint, on the snow or on the way to the next place on it
            float p = Frac(_phase - Touch(leg)), z, y = 0f;
            if (p < duty) z = sweep * (0.5f - p / duty);
            else
            {
                // It leaves the snow going back, and comes down to it going back: in between it reaches out beyond both
                float u = (p - duty) / (1f - duty), back = Math.Min(0.95f, _speed * (1f - duty) / Math.Max(0.1f, rate));
                z = sweep * (-0.5f + u * u * (3f - 2f * u)) - back * u * (1f - u) * (1f - 2f * u);
                y = Of(0.06f, 0.09f, front ? 0.14f : 0.12f) * MathF.Sin(MathF.PI * MathF.Pow(u, front ? 0.85f : 1.1f));
            }
            var foot = new Vec3(socket.X * (1f - 0.25f * Math.Max(0f, _gait - 1f)), y * going, socket.Z + z * going);
            if (front) foot = foot + new Vec3(0f, 0.12f * rears, 0.04f * rears);
            Vec3 bend = trunk.Dir(new Vec3(0f, 0f, _shape.Knee(leg)));

            if (sit > 0f)
            {
                // The front legs straight under the shoulders, the hind ones folded with the knees out
                foot = NpcMath.Lerp(foot, front ? new Vec3(root.X, 0f, root.Z + 0.03f) : new Vec3(root.X + side * 0.045f, 0f, root.Z + 0.17f), sit);
                if (!front) bend = NpcMath.Lerp(bend, new Vec3(side * 0.35f, 0.7f, 1f), sit);
            }
            if (lie > 0f)
            {
                // Like the stone ones before a palace: forelegs along the snow ahead
                foot = NpcMath.Lerp(foot, front ? new Vec3(root.X + side * 0.015f, 0f, root.Z + 0.365f) : new Vec3(root.X + side * 0.11f, 0f, root.Z + 0.3f), lie);
                bend = NpcMath.Lerp(bend, front ? new Vec3(side * 0.2f, 0.4f, -1f) : new Vec3(side * 0.7f, 0.8f, 0.1f), lie);
            }
            if (air > 0f)
            {
                foot = NpcMath.Lerp(foot, trunk.Point(socket + (front ? new Vec3(0f, -0.2f, 0.32f) : new Vec3(0f, -0.2f, -0.38f))), air);
            }

            float upper = _shape.Upper(leg), lower = _shape.Lower(leg);
            // A leg that is nearly out goes no further, so its knee never snaps
            Vec3 way = foot - root;
            float most = 0.985f * (upper + lower);
            if (way.Length > most) foot = root + way * (most / way.Length);
            NpcMath.TwoBone(root, foot, upper, lower, bend, out Vec3 knee, out Vec3 end);
            _foot[leg] = end;
            SetLeg(DogTeamRig.Upper(leg), root, knee, trunk.Right);
            SetLeg(DogTeamRig.Lower(leg), knee, end, trunk.Right);
        }

        private void SolveHead(in Trunk chest, float pitch, float lope, float going, float eager, float sit, float lie)
        {
            float pant = MathF.Sin(Turn * 3.3f * _time + 5f * _own);
            // Down into the work with the back in one line, high at rest; the head keeps level while the chest rocks under it
            float neck = NpcMath.Lerp(56f, 27f, going) - 0.35f * pitch * (1f - Math.Max(sit, lie)) + 6f * eager;
            neck = NpcMath.Lerp(neck, 62f, sit);
            neck = NpcMath.Lerp(neck, 44f, lie);
            float nod = lope * 4f * MathF.Sin(Turn * _phase + 0.9f) + (1f - going) * 1.1f * pant;
            float down = NpcMath.Lerp(4f, 1f, going) + nod - 7f * eager;
            float look = Math.Max(-1.4f, Math.Min(1.4f, _look)) + (1f - going) * 0.22f * MathF.Sin(0.37f * _time + 23f * _own);

            Vec3 from = chest.Point(_shape.NeckBase), axis = NpcMath.YawY(NpcMath.PitchX(NpcMath.Forward, -neck * Deg), 0.45f * look);
            Vec3 throat = NpcMath.YawY(NpcMath.PitchX(new Vec3(0f, -1f, 0f), -neck * Deg), 0.45f * look);
            Set((int)DogBone.Neck, from, axis, throat);
            float tilt = 0.18f * look * (1f - going);
            Vec3 Head(Vec3 v) => NpcMath.YawY(NpcMath.PitchX(NpcMath.RollZ(v, tilt), down * Deg), look);
            Set((int)DogBone.Head, from + axis * _shape.NeckLength, Head(NpcMath.Up), Head(NpcMath.Forward));
        }

        private void SolveTail(in Trunk hips, float lope, float going, float eager, float sit, float lie)
        {
            // Up and curled over the back; on the run it streams behind with only the end still up
            float root = NpcMath.Lerp(64f, 36f, going) + 7f * lope * MathF.Sin(Turn * _phase + 2f), curl = NpcMath.Lerp(100f, 64f, going) * Curl;
            root = NpcMath.Lerp(root, 34f, sit);
            root = NpcMath.Lerp(root, 8f, lie);
            curl *= 1f - 0.35f * lie;
            float wag = ((1f - going) * (12f + 26f * eager) * (1f - 0.6f * lie) + 5f * going) * MathF.Sin(Turn * NpcMath.Lerp(2.3f, 3.6f, eager) * _time + 3f * _own);

            Vec3 at = hips.Point(_shape.TailSocket), along = Tail(root, wag);
            if (at.Y + along.Y * TailRoot < 0.06f) along = NpcMath.Normalize(new Vec3(along.X, (0.06f - at.Y) / TailRoot, along.Z), along);
            Set((int)DogBone.TailRoot, at, along, NpcMath.Square(NpcMath.Up, along, NpcMath.Forward));
            Vec3 end = Tail(root + curl, 1.7f * wag);
            Set((int)DogBone.TailEnd, at + along * TailRoot, end, NpcMath.Square(NpcMath.Up, end, NpcMath.Forward));
        }

        /// <summary>How long the tail's two bones are.</summary>
        public static float TailRoot => DogTeamRig.Dog.TailBase + 0.03f;
        public static float TailEnd => DogTeamRig.Dog.TailMid + 0.04f;

        // Degrees up from straight back
        private static Vec3 Tail(float up, float yaw) => NpcMath.YawY(new Vec3(0f, MathF.Sin(up * Deg), -MathF.Cos(up * Deg)), yaw * Deg);

        // Half of the trunk, turned about the middle of the spine
        private struct Trunk
        {
            public Vec3 At, Right, Up, Ahead;

            // pitch: nose down; roll: leaning to the right (degrees)
            public Trunk(float pitch, float roll)
            {
                At = Vec3.Zero;
                Right = NpcMath.PitchX(NpcMath.RollZ(NpcMath.Right, roll * Deg), pitch * Deg);
                Up = NpcMath.PitchX(NpcMath.RollZ(NpcMath.Up, roll * Deg), pitch * Deg);
                Ahead = NpcMath.PitchX(NpcMath.Forward, pitch * Deg);
            }

            public Vec3 Point(Vec3 own) => At + Dir(own);
            public Vec3 Dir(Vec3 own) => Right * own.X + Up * own.Y + Ahead * own.Z;
        }

        private void SetLeg(int bone, Vec3 from, Vec3 to, Vec3 right)
        {
            Vec3 axis = NpcMath.Normalize(to - from, new Vec3(0f, -1f, 0f));
            Set(bone, from, axis, NpcMath.Square(Vec3.Cross(axis, right), axis, NpcMath.Forward));
        }

        private void Set(int bone, Vec3 at, Vec3 axis, Vec3 front)
        {
            Position[bone] = at;
            Axis[bone] = axis;
            Front[bone] = front;
        }

        private static float Frac(float x) => x - MathF.Floor(x);

        private static float Smooth(float x)
        {
            x = NpcMath.Clamp01(x);
            return x * x * (3f - 2f * x);
        }

        private static float Toward(float value, float to, float most) => value < to ? Math.Min(to, value + most) : Math.Max(to, value - most);
    }
}

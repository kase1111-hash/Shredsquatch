using System;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Rendering;

namespace Shredsquatch.Player
{
    /// <summary>
    /// Draws a board trail: from the way the board has come (TrailPath), a few see-through layers a
    /// frame into one SoftMesh. Fire is a glow on the snow, curtains of flame off both edges, licks
    /// that tear off the board and embers; lightning two bolts over charged blue snow, with forks and
    /// sparks; the rainbow a floating ribbon of six bands with a sheen running down it and glints;
    /// GlitterTrail sparkles over a soft ribbon. All of them start under the board's nose. Engine-free:
    /// TrailFx puts it in the game.
    /// </summary>
    public sealed partial class TrailPainter
    {
        /// <summary>What the fullest trail needs.</summary>
        public const int MaxVertices = 1100;
        public const int MaxIndices = 4200;

        // Loose bits: embers, sparks or glints
        private struct Bit
        {
            public Vec3 At, Velocity;
            public float Age, Life, Size, Hue;
        }

        private readonly TrailPath _path = new TrailPath();
        private readonly Bit[] _bits = new Bit[TrailLooks.Embers];
        private int _nextBit;
        private float _dueBits;
        private TrailDefinition _look = Cosmetics.Trail(BoardTrailType.None);
        private bool _light;
        private TrailFrame _frame;
        private float _time;
        private float _lit;                 // 0 to 1: the board itself is alight (it dies down in the air)
        private uint _random = 0x2545F491u;

        /// <summary>The way the board has come.</summary>
        public TrailPath Path => _path;

        /// <summary>Loose bits in the air.</summary>
        public int Bits { get; private set; }

        /// <summary>The trail to draw; light draws fewer loose bits, for a phone.</summary>
        public void Show(TrailDefinition look, bool light)
        {
            _look = look;
            _light = light;
            Clear();
        }

        /// <summary>Everything gone at once.</summary>
        public void Clear()
        {
            _path.Clear();
            for (int i = 0; i < _bits.Length; i++) _bits[i].Life = 0f;
            Bits = 0;
            _dueBits = 0f;
            _lit = 0f;
        }

        /// <summary>The world has moved, and the trail with it.</summary>
        public void Shift(float dx, float dy, float dz)
        {
            _path.Shift(dx, dy, dz);
            var delta = new Vec3(dx, dy, dz);
            for (int i = 0; i < _bits.Length; i++) _bits[i].At += delta;
            _frame.At += delta;
        }

        /// <summary>dt seconds go by with the board as frame has it.</summary>
        public void Step(in TrailFrame frame, float dt)
        {
            _frame = frame;
            if (_look.Type == BoardTrailType.None || !(dt > 0f)) return;

            _time += dt;
            if (_time > 600f) _time -= 600f;    // whole strikes and seconds, so the sums stay fine

            _path.Step(dt);
            if (frame.Laying)
            {
                Vec3 head = frame.At + frame.Travel * TrailLooks.NoseReach;
                _path.Lay(head, frame.Side, TrailPath.Spacing(frame.Velocity.Length, _look.Seconds));
            }
            else
            {
                _path.Break();
            }
            _lit = TrailLooks.Clamp01(_lit + (frame.Laying ? dt : -dt) / 0.18f);

            FlyBits(dt);
            if (!frame.Laying) return;

            switch (_look.Type)
            {
                case BoardTrailType.Fire: ThrowEmbers(dt); break;
                case BoardTrailType.Rainbow: ThrowGlints(dt); break;
                case BoardTrailType.Lightning: ThrowSparks(dt); break;
                case GlitterTrail.Type: ThrowGlitter(dt); break;
            }
        }

        /// <summary>Writes the trail as it is now into mesh, for a camera at eye.</summary>
        public void Draw(SoftMesh mesh, in SoftEye eye)
        {
            switch (_look.Type)
            {
                case BoardTrailType.Fire: DrawFire(mesh, eye); break;
                case BoardTrailType.Rainbow: DrawRainbow(mesh, eye); break;
                case BoardTrailType.Lightning: DrawLightning(mesh, eye); break;
                case GlitterTrail.Type: DrawGlitter(mesh, eye); break;
            }
        }

        /// <summary>The share of a layer that adds its light: day's in full daylight, night's in the dark. Nothing adds in daylight snow's own white.</summary>
        private float Glow(float day, float night) => day + (night - day) * _frame.Dark;

        #region Along the trail

        /// <summary>
        /// A flat strip on the snow, width metres across and fading out over seconds: hot where the board
        /// is and cold at its end.
        /// </summary>
        private void Carpet(SoftMesh mesh, float width, float seconds, float lift, ArtColor hot, ArtColor cold, float alpha, float add)
        {
            int last = -1;
            for (int i = 0; i < _path.Count; i++)
            {
                ref readonly TrailSample place = ref _path.At(i);
                if (!mesh.HasRoom(2, 6)) return;

                float left = TrailLooks.Clamp01(1f - place.Age / seconds);

                // Comes in along the board's nose rather than with a cut edge across it
                float begin = i == 0 && _path.Laying ? 0f : 1f;
                ArtColor color = ArtColor.Lerp(cold, hot, left);
                Vec3 half = place.Side * (width * 0.5f * (0.75f + 0.25f * left));
                Vec3 at = place.At + new Vec3(0f, lift, 0f);
                float a = alpha * TrailLooks.Smooth(left) * begin;
                int now = mesh.Add(at - half, color, a, SoftAtlas.StreakU, SoftAtlas.StreakV0, add);
                mesh.Add(at + half, color, a, SoftAtlas.StreakU, SoftAtlas.StreakV1, add);
                if (last >= 0) mesh.Join(last, now, 2);
                last = place.Starts ? -1 : now;
                if (left <= 0f) last = -1;
                if (left <= 0f && !HasYounger(i, seconds)) return;
            }
        }

        // Older places are never younger than the ones before them
        private bool HasYounger(int i, float seconds) => i + 1 < _path.Count && _path.At(i + 1).Age < seconds;

        #endregion

        #region Loose bits

        private int BitCapacity(int full, int light) => Math.Min(_bits.Length, _light ? light : full);

        // Whole bits due this frame at rate a second, no more than a few after a long one
        private int DueBits(float rate, float dt)
        {
            _dueBits += (_light ? 0.5f : 1f) * rate * dt;
            int due = (int)_dueBits;
            _dueBits -= due;
            return Math.Min(due, 4);
        }

        private void Throw(int capacity, Vec3 at, Vec3 velocity, float life, float size, float hue)
        {
            _nextBit = (_nextBit + 1) % capacity;
            ref Bit bit = ref _bits[_nextBit];
            if (!(bit.Life > 0f)) Bits++;
            bit.At = at;
            bit.Velocity = velocity;
            bit.Age = 0f;
            bit.Life = life;
            bit.Size = size;
            bit.Hue = hue;
        }

        private void FlyBits(float dt)
        {
            if (Bits == 0) return;
            float drag, pull;
            switch (_look.Type)
            {
                case BoardTrailType.Fire: drag = 2f; pull = 0.6f; break;
                case BoardTrailType.Lightning: drag = 1.5f; pull = -7f; break;
                default: drag = 2.5f; pull = -0.4f; break;
            }

            float keep = MathF.Exp(-drag * dt);
            for (int i = 0; i < _bits.Length; i++)
            {
                ref Bit bit = ref _bits[i];
                if (!(bit.Life > 0f)) continue;
                bit.Age += dt;
                if (bit.Age >= bit.Life)
                {
                    bit.Life = 0f;
                    Bits--;
                    continue;
                }
                bit.Velocity *= keep;
                bit.Velocity.Y += pull * dt;
                bit.At += bit.Velocity * dt;
            }
        }

        /// <summary>A square that faces the eye, half as wide as high when tall is 2, turned by turn; its picture a cell.</summary>
        private static void Sprite(SoftMesh mesh, in SoftEye eye, Vec3 at, float halfWide, float halfHigh, float turn, SoftCell cell,
            ArtColor top, ArtColor foot, float alpha, float add)
        {
            if (alpha < 0.004f || !mesh.HasRoom(4, 6)) return;
            float sin = MathF.Sin(turn), cos = MathF.Cos(turn);
            Vec3 right = (eye.Right * cos + eye.Up * sin) * halfWide;
            Vec3 up = (eye.Up * cos - eye.Right * sin) * halfHigh;
            SoftAtlas.Cell(cell, out float u0, out float v0, out float u1, out float v1);
            int a = mesh.Add(at - right - up, foot, alpha, u0, v0, add);
            int b = mesh.Add(at + right - up, foot, alpha, u1, v0, add);
            int c = mesh.Add(at + right + up, top, alpha, u1, v1, add);
            int d = mesh.Add(at - right + up, top, alpha, u0, v1, add);
            mesh.Quad(a, b, c, d);
        }

        private Vec3 BoardPoint(float along, float across)
        {
            // along: -1 the leading end, 1 the trailing one; across: -1 left edge, 1 right
            return _frame.At + _frame.ToTail * along + _frame.ToEdge * across;
        }

        private float Range(float min, float max) => min + (max - min) * Next();

        private float Next()
        {
            _random ^= _random << 13;
            _random ^= _random >> 17;
            _random ^= _random << 5;
            return (_random >> 8) * (1f / 16777216f);
        }

        #endregion
    }
}

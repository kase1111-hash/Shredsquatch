using System;
using Shredsquatch.Art;
using Shredsquatch.Rendering;

namespace Shredsquatch.Tracks
{
    /// <summary>
    /// The snow dust in the air: a fixed pool of soft puffs, thrown by a board, a landing or a fall
    /// (SnowDustRules says how many), slowed by the air, carried by the wind, sinking, and thinning out
    /// where they meet the snow. Written out as squares that face the camera, bright where the sun
    /// is and dark at the foot: on white snow in full sun the shade is all that shows of them.
    /// Engine-free; SnowDust is its place in the game. Its own random stream, never the course's.
    /// </summary>
    public sealed class DustCloud
    {
        /// <summary>Points and triangle corners a puff is drawn with.</summary>
        public const int PuffVertices = 6;
        public const int PuffIndices = 12;

        // A puff's middle is kept this share of its size over the snow
        private const float Sit = 0.40f;

        // The snow under a puff is asked for again this often: it drifts a metre or two in its life
        private const float LookSeconds = 0.25f;

        // Seconds the puffs take to shrink when they cover too much, and to grow back
        private const float ShrinkSeconds = 0.08f;
        private const float GrowSeconds = 0.3f;

        // While they do, they may cover this many times the limit and no more: a phone has to fill it all
        private const float MostOver = 1.35f;

        private struct Puff
        {
            public Vec3 At, Velocity;
            public float Age, Life, Start, End, Alpha;
            public float Turn, Spin;
            public int Cell;

            // The snow under it, as a plane
            public Vec3 Ground, Normal;
            public bool HasGround;
            public float LookIn;
        }

        private readonly Puff[] _puffs;
        private readonly DustGround _ground;
        private int _next;
        private float _fit = 1f;        // the share of their size that would cover no more than the limit
        private float _gone;            // seconds stepped since the last drawing
        private uint _random = 0x6D2B79F5u;

        public DustCloud(int capacity, DustGround ground)
        {
            _puffs = new Puff[capacity];
            _ground = ground;
        }

        public int Capacity => _puffs.Length;

        /// <summary>Puffs in the air.</summary>
        public int Alive { get; private set; }

        /// <summary>How many whole pictures they covered when last drawn.</summary>
        public float Fill { get; private set; }

        /// <summary>The share of its own size every puff was last drawn at.</summary>
        public float Squeeze { get; private set; } = 1f;

        /// <summary>
        /// Raises count puffs beside a board whose middle is at at, going along travel (flat, one long)
        /// at velocity; side is the way they are thrown (-1 left, +1 right, 0 both), strength
        /// SnowDustRules.Strength, reach how far to either side of the middle the edge is.
        /// </summary>
        public void Plume(int count, Vec3 at, Vec3 travel, Vec3 velocity, float side, float reach, float strength)
        {
            var right = new Vec3(travel.Z, 0f, -travel.X);
            for (int n = 0; n < count; n++)
            {
                float way = side != 0f ? side : (Next() < 0.5f ? -1f : 1f);
                float along = Range(-0.65f, 0.05f);
                float size = Range(0.8f, 1.2f) * (0.55f + 0.45f * strength);
                Vec3 from = at + travel * along + right * (way * reach * Range(0.7f, 1.1f));
                Vec3 speed = velocity * (SnowDustRules.Carry * Range(0.92f, 1.04f))
                    + right * (way * SnowDustRules.OutSpeed * strength * Range(0.5f, 1f))
                    + new Vec3(0f, SnowDustRules.UpSpeed * (0.35f + 0.65f * strength) * Range(0.5f, 1f), 0f);
                Raise(from, speed, Range(SnowDustRules.LifeMin, SnowDustRules.LifeMax),
                    SnowDustRules.SizeStart * size, SnowDustRules.SizeEnd * size, 1f);
            }
        }

        /// <summary>
        /// Raises count puffs at once in a flat ring round at, out at spread m/s, all of them going
        /// along with push; each opens to size metres.
        /// </summary>
        public void Ring(int count, Vec3 at, Vec3 push, float size, float spread)
        {
            float turned = Next() * 6.2831853f;
            for (int n = 0; n < count; n++)
            {
                float angle = turned + (n + Range(-0.3f, 0.3f)) * 6.2831853f / Math.Max(1, count);
                var way = new Vec3(MathF.Cos(angle), 0f, MathF.Sin(angle));
                Vec3 speed = push + way * (spread * Range(0.65f, 1.1f)) + new Vec3(0f, spread * 0.42f * Range(0.4f, 1f), 0f);
                Raise(at + way * 0.25f, speed, SnowDustRules.LandingLife * Range(0.65f, 1f),
                    size * 0.28f, size * Range(0.8f, 1.15f), 1f);
            }
        }

        private void Raise(Vec3 at, Vec3 velocity, float life, float start, float end, float alpha)
        {
            // Too many in the picture already: more would only be drawn smaller still
            if (_fit < 0.7f) return;

            ref Puff puff = ref _puffs[_next];
            _next = (_next + 1) % _puffs.Length;
            if (!(puff.Life > 0f)) Alive++;

            puff.At = at;
            puff.Velocity = velocity;
            puff.Age = 0f;
            puff.Life = life;
            puff.Start = start;
            puff.End = end;
            puff.Alpha = SnowDustRules.Alpha * alpha * Range(0.75f, 1f);
            puff.Turn = Range(-0.6f, 0.6f);
            puff.Spin = Range(-0.7f, 0.7f);
            puff.Cell = (int)(Next() * 4f) & 3;
            puff.HasGround = false;
            puff.LookIn = 0f;
            Look(ref puff);
        }

        private void Look(ref Puff puff)
        {
            puff.LookIn = LookSeconds * Range(0.8f, 1.2f);
            if (_ground == null || !_ground(puff.At.X, puff.At.Z, out float height, out Vec3 normal) || !(normal.Y > 0.1f)) return;
            puff.Ground = new Vec3(puff.At.X, height, puff.At.Z);
            puff.Normal = normal;
            puff.HasGround = true;
        }

        // Metres over the snow the puff knows of
        private static float Over(in Puff puff, Vec3 point)
        {
            if (!puff.HasGround) return 10f;
            return Vec3.Dot(point - puff.Ground, puff.Normal);
        }

        /// <summary>dt seconds go by, in a wind of windX m/s across the slope.</summary>
        public void Step(float dt, float windX)
        {
            if (Alive == 0 || !(dt > 0f)) return;
            _gone += dt;

            float keep = MathF.Exp(-SnowDustRules.Drag * dt);
            float wind = windX * SnowDustRules.WindShare;
            for (int i = 0; i < _puffs.Length; i++)
            {
                ref Puff puff = ref _puffs[i];
                if (!(puff.Life > 0f)) continue;

                puff.Age += dt;
                if (puff.Age >= puff.Life)
                {
                    puff.Life = 0f;
                    Alive--;
                    continue;
                }

                puff.Velocity.X = wind + (puff.Velocity.X - wind) * keep;
                puff.Velocity.Y = -SnowDustRules.Settle + (puff.Velocity.Y + SnowDustRules.Settle) * keep;
                puff.Velocity.Z *= keep;
                puff.At += puff.Velocity * dt;
                puff.Turn += puff.Spin * dt;

                puff.LookIn -= dt;
                if (puff.LookIn <= 0f) Look(ref puff);

                float least = Sit * SizeOf(puff);
                float over = Over(puff, puff.At);
                if (over < least) puff.At += puff.Normal * (least - over);
            }
        }

        private static float SizeOf(in Puff puff) => SnowDustRules.SizeAt(puff.Start, puff.End, puff.Age / puff.Life);

        /// <summary>
        /// Writes every puff in front of the eye into mesh: lit and shade are the light on loose snow
        /// (SnowLight, linear), limit the whole pictures they may cover together
        /// (MostOver times that for a moment, when a crowd comes close to the lens).
        /// </summary>
        public void Draw(SoftMesh mesh, in SoftEye eye, ArtColor lit, ArtColor shade, float limit)
        {
            float gone = _gone;
            _gone = 0f;
            Fill = 0f;
            if (Alive == 0)
            {
                _fit = Squeeze = 1f;
                return;
            }

            // Too much of the picture: every puff is drawn smaller. Eased both ways, or one puff coming
            // close to the lens, or passing it, would make all the others jump in size
            _fit = Fit(eye, 1f, limit);
            if (_fit != Squeeze)
            {
                float ease = 1f - MathF.Exp(-gone / (_fit < Squeeze ? ShrinkSeconds : GrowSeconds));
                Squeeze = Fit(eye, Squeeze + (_fit - Squeeze) * ease, limit * MostOver);
            }

            lit = Sunny(lit, shade);

            // Oldest first: the freshest snow, nearest the board, lies over the rest
            for (int n = 0; n < _puffs.Length; n++)
            {
                ref readonly Puff puff = ref _puffs[(_next + n) % _puffs.Length];
                if (puff.Life > 0f && eye.Depth(puff.At) > 0.7f) Write(mesh, puff, eye, lit, shade);
            }
        }

        // The share of their size, squeeze at most, at which the puffs cover no more than limit; Fill is what
        // they cover then. One the picture's edge cuts through gives up less of its share than the
        // rest, so it takes a second look or a third
        private float Fit(in SoftEye eye, float squeeze, float limit)
        {
            Fill = FillAt(eye, squeeze);
            for (int look = 0; look < 4 && Fill > limit; look++)
            {
                squeeze *= 0.995f * MathF.Sqrt(limit / Fill);
                Fill = FillAt(eye, squeeze);
            }
            return squeeze;
        }

        // The whole pictures the puffs cover, each drawn at a share squeeze of its size
        private float FillAt(in SoftEye eye, float squeeze)
        {
            float fill = 0f;
            for (int i = 0; i < _puffs.Length; i++)
            {
                if (!(_puffs[i].Life > 0f)) continue;
                Vec3 to = _puffs[i].At - eye.Position;
                fill += SnowDustRules.ScreenShare(SizeOf(_puffs[i]) * squeeze, Vec3.Dot(to, eye.Forward), Vec3.Dot(to, eye.Right),
                    Vec3.Dot(to, eye.Up), eye.TanHalfFov, eye.Aspect);
            }
            return fill;
        }

        /// <summary>
        /// The sunny side of a puff. Light comes from all round a cloud of grains and through it, so it
        /// is as bright as the sun makes it but takes half its colour from the shade: a low sun by
        /// itself would leave yellow puffs over rosy snow. At night it is a little brighter than the snow,
        /// or it would hang there like smoke.
        /// </summary>
        public static ArtColor Sunny(ArtColor lit, ArtColor shade)
        {
            float bright = Grey(lit), dim = Grey(shade);
            if (!(bright > 1e-4f) || !(dim > 1e-4f)) return lit;

            float gain = 1f + 0.7f * TrailLight.Dark(lit.R, lit.G, lit.B);
            float own = 0.35f, shades = 0.35f * bright / dim, white = 0.30f * bright;
            return new ArtColor(
                MathF.Min(1f, (lit.R * own + shade.R * shades + white) * gain),
                MathF.Min(1f, (lit.G * own + shade.G * shades + white) * gain),
                MathF.Min(1f, (lit.B * own + shade.B * shades + white) * gain));
        }

        private static float Grey(ArtColor c) => 0.2126f * c.R + 0.7152f * c.G + 0.0722f * c.B;

        private void Write(SoftMesh mesh, in Puff puff, in SoftEye eye, ArtColor lit, ArtColor shade)
        {
            float alpha = puff.Alpha * SnowDustRules.AlphaAt(puff.Age, puff.Life);
            if (alpha < 0.004f || !mesh.HasRoom(PuffVertices, PuffIndices)) return;

            float half = 0.5f * SizeOf(puff) * Squeeze;
            float sin = MathF.Sin(puff.Turn), cos = MathF.Cos(puff.Turn);
            Vec3 right = (eye.Right * cos + eye.Up * sin) * half;
            Vec3 up = (eye.Up * cos - eye.Right * sin) * half;
            SoftAtlas.Cell((SoftCell)puff.Cell, out float u0, out float v0, out float u1, out float v1);

            // Three rows, so it can thin out over its lower half alone
            int first = mesh.VertexCount;
            for (int row = 0; row < 3; row++)
            {
                float t = row - 1f;
                float v = v0 + (v1 - v0) * row * 0.5f;
                for (int side = 0; side < 2; side++)
                {
                    float s = side * 2f - 1f;
                    Vec3 at = puff.At + right * s + up * t;
                    float high = 0.5f + 0.5f * (t * cos + s * sin);       // 0 its foot, 1 its top
                    ArtColor color = ArtColor.Lerp(shade, lit, 0.35f + 0.65f * Clamp01(high));
                    float clear = Clamp01(Over(puff, at) / SnowDustRules.GroundFade);
                    mesh.Add(at, color, alpha * clear, side == 0 ? u0 : u1, v, 0f);
                }
            }
            mesh.Join(first, first + 2, 2);
            mesh.Join(first + 2, first + 4, 2);
        }

        /// <summary>The world has moved, and everything in the air with it.</summary>
        public void Shift(float dx, float dy, float dz)
        {
            var delta = new Vec3(dx, dy, dz);
            for (int i = 0; i < _puffs.Length; i++)
            {
                _puffs[i].At += delta;
                _puffs[i].Ground += delta;
            }
        }

        public void Clear()
        {
            for (int i = 0; i < _puffs.Length; i++) _puffs[i].Life = 0f;
            Alive = 0;
            Fill = 0f;
            _gone = 0f;
            _fit = Squeeze = 1f;
        }

        /// <summary>Where the newest puff is (tests follow it); false when nothing is in the air.</summary>
        public bool TryNewest(out Vec3 at)
        {
            int newest = (_next - 1 + _puffs.Length) % _puffs.Length;
            at = _puffs[newest].At;
            return _puffs[newest].Life > 0f;
        }

        private float Range(float min, float max) => min + (max - min) * Next();

        private float Next()
        {
            _random ^= _random << 13;
            _random ^= _random >> 17;
            _random ^= _random << 5;
            return (_random >> 8) * (1f / 16777216f);
        }

        private static float Clamp01(float t) => t > 0f ? (t < 1f ? t : 1f) : 0f;
    }
}

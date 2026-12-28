using System;
using Shredsquatch.Art;

namespace Shredsquatch.Modes
{
    /// <summary>One snowball that the avalanche has thrown out ahead of itself.</summary>
    public struct FlyingSnowball
    {
        public bool Alive;
        public Vec3 At;             // its middle (world, m)
        public Vec3 Velocity;       // m/s
        public float Radius;
        public float Angle;         // degrees it has turned as it rolls, for the look
        public float Age;
        public bool Passed;         // it has been level with the rider

        /// <summary>What happened to it in the last step.</summary>
        public SnowballNews News;
    }

    public enum SnowballNews
    {
        None,
        Bounced,        // it met the snow and goes on
        Thudded,        // it broke on the rider: a puff and no harm done
        Broke           // it has burst or rolled out of sight
    }

    /// <summary>
    /// The snowballs that come bounding down past a rider with the wall of snow close behind: thrown out ahead of it,
    /// faster than the rider, over every bump. They are harmless: one that meets the rider goes up in a puff.
    /// A fixed number, nothing allocated. Engine-free; the same for the same seed.
    /// </summary>
    public sealed class SnowballFlight
    {
        public const int Most = 24, LightMost = 12;

        /// <summary>m up the hill from the rider where they come into being, out of sight behind the view.</summary>
        public const float Behind = 24f, BehindSpread = 10f;

        /// <summary>m to either side of the rider's line they come down in.</summary>
        public const float Aside = 17f;

        /// <summary>m/s faster than the rider.</summary>
        public const float Slowest = 10f, Fastest = 19f;

        public const float LeastRadius = 0.12f, MostRadius = 0.55f;

        /// <summary>m past the rider, and s, after which one is gone.</summary>
        public const float Ahead = 75f, LongestLife = 8f;

        /// <summary>m from the rider's middle in which one breaks on them, besides its own radius.</summary>
        public const float RiderRadius = 0.55f, RiderMiddle = 0.9f, RiderHalf = 0.9f;

        /// <summary>This share of them is thrown right at the rider.</summary>
        public const float AtTheRider = 0.14f;

        private const float Gravity = 9.81f;
        private const float LongestStep = 0.05f;

        private readonly FlyingSnowball[] _balls = new FlyingSnowball[Most];
        private uint _rng;
        private float _due;

        public SnowballFlight(int seed)
        {
            _rng = unchecked((uint)seed * 2654435761u) | 1u;
        }

        public int Count => _balls.Length;
        public ref readonly FlyingSnowball this[int i] => ref _balls[i];

        public int Alive { get; private set; }

        /// <summary>The snow's height (world, m) at x, z.</summary>
        public Func<float, float, float> Ground { get; set; }

        public void Clear()
        {
            for (int i = 0; i < _balls.Length; i++) _balls[i] = default;
            Alive = 0;
            _due = 0f;
        }

        /// <summary>The world moved.</summary>
        public void Shift(float dx, float dy, float dz)
        {
            for (int i = 0; i < _balls.Length; i++) _balls[i].At += new Vec3(dx, dy, dz);
        }

        /// <summary>
        /// One frame: rate new ones a second, at most so many at once (Most, LightMost). rider: the feet; its
        /// velocity is what they are faster than.
        /// </summary>
        public void Step(float dt, Vec3 rider, Vec3 riderVelocity, float rate, int most)
        {
            for (int i = 0; i < _balls.Length; i++) _balls[i].News = SnowballNews.None;
            if (!(dt > 0f) || Ground == null) return;

            _due = rate > 0f ? MathF.Min(2f, _due + rate * dt) : 0f;
            while (_due >= 1f)
            {
                _due -= 1f;
                if (Alive < Math.Min(most, _balls.Length)) Throw(rider, riderVelocity);
            }

            for (int i = 0; i < _balls.Length; i++)
            {
                if (!_balls[i].Alive) continue;
                for (float left = dt; left > 0f && _balls[i].Alive; left -= LongestStep) Move(ref _balls[i], MathF.Min(left, LongestStep), rider);
                if (!_balls[i].Alive) Alive--;
            }
        }

        private void Throw(Vec3 rider, Vec3 going)
        {
            int free = 0;
            while (free < _balls.Length && _balls[free].Alive) free++;
            if (free >= _balls.Length) return;

            float faster = Range(Slowest, Fastest), behind = Behind + BehindSpread * Next();
            float arrival = behind / faster;
            float small = Next();
            float radius = LeastRadius + (MostRadius - LeastRadius) * small * small;

            float aside;
            if (Next() < AtTheRider) aside = Range(-0.4f, 0.4f);
            else
            {
                float u = Range(-1f, 1f);
                aside = MathF.Sign(u) * (1.6f + (Aside - 1.6f) * MathF.Abs(u));
            }
            float across = Range(-1.2f, 1.2f);
            float x = rider.X + going.X * arrival + aside - across * arrival, z = rider.Z - behind;
            _balls[free] = new FlyingSnowball
            {
                Alive = true,
                At = new Vec3(x, Ground(x, z) + radius + Range(0f, 1.5f), z),
                Velocity = new Vec3(going.X * 0.6f + across, Range(0f, 3f), MathF.Max(6f, going.Z) + faster),
                Radius = radius,
                Angle = Range(0f, 360f)
            };
            Alive++;
        }

        private void Move(ref FlyingSnowball b, float dt, Vec3 rider)
        {
            b.Age += dt;
            float before = b.At.Z - rider.Z;
            b.Velocity.Y -= Gravity * dt;
            b.At += b.Velocity * dt;
            b.Angle += b.Velocity.Z * dt / b.Radius * (180f / MathF.PI) * 0.5f;
            if (b.Angle > 3600f) b.Angle -= 3600f;

            float floor = Ground(b.At.X, b.At.Z) + b.Radius * 0.8f;
            if (b.At.Y < floor)
            {
                // Off the snow again, the harder it came the higher, and never quite still
                b.At.Y = floor;
                float down = -b.Velocity.Y;
                b.Velocity.Y = MathF.Min(7f, 1.2f + 0.35f * MathF.Max(0f, down) + 2.6f * Next());
                if (b.News == SnowballNews.None) b.News = SnowballNews.Bounced;
            }

            float after = b.At.Z - rider.Z;
            if (!b.Passed)
            {
                float reach = b.Radius + RiderRadius, aside = b.At.X - rider.X;
                float along = before > 0f ? before : after < 0f ? after : 0f;
                bool level = MathF.Abs(b.At.Y - rider.Y - RiderMiddle) < RiderHalf + b.Radius;
                if (level && aside * aside + along * along < reach * reach)
                {
                    b.Alive = false;
                    b.News = SnowballNews.Thudded;
                    return;
                }
                b.Passed = before > 0f;
            }
            if (after > Ahead || b.Age > LongestLife || float.IsNaN(b.At.Y))
            {
                b.Alive = false;
                b.News = SnowballNews.Broke;
            }
        }

        private float Next()
        {
            // xorshift32
            _rng ^= _rng << 13;
            _rng ^= _rng >> 17;
            _rng ^= _rng << 5;
            return (_rng >> 8) * (1f / 16777216f);
        }

        private float Range(float min, float max) => min + (max - min) * Next();
    }
}

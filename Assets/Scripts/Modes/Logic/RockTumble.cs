using System;
using Shredsquatch.Art;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// How a jagged rock turns as it rolls: over its own corners, whichever is lowest standing on the snow
    /// (RollingRockArt.Support), so it lurches and never sinks in. A corner that swings under it fast
    /// throws it a hand's breadth clear of the snow, and it comes down again. Its spin is capped, or a small
    /// rock would only flicker. Looks only: RockfallSim and AvalancheSim say where it is. Engine-free; the
    /// rotation is a quaternion as Unity has them.
    /// </summary>
    public struct RockTumble
    {
        /// <summary>Radians a second a rock turns at most.</summary>
        public const float MaxSpin = 14f;

        /// <summary>Degrees the axis it turns about leans off the level across its way: from TiltMin to TiltMax, to either side.</summary>
        public const float TiltMin = 10f, TiltMax = 20f;

        // A bound off a corner rises at most this share of its radius
        private const float Bound = 0.12f;

        // And it is never further than this share of its radius clear of the snow, as a flat side can come round under it
        // while it is up; only one that was thrown is
        private const float Clearance = 0.3f;
        private const float Gravity = 9.81f;

        /// <summary>Its rotation.</summary>
        public float X, Y, Z, W;

        /// <summary>Its middle over the snow under it, straight up (m).</summary>
        public float Height;

        /// <summary>How fast its middle rises off the snow (m/s).</summary>
        public float Rise;

        private float _lean;        // how much of its axis points along its way
        private bool _thrown;       // off the snow by Throw, until it is down again

        /// <summary>A rock at rest on the snow, turned as its seed has it: anyhow about its long axis, which lies nearly across its way (travelX, travelZ).</summary>
        public void Begin(int seed, float travelX, float travelZ)
        {
            var random = new ArtRandom(seed);
            float lean = random.Range(TiltMin, TiltMax) * (MathF.PI / 180f);
            _lean = MathF.Sin(random.Next() < 0.5f ? -lean : lean);

            X = Y = Z = 0f;
            W = 1f;
            Turn(new Vec3(1f, 0f, 0f), random.Range(0f, 2f * MathF.PI));
            // Unity's yaw: +x turns toward -z; across its way is (travelZ, -travelX)
            float yaw = travelX * travelX + travelZ * travelZ > 1e-6f ? MathF.Atan2(travelX, travelZ) : 0f;
            Turn(Vec3.Up, yaw + random.Range(-0.25f, 0.25f));
            Height = 0f;
            Rise = 0f;
            _thrown = false;
        }

        /// <summary>
        /// Rolls on for dt at (vx, vz) m/s over the snow, whose normal is normal, as a rock of this shape and
        /// radius. In the air it only turns, a radius over the height it falls from, and lands with a bound of its own.
        /// </summary>
        public void Step(float dt, int variant, bool small, float radius, float vx, float vz, Vec3 normal, bool inAir)
        {
            float speed = MathF.Sqrt(vx * vx + vz * vz);
            if (dt > 0f && speed > 0.05f)
            {
                float ux = vx / speed, uz = vz / speed;
                var axis = new Vec3(uz + ux * _lean, 0f, -ux + uz * _lean).Normalized();
                Turn(axis, Math.Min(MaxSpin, speed / Math.Max(0.05f, radius)) * dt);
            }

            if (inAir)
            {
                Height = radius;
                Rise = 0f;
                return;
            }

            float before = Height;
            float stands = Stands(variant, small, radius, normal);
            if (dt > 0f)
            {
                Rise -= Gravity * dt;
                Height += Rise * dt;
            }
            if (Height > stands && before > 0f)
            {
                float highest = stands + Clearance * radius;
                if (!_thrown && Height > highest)
                {
                    Height = highest;
                    Rise = Math.Min(0f, Rise);
                }
                return;
            }

            // On the snow: up with the corner under it, and off it if that is quick enough
            float most = MathF.Sqrt(2f * Gravity * Bound * radius);
            Rise = dt > 0f && before > 0f ? Math.Max(0f, Math.Min(most, (stands - before) / dt)) : 0f;
            Height = stands;
            _thrown = false;
        }

        /// <summary>Thrown up off the snow at rise m/s (it has landed off a wall).</summary>
        public void Throw(float rise)
        {
            if (rise <= Rise) return;
            Rise = rise;
            _thrown = true;
        }

        /// <summary>How high its middle is when its lowest corner stands on a slope of this normal (m, straight up).</summary>
        public float Stands(int variant, bool small, float radius, Vec3 normal)
        {
            float up = normal.Y > 0.2f ? normal.Y : 0.2f;
            return radius * RollingRockArt.Support(variant, small, Inside(normal * -1f)) / up;
        }

        /// <summary>A direction of the world in the rock's own space.</summary>
        public Vec3 Inside(Vec3 v) => Rotated(v, -X, -Y, -Z, W);

        /// <summary>A direction of the rock's own space in the world.</summary>
        public Vec3 Outside(Vec3 v) => Rotated(v, X, Y, Z, W);

        // On top of the turns so far, about an axis of the world (one long)
        private void Turn(Vec3 axis, float angle)
        {
            float s = MathF.Sin(0.5f * angle), c = MathF.Cos(0.5f * angle);
            float ax = axis.X * s, ay = axis.Y * s, az = axis.Z * s;
            float x = c * X + ax * W + ay * Z - az * Y;
            float y = c * Y + ay * W + az * X - ax * Z;
            float z = c * Z + az * W + ax * Y - ay * X;
            float w = c * W - ax * X - ay * Y - az * Z;
            float k = 1f / MathF.Sqrt(x * x + y * y + z * z + w * w);
            X = x * k;
            Y = y * k;
            Z = z * k;
            W = w * k;
        }

        private static Vec3 Rotated(Vec3 v, float x, float y, float z, float w)
        {
            // v + 2 q x (q x v + w v)
            float tx = 2f * (y * v.Z - z * v.Y), ty = 2f * (z * v.X - x * v.Z), tz = 2f * (x * v.Y - y * v.X);
            return new Vec3(v.X + w * tx + y * tz - z * ty, v.Y + w * ty + z * tx - x * tz, v.Z + w * tz + x * ty - y * tx);
        }
    }
}

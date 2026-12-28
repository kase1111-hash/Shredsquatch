using System;
using UnityEngine;
using Shredsquatch.Core;
using Shredsquatch.Lake;
using Shredsquatch.Terrain;

namespace Shredsquatch.Sleighs
{
    /// <summary>
    /// A line down the course for a dogsled to follow: any function that says the course's x at a z, bends and all. Set Z each frame.
    /// </summary>
    public sealed class DogLineTrail : IDogTrail
    {
        private TerrainGenerator _terrain;
        private Func<double, double> _line;

        /// <summary>Where the middle of the sled is on the course.</summary>
        public double Z;

        public void Begin(TerrainGenerator terrain, Func<double, double> line, double z)
        {
            _terrain = terrain;
            _line = line;
            Z = z;
        }

        /// <summary>The course z that is so many metres further along the line.</summary>
        public double Along(double z, double metres)
        {
            double down = metres / Math.Sqrt(1 + Square(Slope(z)));
            return z + metres / Math.Sqrt(1 + Square(Slope(z + 0.5 * down)));
        }

        public void Place(float ahead, out float x, out float z, out float heading)
        {
            double at = ahead == 0f ? Z : Along(Z, ahead);
            x = (float)_line(at);
            z = CourseOrigin.WorldZ(at);
            heading = (float)Math.Atan(Slope(at));
        }

        public bool Snow(float x, float z, out float height)
        {
            height = 0f;
            return _terrain != null && _terrain.TryGetSurfaceHeight(x, z, out height);
        }

        private double Slope(double z) => _line(z + 0.5) - _line(z - 0.5);

        private static double Square(double v) => v * v;
    }

    /// <summary>
    /// The way a sled that somebody steers goes on: from where it is now, the way it faces, round the bend it is in, so that its team swings
    /// out ahead of it as it turns and draws straight again after. Put it somewhere to start with (or for good, for a team that stands),
    /// then Follow each frame.
    /// </summary>
    public sealed class DogBendTrail : IDogTrail
    {
        /// <summary>The tightest bend a team runs in (1/m), and how far round its leaders ever are from the sled (radians).</summary>
        public const float MostBend = 0.11f, MostSwing = 0.8f;

        private readonly TerrainGenerator _terrain;
        private Vector3 _at;
        private float _yaw, _bend, _climb;
        private bool _inAir;

        public DogBendTrail(TerrainGenerator terrain)
        {
            _terrain = terrain;
        }

        /// <summary>The bend it is in now (1/m, + to the right).</summary>
        public float Bend => _bend;

        /// <summary>Standing there and facing that way (radians about up from +z), straight.</summary>
        public void Put(Vector3 at, float yaw)
        {
            _at = at;
            _yaw = yaw;
            _bend = 0f;
            _inAir = false;
        }

        /// <summary>One frame on: where the middle of the sled is on the snow, the way it faces and how fast it goes (m/s).</summary>
        public void Follow(float dt, Vector3 at, float yaw, float speed)
        {
            if (dt > 0f)
            {
                float turn = SkaterRules.Wrap(yaw - _yaw) / dt, wanted = Mathf.Clamp(turn / Mathf.Max(3f, speed), -MostBend, MostBend);
                _bend = Mathf.Lerp(_bend, wanted, 1f - Mathf.Exp(-5f * dt));
            }
            _at = at;
            _yaw = yaw;
            _inAir = false;
        }

        /// <summary>The same off a lip: the sled at this place in the air, rising so much a metre along its way (falling: below 0).</summary>
        public void Fly(float dt, Vector3 at, float yaw, float climb)
        {
            _climb = Mathf.Clamp(climb, -1.2f, 0.7f);
            _bend = Mathf.Lerp(_bend, 0f, 1f - Mathf.Exp(-4f * dt));
            _at = at;
            _yaw = yaw;
            _inAir = true;
        }

        /// <summary>The world moved (CourseOrigin.Shifted).</summary>
        public void Shift(Vector3 delta) => _at += delta;

        public void Place(float ahead, out float x, out float z, out float heading)
        {
            // Round the bend, and straight on once they have swung as far as they do
            float swing = Mathf.Clamp(_bend * ahead, -MostSwing, MostSwing);
            heading = _yaw + swing;
            float half = _yaw + 0.5f * swing;
            x = _at.x + Mathf.Sin(half) * ahead;
            z = _at.z + Mathf.Cos(half) * ahead;
        }

        public bool Snow(float x, float z, out float height)
        {
            height = 0f;
            bool there = _terrain != null && _terrain.TryGetSurfaceHeight(x, z, out height);
            if (!_inAir) return there;
            float along = (x - _at.x) * Mathf.Sin(_yaw) + (z - _at.z) * Mathf.Cos(_yaw), flight = _at.y + _climb * along;
            height = there ? Mathf.Max(height, flight) : flight;
            return true;
        }
    }
}

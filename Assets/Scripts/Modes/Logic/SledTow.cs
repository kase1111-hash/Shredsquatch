using System;

namespace Shredsquatch.Modes
{
    /// <summary>Where the sled is, on the course (m, course space), and which way it lies (radians).</summary>
    public struct SledPose
    {
        public double X, Y, Z;

        /// <summary>From straight down the course, + to the right.</summary>
        public float Yaw;

        /// <summary>Nose down is +, as Unity's x rotation.</summary>
        public float Pitch;

        /// <summary>The bank of a turn, + with the right side down.</summary>
        public float Roll;
    }

    /// <summary>
    /// The rescue sled on its rope. It goes where the rider's feet went, a fixed length of their own path
    /// behind, so it takes every kicker, roof and gap the rider took, and can catch on nothing. When it is
    /// hooked on it stands beside that path: it gets going as the rope comes tight, and slides over
    /// into the rider's track. Let go of, it runs out along the track and stops. The path is kept in course
    /// space, so the world may move under it. Engine-free, and nothing is allocated after it is made.
    /// </summary>
    public sealed class SledTow
    {
        /// <summary>From the rider's feet to the middle of the sled, along the path (m).</summary>
        public const double Lag = 4.6;

        /// <summary>The rope gives this much more while the sled gets going (m from the rider's feet).</summary>
        public const double MostLag = 12;

        /// <summary>From the middle of the sled to where it touches the path at either end (m).</summary>
        public const double HalfLength = 1.0;

        /// <summary>The most it swings out to a side (m).</summary>
        public const double MostSway = 0.4;

        private const int Samples = 256;            // of the path, over 80 m of it
        private const double Spacing = 0.35;
        private const double Pull = 60;             // m/s2 it gets going with
        private const double SlideOver = 9;         // m it takes from where it stood into the track
        private const double Drag = 14;             // m/s2 it slows with, let go of
        private const double SwaySpring = 34, SwayDamp = 6.5, SwayGain = 0.9;

        private readonly double[] _x = new double[Samples];
        private readonly double[] _y = new double[Samples];
        private readonly double[] _z = new double[Samples];
        private readonly double[] _at = new double[Samples];     // how far along the path each one is
        private int _newest;
        private int _count;

        private double _tipX, _tipY, _tipZ, _tip;   // the rider's feet now, and how far along they are
        private double _sled, _speed;               // the sled along the path, and its speed
        private SledPose _stood;                    // where it was hooked on
        private bool _standing;                     // ...and still is, while the rope is slack
        private double _offX, _offY, _offZ, _offLeft;   // from the path to there, and how much of it is left (m of way)
        private double _sway, _swaySpeed;
        private double _heading;
        private bool _hooked;

        public SledPose Pose { get; private set; }

        /// <summary>The rope is on.</summary>
        public bool Hooked => _hooked;

        /// <summary>The sled's speed along the path (m/s).</summary>
        public double Speed => _speed;

        /// <summary>How far behind the rider's feet it is, along the path (m).</summary>
        public double Behind => _tip - _sled;

        /// <summary>
        /// A new path, which came straight down the hill to the rider's feet: yaw the way they face, drop how
        /// far the snow falls a metre. With the rope on the sled is behind them at once.
        /// </summary>
        public void Reset(double x, double y, double z, double yaw, double drop)
        {
            _tip = 0.0;
            _count = 0;
            _newest = -1;
            double dx = Math.Sin(yaw), dz = Math.Cos(yaw);
            double step = 1.0 / Math.Sqrt(1.0 + drop * drop);
            for (int i = 48; i >= 0; i--)
            {
                double back = i * Spacing;
                Keep(x - dx * step * back, y + drop * step * back, z - dz * step * back, -back);
            }
            _tipX = x;
            _tipY = y;
            _tipZ = z;
            _sled = -Lag;
            _speed = 0.0;
            _standing = false;
            _offLeft = 0.0;
            _sway = _swaySpeed = 0.0;
            _heading = yaw;
            Place(0.0);
        }

        /// <summary>
        /// Hook the sled on where it stands, near the rider's path. It stays there until the rider has gone
        /// the rope's length past it.
        /// </summary>
        public void Hook(in SledPose standing)
        {
            _hooked = true;
            _standing = true;
            _stood = standing;
            _speed = 0.0;
            _sway = _swaySpeed = 0.0;

            // Level with it: how far ahead of the rider's feet it is, the way they are going
            At(_tip - Spacing, out double x, out double y, out double z);
            double dx = _tipX - x, dy = _tipY - y, dz = _tipZ - z;
            double length = Math.Max(1e-6, Length(dx, dy, dz));
            _sled = _tip + ((standing.X - _tipX) * dx + (standing.Y - _tipY) * dy + (standing.Z - _tipZ) * dz) / length;
            Pose = standing;
        }

        // The rope is tight. The path past the sled is known by now, and with it how far beside it stands
        private void SetOff()
        {
            _standing = false;
            At(_sled, out double x, out double y, out double z);
            _offX = _stood.X - x;
            _offY = _stood.Y - y;
            _offZ = _stood.Z - z;
            _offLeft = SlideOver;
            At(_sled + HalfLength, out double fx, out _, out double fz);
            _heading = Math.Atan2(fx - x, fz - z);
        }

        /// <summary>The rope is off: the sled runs out where it is going.</summary>
        public void Release()
        {
            _hooked = false;
        }

        /// <summary>The rider's feet are here now. Call it every frame while the sled is about.</summary>
        public void Step(double x, double y, double z, double dt)
        {
            Follow(x, y, z, out double moved);
            if (!(dt > 0.0)) return;

            if (_standing)
            {
                if (!_hooked || _tip - Lag <= _sled) return;
                SetOff();
            }

            // Let go of and stopped: it lies where it is, however far the path goes on
            if (!_hooked && _speed <= 0.0) return;

            double before = _sled;
            if (_hooked) Tow(moved / dt, dt);
            else RunOut(dt);
            if (_offLeft > 0.0) _offLeft = Math.Max(0.0, _offLeft - (_sled - before));
            Place(dt);
        }

        private void Follow(double x, double y, double z, out double moved)
        {
            double fromX = _tipX, fromY = _tipY, fromZ = _tipZ;
            _tipX = x;
            _tipY = y;
            _tipZ = z;
            double px = _x[_newest], py = _y[_newest], pz = _z[_newest], at = _at[_newest];
            double far = Length(x - px, y - py, z - pz);
            double tip = Math.Max(_tip, at + far);

            // Never back: a rider who shuffles about on the spot pulls nothing
            moved = Math.Min(tip - _tip, Length(x - fromX, y - fromY, z - fromZ));
            _tip = tip;
            if (far >= Spacing) Keep(x, y, z, _tip);
        }

        private void Tow(double riderSpeed, double dt)
        {
            double tight = _tip - Lag;
            double gap = tight - _sled;
            if (gap <= 0.0)
            {
                _speed = 0.0;       // the rider stands still, and so does the sled
                return;
            }

            // A little faster than the rider until the rope is as long as it should be
            double wanted = riderSpeed + 4.0 * gap;
            _speed = wanted > _speed ? Math.Min(wanted, _speed + Pull * dt) : wanted;
            _sled += _speed * dt;
            if (_sled >= tight)
            {
                _sled = tight;
                _speed = riderSpeed;
            }
            else if (_tip - _sled > MostLag)
            {
                _sled = _tip - MostLag;
                _speed = Math.Max(_speed, riderSpeed);
            }
        }

        private void RunOut(double dt)
        {
            // Stops short of the rider, however suddenly they did
            double room = Math.Max(0.01, _tip - 1.8 - _sled);
            double slow = Math.Max(Drag, _speed * _speed / (2.0 * room));
            double speed = Math.Max(0.0, _speed - slow * dt);
            _sled = Math.Min(_sled + 0.5 * (_speed + speed) * dt, Math.Max(_sled, _tip - 1.8));
            _speed = speed;
        }

        private void Place(double dt)
        {
            At(_sled + HalfLength, out double fx, out double fy, out double fz);
            At(_sled - HalfLength, out double bx, out double by, out double bz);
            double dx = fx - bx, dy = fy - by, dz = fz - bz;
            double flat = Math.Sqrt(dx * dx + dz * dz);
            double heading = flat > 1e-4 ? Math.Atan2(dx, dz) : _heading;

            // The turn throws it out, a spring brings it back
            if (dt > 0.0)
            {
                double turned = Turn(_heading, heading);
                double throwOut = Clamp(-turned / dt * _speed * SwayGain, 40.0);
                double step = Math.Min(dt, 0.05);
                _swaySpeed += (throwOut - SwaySpring * _sway - SwayDamp * _swaySpeed) * step;
                _sway += _swaySpeed * step;
                if (Math.Abs(_sway) > MostSway)
                {
                    _sway = Clamp(_sway, MostSway);
                    _swaySpeed = 0.0;
                }
            }
            _heading = heading;

            double left = _offLeft / SlideOver;
            left = left * left * (3.0 - 2.0 * left);
            double side = _sway * (1.0 - left);
            Pose = new SledPose
            {
                X = 0.5 * (fx + bx) + _offX * left + Math.Cos(heading) * side,
                Y = 0.5 * (fy + by) + _offY * left,
                Z = 0.5 * (fz + bz) + _offZ * left - Math.Sin(heading) * side,
                Yaw = (float)(heading + Turn(heading, _stood.Yaw) * left),
                Pitch = (float)(Math.Atan2(-dy, Math.Max(flat, 1e-4)) * (1.0 - left) + _stood.Pitch * left),
                Roll = (float)(side * 0.45 + _stood.Roll * left)
            };
        }

        // The path at a distance along it. Before its first sample it goes on straight; after the last is the rider
        private void At(double at, out double x, out double y, out double z)
        {
            int i = _newest;
            double nx = _tipX, ny = _tipY, nz = _tipZ, n = _tip;
            if (at >= n)
            {
                Extend(at, nx, ny, nz, n, i, out x, out y, out z);
                return;
            }
            for (int k = 0; k < _count; k++)
            {
                double pat = _at[i];
                if (at >= pat || k == _count - 1)
                {
                    double t = n - pat > 1e-9 ? (at - pat) / (n - pat) : 0.0;
                    x = _x[i] + (nx - _x[i]) * t;
                    y = _y[i] + (ny - _y[i]) * t;
                    z = _z[i] + (nz - _z[i]) * t;
                    return;
                }
                nx = _x[i];
                ny = _y[i];
                nz = _z[i];
                n = pat;
                i = (i + Samples - 1) % Samples;
            }
            x = nx;
            y = ny;
            z = nz;
        }

        // Past the rider: the way they last went
        private void Extend(double at, double nx, double ny, double nz, double n, int i, out double x, out double y, out double z)
        {
            int older = _count > 2 ? (i + Samples - 2) % Samples : i;
            double way = n - _at[older];
            double k = way > 1e-6 ? (at - n) / way : 0.0;
            x = nx + (nx - _x[older]) * k;
            y = ny + (ny - _y[older]) * k;
            z = nz + (nz - _z[older]) * k;
        }

        private void Keep(double x, double y, double z, double at)
        {
            _newest = (_newest + 1) % Samples;
            if (_count < Samples) _count++;
            _x[_newest] = x;
            _y[_newest] = y;
            _z[_newest] = z;
            _at[_newest] = at;
        }

        // The short way round from one heading to another
        private static double Turn(double from, double to)
        {
            double turned = (to - from) % (2.0 * Math.PI);
            return turned > Math.PI ? turned - 2.0 * Math.PI : turned < -Math.PI ? turned + 2.0 * Math.PI : turned;
        }

        private static double Length(double x, double y, double z) => Math.Sqrt(x * x + y * y + z * z);

        private static double Clamp(double value, double most) => Math.Max(-most, Math.Min(most, value));
    }
}

using System;

namespace Shredsquatch.Sleighs
{
    /// <summary>What a sleigh has to see of the slope before it.</summary>
    public interface ISleighSight
    {
        /// <summary>Does something solid stand within half metres of a place on the course?</summary>
        bool Blocked(double x, double z, float half);
    }

    /// <summary>
    /// A ride's line with the bends round what stands in it. The driver looks ahead now and then: with a thing in the
    /// way the sleigh swings to whichever side is free, early enough for the last pair and the runners to follow the
    /// first, and when neither is it stops short. No engine, and nothing allocated once it is made.
    /// </summary>
    public sealed class SleighPath
    {
        /// <summary>How far before the first noses the driver looks (m), and how far apart the looks are.</summary>
        public const float LookAhead = 48f, LookStep = 2.5f;

        /// <summary>Half the width that has to be free, and what the sleigh stops short by.</summary>
        public const float HalfWidth = 1.6f, StopShort = 5f;

        /// <summary>The most a team goes to the side for a metre down.</summary>
        public const float Swing = 0.34f;

        private static readonly double[] Ways = { 3, -3, 5, -5, 7.5, -7.5, 10, -10, 13, -13, 16, -16 };

        private const int Most = 5;
        private readonly double[] _z = new double[Most], _shift = new double[Most];
        private int _count;
        private SleighWay _way;
        private double _end;

        /// <summary>Where it has to stop: the ride's end, or what nobody gets round.</summary>
        public double StopZ { get; private set; }

        public void Begin(in SleighRide ride)
        {
            _way = ride.Way;
            _end = StopZ = ride.EndZ;
            _z[0] = ride.StartZ - 1000;
            _shift[0] = 0;
            _count = 1;
        }

        /// <summary>The line's course x at z, bends and all.</summary>
        public double X(double z) => _way.X(z) + Shift(z);

        /// <summary>The course z that is metres further along the line than z.</summary>
        public double Along(double z, double metres)
        {
            double step = metres;
            for (int i = 0; i < 2; i++)
            {
                double across = X(z + step) - X(z), length = Math.Sqrt(across * across + step * step);
                if (length > 1e-6) step *= Math.Abs(metres) / length;
            }
            return z + step;
        }

        /// <summary>How far off its own line the ride goes at z.</summary>
        public double Shift(double z)
        {
            int i = _count - 1;
            if (z >= _z[i]) return _shift[i];
            while (i > 0 && z < _z[i - 1]) i--;
            if (i == 0) return _shift[0];
            double t = (z - _z[i - 1]) / Math.Max(1e-6, _z[i] - _z[i - 1]);
            return _shift[i - 1] + (_shift[i] - _shift[i - 1]) * t * t * (3 - 2 * t);
        }

        /// <summary>Look down the hill from the first noses (frontZ); the sleigh's own end is at tailZ.</summary>
        public void Look(ISleighSight sight, double frontZ, double tailZ)
        {
            StopZ = _end;
            double last = Math.Min(frontZ + LookAhead, _end + 4);
            for (double z = frontZ + 1; z <= last; z += LookStep)
            {
                if (!sight.Blocked(X(z), z, HalfWidth)) continue;
                if (!GoRound(sight, frontZ, tailZ, z, last)) StopZ = Math.Min(_end, z - StopShort - 1);
                return;
            }
        }

        private bool GoRound(ISleighSight sight, double frontZ, double tailZ, double at, double last)
        {
            while (_count > 1 && _z[1] < tailZ)
            {
                for (int i = 1; i < _count; i++)
                {
                    _z[i - 1] = _z[i];
                    _shift[i - 1] = _shift[i];
                }
                _count--;
            }
            if (_count + 2 > Most) return false;

            // The bend begins before the noses, and not before the last one has ended
            double from = Math.Max(frontZ + 0.5, _z[_count - 1]), by = at - 2.5, now = _shift[_count - 1];
            // Best a line that is free as far as one sees; else one that is free for the length of the outfit, and on from there
            for (int i = 0; i < 2 * Ways.Length; i++)
            {
                double way = Ways[i % Ways.Length], shift = now + way, until = i < Ways.Length ? Math.Max(last, by + 14) : by + 14;
                // The middle of a smooth bend is half as steep again as the whole
                if (Math.Abs(_way.Offset + shift) > _way.Room || Math.Abs(way) * 1.5 > (by - from) * Swing) continue;
                if (!Free(sight, from, by, now, shift, until)) continue;
                _z[_count] = from;
                _shift[_count++] = now;
                _z[_count] = by;
                _shift[_count++] = shift;
                return true;
            }
            return false;
        }

        private bool Free(ISleighSight sight, double from, double by, double now, double shift, double until)
        {
            for (double z = from; z <= until; z += LookStep)
            {
                double t = Math.Min(1, (z - from) / (by - from));
                double x = _way.X(z) + now + (shift - now) * t * t * (3 - 2 * t);
                if (sight.Blocked(x, z, HalfWidth)) return false;
            }
            return true;
        }
    }
}

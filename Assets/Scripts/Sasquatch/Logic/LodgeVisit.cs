using System;
using Shredsquatch.Player;

namespace Shredsquatch.Sasquatch
{
    /// <summary>
    /// The chase and the lodge, engine-free. While the rider is in the building, and for GraceSeconds
    /// after, the Sasquatch waits outside: it does not run, its clocks stand still and it cannot catch,
    /// escape or give up. Then the hunt goes on with the gap there was at the door, held to a stretch a
    /// rider can still ride away from after stopping, and it runs round the outside of the building,
    /// never through it, until it is past its end. z is course z (m, downhill).
    /// </summary>
    public sealed class LodgeVisit
    {
        public const float GraceSeconds = 1f;

        /// <summary>Lodges stand side by side this far apart across the mountain, one centred on x = 0...</summary>
        public const double LaneWidth = 512.0;
        /// <summary>...and the Sasquatch keeps this far from a centre while it goes round (they are at most 100 m to a side).</summary>
        public const double KeepOut = 110.0;
        /// <summary>Metres past the last zone's end before it may turn in behind the building.</summary>
        public const double PastEnd = 6.0;

        private readonly IndoorHold _hold = new IndoorHold(GraceSeconds);
        private readonly ChaseTuning _tuning;
        private float _entryGap;
        private double _end = double.NegativeInfinity;

        /// <summary>The visits of a run with its difficulty's numbers (Normal's when none are given).</summary>
        public LodgeVisit(ChaseTuning tuning = null)
        {
            _tuning = tuning ?? ChaseTuning.Normal;
        }

        /// <summary>The Sasquatch waits.</summary>
        public bool Held => _hold.Held;

        /// <summary>The gap (m) the hunt goes on with after this visit.</summary>
        public float ExitGap
        {
            get
            {
                if (float.IsNaN(_entryGap)) return _tuning.LodgeMinGap;
                return Math.Max(_tuning.LodgeMinGap, Math.Min(_tuning.LodgeMaxGap, _entryGap));
            }
        }

        /// <summary>
        /// One frame: returns Held. gap: the course gap now, kept as the visit begins. zoneEnd: the course
        /// z where the zone the rider is in ends (only read indoors).
        /// </summary>
        public bool Step(bool indoors, float gap, double zoneEnd, float dt)
        {
            bool was = _hold.Held;
            _hold.Step(indoors, dt);
            if (_hold.Held && !was) _entryGap = gap;
            if (indoors && zoneEnd + PastEnd > _end) _end = zoneEnd + PastEnd;
            return _hold.Held;
        }

        /// <summary>True at a course z still beside the last building visited: run round, not at the rider.</summary>
        public bool Beside(double z) => z < _end;

        /// <summary>
        /// x moved out of the building while z is beside it: the nearer side of its lane's centre, at least
        /// KeepOut from it. Unchanged past its end and where x is outside already.
        /// </summary>
        public double RoundX(double x, double z)
        {
            if (!Beside(z) || double.IsNaN(x) || double.IsInfinity(x)) return x;
            double centre = LaneWidth * Math.Floor(x / LaneWidth + 0.5);
            double off = x - centre;
            if (Math.Abs(off) >= KeepOut) return x;
            return centre + (off < 0.0 ? -KeepOut : KeepOut);
        }

        /// <summary>A new run: no visit, and no building behind.</summary>
        public void Reset()
        {
            _hold.Reset();
            _entryGap = 0f;
            _end = double.NegativeInfinity;
        }
    }
}

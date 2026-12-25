using System;
using Shredsquatch.Terrain;

namespace Shredsquatch.Sleighs
{
    /// <summary>
    /// The line a sleigh goes along, as a pure function of the seed: a groomed run's middle or the light show's drive,
    /// so far to one side of it. In course metres.
    /// </summary>
    public readonly struct SleighWay
    {
        /// <summary>On the light show's drive; else on a groomed run.</summary>
        public readonly bool OnDrive;

        private readonly int _seed, _cycle, _lane;
        private readonly double _offset;

        private SleighWay(bool onDrive, int seed, int cycle, int lane, double offset)
        {
            OnDrive = onDrive;
            _seed = seed;
            _cycle = cycle;
            _lane = lane;
            _offset = offset;
        }

        public static SleighWay Run(int seed, int track, double offset) => new SleighWay(false, seed, 0, track, offset);

        public static SleighWay Drive(int seed, int cycle, int lane, double offset) => new SleighWay(true, seed, cycle, lane, offset);

        /// <summary>How far to the right of the middle it keeps (m).</summary>
        public double Offset => _offset;

        /// <summary>How far to either side of the middle a sleigh has room to go, its own width taken off (m).</summary>
        public double Room => OnDrive ? LightShowLayout.DriveHalf - 1.5 : RunLayout.HalfWidth - 3;

        /// <summary>The middle of the run or the drive at course z.</summary>
        public double Middle(double z)
        {
            return OnDrive
                ? LightShowLayout.LaneX(_lane) + LightShowLayout.DriveU(_seed, _cycle, _lane, z - CourseMap.SectionStart(CourseSection.LightShow, _cycle))
                : RunLayout.CentreX(_seed, _lane, z);
        }

        public double X(double z) => Middle(z) + _offset;
    }
}

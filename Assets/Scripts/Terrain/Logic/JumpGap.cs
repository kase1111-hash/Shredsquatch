using System;

namespace Shredsquatch.Terrain
{
    /// <summary>What a jump gap's take-off is.</summary>
    public enum JumpGapLook : byte
    {
        /// <summary>Something the place has anyway: a roof's end, the edge of a hole, a crest.</summary>
        Found = 0,

        /// <summary>A lip of JumpGapLips in the light show: snow between two red and white striped posts.</summary>
        Candy = 1,

        /// <summary>A bank of snow on the lake, ice under it.</summary>
        SnowBank = 2,

        /// <summary>A lip the wind left in the couloir.</summary>
        WindLip = 3,

        /// <summary>A snow ramp held up by logs, in the trees and above the cliffs.</summary>
        Logs = 4
    }

    /// <summary>
    /// A place to jump from and what there is to clear: jump off the last metres before the take-off, come down past the far edge. All in
    /// course metres. Its own frame is along (metres past the take-off line, the way it is jumped) and across (metres to the right of it).
    /// </summary>
    public struct JumpGap : IEquatable<JumpGap>
    {
        public CourseSection Section;

        /// <summary>Its lap of the high country (-1 on the mountain), its lane there, and its number down that lane (0 to 4).</summary>
        public int Cycle, Lane, Index;

        /// <summary>What it is called, in capitals: for the player.</summary>
        public string Name;

        /// <summary>The middle of the take-off line on the course, and the way it is jumped (a unit).</summary>
        public double X, Z, DirX, DirZ;

        /// <summary>Half the take-off's width, how far before the line a jump still counts, and what has to be flown from the line on (m).</summary>
        public double HalfWidth, Zone, Length;

        /// <summary>About how high the take-off stands over the ground (m), for finding its top from above: the ground's own height is 0.</summary>
        public double Over;

        /// <summary>Counts only when the rider jumped: a fast board gets across without.</summary>
        public bool NeedsJump;

        /// <summary>The take-off is the end of a rail: a jump off a grind counts.</summary>
        public bool FromRail;

        public JumpGapLook Look;

        /// <summary>What was built past it to come down on; nothing where the take-off was only found.</summary>
        public JumpGapLanding Landing;

        /// <summary>What clearing it pays.</summary>
        public int Points => JumpGapRules.PointsFor(Length);

        /// <summary>What coming down on its landing and staying on it pays on top.</summary>
        public int LandingBonus => Landing.Exists ? Points / 2 : 0;

        /// <summary>The same for the same place whoever asks, and never 0.</summary>
        public long Key => 1 + ((long)Math.Round(Z) & 0xffffffffL) * 2097152L + ((long)Math.Round(X) & 0x1fffffL);

        /// <summary>Metres past the take-off line (less than 0 before it).</summary>
        public double Along(double x, double z) => (x - X) * DirX + (z - Z) * DirZ;

        /// <summary>Metres to the right of its line.</summary>
        public double Across(double x, double z) => (x - X) * DirZ - (z - Z) * DirX;

        /// <summary>The course place so far along and across.</summary>
        public void At(double along, double across, out double x, out double z)
        {
            x = X + DirX * along + DirZ * across;
            z = Z + DirZ * along - DirX * across;
        }

        public bool Equals(JumpGap o) => Section == o.Section && Cycle == o.Cycle && Key == o.Key && Length == o.Length && Name == o.Name;
        public override bool Equals(object obj) => obj is JumpGap o && Equals(o);
        public override int GetHashCode() => Key.GetHashCode();
    }
}

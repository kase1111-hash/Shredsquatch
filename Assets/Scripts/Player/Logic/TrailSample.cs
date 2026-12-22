using Shredsquatch.Art;

namespace Shredsquatch.Player
{
    /// <summary>One place the board has been.</summary>
    public struct TrailSample
    {
        /// <summary>On the snow, under the middle of the line.</summary>
        public Vec3 At;

        /// <summary>One long, to the right of travel and lying in the snow's own plane.</summary>
        public Vec3 Side;

        /// <summary>Seconds since the board was there.</summary>
        public float Age;

        /// <summary>Metres along the trail since it was last cleared: a place's own number, whatever is laid after it.</summary>
        public float Distance;

        /// <summary>The first place of a line (a landing): nothing joins it to the one laid before it.</summary>
        public bool Starts;
    }
}

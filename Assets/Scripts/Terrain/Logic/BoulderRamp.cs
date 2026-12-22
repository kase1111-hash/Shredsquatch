using System;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// One ice ramp of the boulder field: a wedge of ice, hollow-faced, as wide as the creek that ends
    /// in it. It curves up off the snow at its foot to Rise over the ground at its lip. Course space.
    /// </summary>
    public struct BoulderRamp
    {
        /// <summary>How high its lip stands over the ground under it (m).</summary>
        public const double Rise = 2.4;

        /// <summary>Course x and z of the middle of its foot and of its lip.</summary>
        public double FootX, FootZ, LipX, LipZ;

        /// <summary>Its width (m).</summary>
        public double Width;

        /// <summary>1 when it throws the rider to the right (+x), -1 to the left.</summary>
        public int Way;

        /// <summary>Picks its small variations.</summary>
        public int Variant;

        /// <summary>From foot to lip in plan (m).</summary>
        public double Length => Math.Sqrt((LipX - FootX) * (LipX - FootX) + (LipZ - FootZ) * (LipZ - FootZ));

        /// <summary>Unit direction it is ridden in, in plan.</summary>
        public double DirX => (LipX - FootX) / Length;
        public double DirZ => (LipZ - FootZ) / Length;

        /// <summary>Its height over the ground (m) at t of its length: 0 at the foot, 1 at the lip.</summary>
        public static double HeightAt(double t) => Rise * t * t;
    }
}

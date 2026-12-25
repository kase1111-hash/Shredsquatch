namespace Shredsquatch.Terrain
{
    /// <summary>What takes a whole strip of the open mountain to itself. Append only.</summary>
    public enum BigRideKind
    {
        /// <summary>A canyon cut down into the snow: dropped into, ridden through between its walls, and out level with the slope again (CanyonShape).</summary>
        Canyon = 0,
        /// <summary>A timbered tunnel on the snow with two rails through it.</summary>
        MineShaft = 1
    }

    /// <summary>
    /// One canyon or mine shaft of the open mountain and the strip of snow it has to itself (BigRideLayout). Everything about it is
    /// measured from its strip: u metres across from its middle line, v metres down from its first metre.
    /// </summary>
    public struct BigRide
    {
        public BigRideKind Kind;

        /// <summary>Its cell: a lane of TerrainFeatures.LanePitch, and a row of BigRideLayout.Row metres.</summary>
        public int Lane, Slot;

        /// <summary>Course x of its middle line and course z of its first metre, both on the snow's 4 m grid.</summary>
        public double X, Z;

        /// <summary>Its strip: this long, and this wide to either side of the middle (m).</summary>
        public double Length, HalfWidth;

        /// <summary>+1 or -1: which way round it lies. Whatever has a left and a right turns with it.</summary>
        public int Side;

        /// <summary>One of its own, for whatever else it rolls.</summary>
        public int Id;

        /// <summary>Course z of the end of its strip.</summary>
        public double End => Z + Length;

        /// <summary>Metres across from its middle line, + to the rider's right.</summary>
        public double U(double x) => x - X;

        /// <summary>Metres down from its first metre.</summary>
        public double V(double z) => z - Z;
    }
}

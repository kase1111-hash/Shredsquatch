namespace Shredsquatch.Modes
{
    /// <summary>A rock rolling down the couloir: where it is (world X across the slope, Z down it), how it moves (m/s across and down the slope), its size.</summary>
    public struct RockfallBoulder
    {
        public int Id;
        public float X, Z;
        public float VX, VZ;
        public float Across;        // m/s across its gully, the gully's own bends apart (VX has both)
        public float Fall;          // m over the snow: off the edge of a wall, on its way down
        public float FallSpeed;     // m/s down
        public float Radius;        // m
        public float Roll;          // radians turned so far, for the visual
        public float Age;           // s since it broke loose
        public bool Resolved;       // has met the rider (hit, hopped or passed them)
        public bool FromWall;       // came off a wall, across the gully
    }
}

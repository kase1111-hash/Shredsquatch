namespace Shredsquatch.Modes
{
    /// <summary>A rock rolling down the couloir: where it is (world X across the slope, Z down it), how it moves (m/s across and down the slope), its size, and its place in its group.</summary>
    public struct RockfallBoulder
    {
        public int Id;
        public float X, Z;
        public float VX, VZ;        // as it really moves: the gully's bends and its jostling included
        public float Across;        // m/s across its gully, the gully's own bends apart; only a launched rock has any
        public float Pace;          // m/s down the slope, its jostling apart
        public float Fall;          // m over the snow: off the edge of a wall, on its way down
        public float FallSpeed;     // m/s down
        public float Radius;        // m
        public float Age;           // s since it broke loose
        public bool Resolved;       // has met the rider (hit, hopped or passed them)
        public bool FromWall;       // came off a wall, across the gully
        public bool Landed;         // is down off its wall (always true of one that rolls)
        public int Variant;         // which shape it has (RollingRockArt)

        // Its place in its group (RockfallSim.Groups)
        public int GroupId;
        public bool Launched;       // on its own way, by Launch: it holds no place in a formation
        public int Cycle, Gully;    // the gully it is in
        public float Lane;          // m right of the gully's middle it rolls on, or is falling to
        public float SlotZ;         // m down the slope from its group's middle
        public float Phase;         // radians: where in its jostling it began
        public float EdgeLane;      // m right of the gully's middle: the edge of the wall it comes off
        public float Drop;          // m from that edge to the snow
        public float Delay;         // s it holds on to the edge after the first of its group goes
    }
}

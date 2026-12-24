namespace Shredsquatch.Terrain
{
    /// <summary>
    /// One thing of the trick park (TrickParkLayout.ItemsInRect), in course metres. X and Z are its
    /// anchor, and the chunk they lie in builds it: a kicker's lip, the uphill end of a box, a rail, a
    /// snow cat, a bank or a spine, the middle of everything else.
    /// </summary>
    public struct TrickParkItem
    {
        public TrickParkItemKind Kind;
        public TrickParkLine Line;
        public double X, Z;

        /// <summary>How far it runs down the slope (m).</summary>
        public double Length;

        /// <summary>Half its clear opening (an arch, a gate), or the radius of a stump.</summary>
        public double Half;

        /// <summary>How high a stump or a snag stands over its snow (m).</summary>
        public double Height;

        /// <summary>Degrees off the fall line, positive toward +X.</summary>
        public double Yaw;

        /// <summary>Which of its kind: a kicker's size (0 small to 2 large), a box's, a snow cat's or a rail's shape, a stump (0) or a snag (1), a lamp with (1) or without a board.</summary>
        public int Size;

        /// <summary>+1 or -1: the side it stands on, or the side a bank rises to.</summary>
        public int Side;
    }
}

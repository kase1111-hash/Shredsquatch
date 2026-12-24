namespace Shredsquatch.Terrain
{
    /// <summary>What stands in the mountain resort (ResortLayout.ItemsInRect).</summary>
    public enum ResortItemKind
    {
        /// <summary>One of the tall H-shaped apartment houses: two wings down the slope and a bar between them with the breezeway under it. Look: 0 to ResortLayout.Looks - 1.</summary>
        Apartments,
        /// <summary>A row of three low houses, a shop in each. Look: as the apartments' beside it.</summary>
        Chalet,
        /// <summary>The changing rooms by the hot springs, whose snowy roof is ridden from a snow bank at its uphill end.</summary>
        BathHouse,
        /// <summary>A hot spring (HotSpringLayout): Look picks its trimmings.</summary>
        Pool,
        /// <summary>A planter packed with snow, ridden as a kicker through a breezeway.</summary>
        Kicker,
        /// <summary>A handrail down the lane behind the low houses.</summary>
        HandRail,
        /// <summary>A round fire pit with a stone ring.</summary>
        FirePit,
        /// <summary>A row of flags on poles across the slope.</summary>
        Flags,
        /// <summary>A fir with lights on it.</summary>
        Tree,
        /// <summary>The gate over a street where the resort begins.</summary>
        Gate,
        /// <summary>One of the four posts of a street's signals at a crossing; Look is the way it is for (StreetSignalHead).</summary>
        Signal,
        /// <summary>One street's length past one block and the crossing above it: the road, the pavements, the bulbs over them.</summary>
        Street
    }

    /// <summary>
    /// One thing of the resort in course metres: its middle, its size across (Width) and down the slope (Length), the
    /// side of its street it is on (-1, +1; 0 for the middle of a street or a court), and how it looks. The same
    /// place always comes back with the same numbers.
    /// </summary>
    public struct ResortItem
    {
        public ResortItemKind Kind;
        public double X, Z, Width, Length;
        public int Side, Look, Cycle, Street, Block;
        /// <summary>A number of its own among its kind (a shop's name, a pool's guests).</summary>
        public int Index;

        public double MinZ => Z - Length * 0.5;
        public double MaxZ => Z + Length * 0.5;
    }

    /// <summary>Something solid from the ground up, as a rectangle in course metres.</summary>
    public struct ResortSolid
    {
        public double X0, X1, Z0, Z1;
        public ResortItemKind Kind;

        public bool Contains(double x, double z, double margin) => x > X0 - margin && x < X1 + margin && z > Z0 - margin && z < Z1 + margin;
    }

    /// <summary>One folding sign out on a pavement: where it stands, what is on it, and a key of its own.</summary>
    public struct ResortSign
    {
        public double X, Z;
        public int Message, Key;
        /// <summary>A few degrees off square to the slope, as somebody put it down.</summary>
        public float Yaw;
    }
}

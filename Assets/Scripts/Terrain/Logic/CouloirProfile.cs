namespace Shredsquatch.Terrain
{
    /// <summary>
    /// One side of a couloir ridge at one z: how it stands from the ridge line out to a gully's floor.
    /// Three faces of rock, one behind the other: the first at the foot of the floor's bank, the second at
    /// the back of the ledge over it, and the fin of rock along the crest. Distances (W) are metres across the
    /// slope from the ridge line to the line a face stands on, heights (Y) metres above the floor to its edge.
    /// A face that is not there has W 0. Engine-free.
    /// </summary>
    public struct CouloirProfile
    {
        /// <summary>
        /// The snow steps up this far (m) behind the line its rock stands on. A step takes one 4 m cell of
        /// the snow's grid, and the line runs off the grid's by up to 0.7 m in the metre (the swing, the
        /// funnel and a bay together), so this much rock always stands in front of all of it.
        /// </summary>
        public const double StepBehind = 7;

        /// <summary>The ledges and the ridge tops tilt this much toward the gully: nobody stays up there.</summary>
        public const double LedgeSlope = 0.44;
        public const double RoofSlope = 0.55;

        /// <summary>The ridge line to the floor's edge (m).</summary>
        public double Half;

        /// <summary>The height of the snow bank at the foot of the rock (m).</summary>
        public double Bank;

        public double W1, W2, W3;
        public double Y1, Y2, Y3;

        /// <summary>The height of the ridge line itself: the top of the fin, or of the snow where there is none.</summary>
        public double Crest;

        /// <summary>Metres from the ridge line to face number tier (1-3).</summary>
        public double W(int tier) => tier == 1 ? W1 : (tier == 2 ? W2 : W3);

        /// <summary>The height of face number tier's edge.</summary>
        public double Y(int tier) => tier == 1 ? Y1 : (tier == 2 ? Y2 : Y3);

        /// <summary>The snow's height metres from the ridge line.</summary>
        public double Height(double metres)
        {
            if (metres < W2 - StepBehind) return OnTop(2, metres);
            if (metres < W1 - StepBehind) return OnTop(1, metres);
            return Below(1, metres);
        }

        /// <summary>The height of the ledge (or the ridge's top) that starts at face number tier's edge, metres from the ridge line.</summary>
        public double OnTop(int tier, double metres)
        {
            return Y(tier) + (tier == 3 ? RoofSlope : LedgeSlope) * (W(tier) - metres);
        }

        /// <summary>The height of the snow face number tier stands on: the ledge under it, or the floor and its bank.</summary>
        public double Below(int tier, double metres)
        {
            if (tier > 1) return OnTop(tier - 1, metres);
            double width = Half - W1;
            if (metres >= Half || !(width > 0)) return 0;
            double t = metres <= W1 ? 1 : (Half - metres) / width;
            return Bank * t * t;
        }

        /// <summary>True between a face's line and the step in the snow behind it, and all the way under the fin.</summary>
        public bool UnderRock(double metres)
        {
            return metres < W3 || (metres < W2 && metres >= W2 - StepBehind) || (metres < W1 && metres >= W1 - StepBehind);
        }
    }
}

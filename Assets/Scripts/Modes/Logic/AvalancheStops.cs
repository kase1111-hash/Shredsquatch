using Shredsquatch.Terrain;

namespace Shredsquatch.Modes
{
    /// <summary>What stands on the course and is too solid for an avalanche's boulders: they break on it. Engine-free.</summary>
    public static class AvalancheStops
    {
        /// <summary>A boulder breaks once this share of its radius is in something: it grinds along what it only brushes.</summary>
        public const float Share = 0.5f;

        /// <summary>Whether a boulder of this radius at a course place has run into a crag, a mine's mountain, a cabin, a house, a stump, or what stands past a jump gap's ramp.</summary>
        public static bool At(int seed, TerrainFeatureSettings features, float x, double courseZ, float radius)
        {
            float reach = radius * Share;
            return CragLayout.Blocks(seed, features, x, courseZ, reach)
                || BigRideLayout.BlocksStone(seed, features, x, courseZ, reach)
                || AFrameLayout.Blocks(seed, features, x, courseZ, reach)
                || SnowBeltLayout.Blocks(seed, features, x, courseZ, reach)
                || SummitLayout.Blocks(seed, features, x, courseZ, reach)
                || JumpGapLips.StopsRock(seed, features, x, courseZ, reach)
                || TrickParkLayout.BlocksStump(seed, features, x, courseZ, reach)
                || ResortLayout.BlocksStone(seed, features, x, courseZ, reach)
                || RiverFloors.MeetsTheFront(seed, features, x, courseZ, radius);
        }
    }
}

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The cut a canyon makes in the snow (BigRideKind.Canyon): its way in, its narrow floor between walls and its way back
    /// up level with the slope. BigRideLayout says where the canyons are and TerrainFeatures.HeightOffset adds
    /// this to the ground there. Engine-free, and asks nobody.
    /// </summary>
    public static class CanyonShape
    {
        /// <summary>
        /// Metres to add to the ground u metres across from a canyon's middle line and v metres down from its first metre (never
        /// more than 0). Asked for |u| up to BigRide.HalfWidth and v from 0 to BigRide.Length, and must be 0 all round that edge.
        /// Not dug yet: 0 everywhere.
        /// </summary>
        public static double Offset(in BigRide ride, double u, double v)
        {
            return 0;
        }
    }
}

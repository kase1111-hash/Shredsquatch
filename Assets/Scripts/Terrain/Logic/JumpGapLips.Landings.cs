namespace Shredsquatch.Terrain
{
    // What stands on the far side of the built lips to land on
    public static partial class JumpGapLips
    {
        public const int SaltLanding = 773, SaltRailTilt = 774;

        /// <summary>Whether a landing stands within room metres of a place.</summary>
        public static bool BlocksLanding(int seed, TerrainFeatureSettings s, double x, double z, double room) => false;

        /// <summary>Whether a falling rock breaks on a landing here.</summary>
        public static bool StopsRock(int seed, TerrainFeatureSettings s, double x, double z) => false;

        /// <summary>A point beside a landing that is in the way from one place to another.</summary>
        public static bool TryWayRound(int seed, TerrainFeatureSettings s, double fromX, double fromZ, double toX, double toZ, out double x, out double z)
        {
            x = toX;
            z = toZ;
            return false;
        }
    }
}

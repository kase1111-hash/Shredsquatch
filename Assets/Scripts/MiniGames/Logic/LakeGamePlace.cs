using Shredsquatch.Terrain;

namespace Shredsquatch.MiniGames
{
    /// <summary>The ice fishing's hole on the frozen lake, one to a lake: where the rider can stop and drop a line in. Engine-free.</summary>
    public static class LakeGamePlace
    {
        /// <summary>The next one at or below course z in the rider's own lane, no more than `ahead` metres off.</summary>
        public static bool TryNext(int seed, TerrainFeatureSettings s, float x, double z, double ahead, out MiniGamePlace place)
        {
            place = default;
            return false;
        }
    }
}

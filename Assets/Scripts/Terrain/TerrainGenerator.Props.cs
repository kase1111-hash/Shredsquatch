using UnityEngine;

namespace Shredsquatch.Terrain
{
    public partial class TerrainGenerator
    {
        /// <summary>
        /// Puts this chunk's props on the snow: snowmen, warning and trail signs, decorated trees
        /// and balloons. It runs after the park features and before the trees, rocks, coins and
        /// rails, so it can reserve its spots (add chunk-local entries to _reservations) and they
        /// keep clear. It never draws from _seededRandom.
        /// </summary>
        private void SpawnChunkProps(TerrainChunk chunk, Vector2Int coord, TerrainZone zone)
        {
        }
    }
}

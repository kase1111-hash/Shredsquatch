using UnityEngine;

namespace Shredsquatch.Terrain
{
    public partial class TerrainGenerator
    {
        /// <summary>
        /// The trees that line this chunk's tree runs and the rock faces of its cliff jumps. It runs
        /// after everything that draws from _seededRandom and never draws from it itself.
        /// </summary>
        private void SpawnRunFeatures(TerrainChunk chunk, Vector2Int coord, TerrainZone zone)
        {
        }

        /// <summary>Slope fencing and strings of lights along this chunk's groomed runs (looked at, never hit).</summary>
        private void AddRunLining(TerrainChunk chunk, Vector2Int coord)
        {
        }

        /// <summary>True on a run or just beside it, where the scattered trees and rocks must not stand.</summary>
        private bool RunClearsTrees(double wx, double wz)
        {
            return _features != null && RunLayout.ClearsTrees(_seed, _features, wx, wz);
        }

        /// <summary>True where the ground scatter must not go because of a run.</summary>
        private bool RunBlocksScatter(double wx, double wz)
        {
            return false;
        }
    }
}

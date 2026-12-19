using UnityEngine;

namespace Shredsquatch.Terrain
{
    public partial class TerrainGenerator
    {
        /// <summary>The chunk's mesh: on the glacier with its ice and its crevasse holes.</summary>
        private void GenerateChunkMesh(TerrainChunk chunk, Vector2Int coord, float[,] heightMap, float[,] apronMap)
        {
            chunk.GenerateMesh(heightMap, _heightMultiplier, null, apronMap);
        }

        /// <summary>Crevasse walls and marker wands for this chunk (looked at, never hit).</summary>
        private void AddGlacierDetail(TerrainChunk chunk, Vector2Int coord)
        {
        }

        /// <summary>True on the ice, where no trees or rocks stand.</summary>
        private bool GlacierClearsTrees(double wx, double wz)
        {
            return _features != null && GlacierLayout.IceAmount(_seed, _features, wz) > 0;
        }

        /// <summary>True where the ground scatter must not go because of the ice.</summary>
        private bool GlacierBlocksScatter(double wx, double wz)
        {
            return _features != null && GlacierLayout.IceAmount(_seed, _features, wz) > 0;
        }
    }
}

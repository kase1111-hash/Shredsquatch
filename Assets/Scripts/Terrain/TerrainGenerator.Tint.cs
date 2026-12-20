using UnityEngine;

namespace Shredsquatch.Terrain
{
    public partial class TerrainGenerator
    {
        /// <summary>
        /// The material every chunk's ground is drawn with. SCAFFOLD: the plain terrain material
        /// until the terrain workstream gives the ground its own copy with the tint palette.
        /// </summary>
        private Material ChunkGroundMaterial()
        {
            return _terrainMaterial;
        }

        /// <summary>
        /// Palette coordinates (UV0) for each of a chunk's vertices, row by row, from its apron
        /// height map (map[x + 1, y + 1] is vertex (x, y)); null keeps the plain snow.
        /// SCAFFOLD: null until the terrain workstream fills it in.
        /// </summary>
        private Vector2[] BuildGroundTint(Vector2Int coord, float[,] apronMap)
        {
            return null;
        }
    }
}

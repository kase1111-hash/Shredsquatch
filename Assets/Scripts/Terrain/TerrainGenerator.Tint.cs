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
        /// height map (map[x + 1, y + 1] is vertex (x, y)). SCAFFOLD: null until the terrain
        /// workstream fills it in. Null is only safe while ChunkGroundMaterial is the untextured
        /// snow: once the ground has a palette, a null here would stretch the whole palette across
        /// the chunk, so this must then return one UV per vertex (the plain texel on failure).
        /// </summary>
        private Vector2[] BuildGroundTint(Vector2Int coord, float[,] apronMap)
        {
            return null;
        }
    }
}

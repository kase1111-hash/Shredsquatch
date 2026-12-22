using UnityEngine;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The share of the main lodge (CourseSection.Lodge, LodgeLayout) in building a chunk. TerrainGenerator.Sections.cs
    /// calls these three and says when. They run for every chunk of the mountain, so each must turn
    /// away a chunk that does not reach the section first. Nothing is built until the section is laid out.
    /// </summary>
    public partial class TerrainGenerator
    {
        partial void Lodge_AddChunk(TerrainChunk chunk, Vector2Int coord)
        {
        }

        partial void Lodge_Continue()
        {
        }

        partial void Lodge_ForgetChunk(TerrainChunk chunk)
        {
        }
    }
}

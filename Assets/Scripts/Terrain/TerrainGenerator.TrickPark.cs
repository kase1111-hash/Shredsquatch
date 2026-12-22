using UnityEngine;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The share of the trick park (CourseSection.TrickPark, TrickParkLayout) in building a chunk. TerrainGenerator.Sections.cs
    /// calls these three and says when. They run for every chunk of the mountain, so each must turn
    /// away a chunk that does not reach the section first. Nothing is built until the section is laid out.
    /// </summary>
    public partial class TerrainGenerator
    {
        partial void TrickPark_AddChunk(TerrainChunk chunk, Vector2Int coord)
        {
        }

        partial void TrickPark_Continue()
        {
        }

        partial void TrickPark_ForgetChunk(TerrainChunk chunk)
        {
        }
    }
}

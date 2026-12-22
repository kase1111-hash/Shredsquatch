using UnityEngine;
using Shredsquatch.Core;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The snow's surface as it is drawn, for what lies flat on it (the tracks in the snow):
    /// TryGetGroundHeight's smooth height cuts through the chunks' flat triangles by a few
    /// centimetres between grid points; this follows the triangles exactly.
    /// </summary>
    public partial class TerrainGenerator
    {
        /// <summary>
        /// Height of the drawn snow at world (x, z), from the chunk that is loaded there: exact on
        /// its triangles, the moguls included. False where no chunk is loaded yet (height is then 0).
        /// </summary>
        public bool TryGetSurfaceHeight(float worldX, float worldZ, out float height)
        {
            Vector2Int coord = GetChunkCoord(new Vector3(worldX, 0f, worldZ));
            if (!_chunks.TryGetValue(coord, out TerrainChunk chunk) || chunk == null)
            {
                height = 0f;
                return false;
            }

            height = CourseOrigin.WorldY(chunk.SampleSurfaceHeight(worldX - coord.x * _chunkSize, ChunkLocalZ(worldZ, coord.y)));
            return true;
        }

        /// <summary>Metres between the grid points the snow is drawn through (4 in the game, 2 when built in code).</summary>
        public float SurfaceSpacing => VertexSpacing;

        /// <summary>
        /// True where the snow at world (x, z) is drawn as the glacier's ice: the cell of the
        /// chunk's mesh under it, judged as the mesh judges it (GlacierMesh.IsIceUnder). False off
        /// the glacier, and once the glacier mesh has failed (chunks are built as plain snow then).
        /// </summary>
        public bool IsDrawnAsIce(float worldX, float worldZ)
        {
            if (_glacierMeshFailed) return false;
            return GlacierMesh.IsIceUnder(Seed, _features, worldX, CourseOrigin.CourseZ(worldZ), _chunkSize, _chunkResolution);
        }
    }
}

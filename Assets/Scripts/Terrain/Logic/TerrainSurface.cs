using System;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The snow as TerrainChunk draws it. Each grid cell is two flat triangles split along the
    /// diagonal from its (x0, z0) corner to its (x1, z1) corner (the winding in
    /// TerrainChunk.GenerateMesh and GlacierMesh.PutQuad), so between grid points the drawn snow
    /// is not the bilinear height TerrainChunk.SampleHeight gives: that cuts through the triangles
    /// by up to a quarter of the cell's twist. Whatever lies flat on the snow (tracks) uses these.
    /// Corner heights are h00 at (x0, z0), h10 at (x1, z0), h01 at (x0, z1) and h11 at (x1, z1);
    /// tx and tz are the position inside the cell, 0..1 along x and z.
    /// </summary>
    public static class TerrainSurface
    {
        /// <summary>Height of the drawn triangle under (tx, tz).</summary>
        public static float PlanarHeight(float h00, float h10, float h01, float h11, float tx, float tz)
        {
            // tx >= tz: the triangle (v, v+width+1, v+1) with corners (0,0), (1,1), (1,0)
            if (tx >= tz) return h00 + tx * (h10 - h00) + tz * (h11 - h10);

            // tz > tx: the triangle (v, v+width, v+width+1) with corners (0,0), (0,1), (1,1)
            return h00 + tz * (h01 - h00) + tx * (h11 - h01);
        }

        /// <summary>
        /// The upward unit normal of the drawn triangle under (tx, tz), for a cell spacing metres
        /// on a side: the face normal the triangle's own winding gives (what a raycast's hit.normal
        /// reports on the chunk's collider).
        /// </summary>
        public static void PlanarNormal(float h00, float h10, float h01, float h11, float tx, float tz, float spacing,
            out float nx, out float ny, out float nz)
        {
            // The rise across the cell along x and along z on this triangle
            float riseX = tx >= tz ? h10 - h00 : h11 - h01;
            float riseZ = tx >= tz ? h11 - h10 : h01 - h00;

            float x = -riseX;
            float y = spacing > 0f ? spacing : 1f;
            float z = -riseZ;
            float length = MathF.Sqrt(x * x + y * y + z * z);
            nx = x / length;
            ny = y / length;
            nz = z / length;
        }

        /// <summary>The smooth (bilinear) height across the same cell, as TerrainChunk.SampleHeight gives it.</summary>
        public static float BilinearHeight(float h00, float h10, float h01, float h11, float tx, float tz)
        {
            float near = h00 + (h10 - h00) * tx;
            float far = h01 + (h11 - h01) * tx;
            return near + (far - near) * tz;
        }
    }
}

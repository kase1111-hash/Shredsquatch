using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// What a rider can hit among a chunk's boulders and cabins below a lip (CliffFieldArt.Built.Solid): one mesh
    /// collider, tagged Rock on the Obstacles layer. Owns its mesh, which goes when the chunk destroys it.
    /// </summary>
    public class CliffFieldSolid : MonoBehaviour
    {
        private Mesh _mesh;

        /// <summary>Stands the solid on the chunk. points are loose triangles in the chunk's space. Null when there are none.</summary>
        public static CliffFieldSolid Build(List<Vec3> points, TerrainChunk chunk)
        {
            if (points == null || points.Count < 3 || chunk == null) return null;

            var vertices = new Vector3[points.Count];
            var triangles = new int[points.Count];
            for (int i = 0; i < vertices.Length; i++)
            {
                vertices[i] = new Vector3(points[i].X, points[i].Y, points[i].Z);
                triangles[i] = i;
            }

            var obj = new GameObject("CliffFieldSolid") { tag = "Rock" };
            int obstacles = LayerMask.NameToLayer("Obstacles");
            if (obstacles >= 0) obj.layer = obstacles;
            var solid = obj.AddComponent<CliffFieldSolid>();
            chunk.AdoptObject(obj, Vector3.zero, Quaternion.identity);

            solid._mesh = new Mesh { name = "CliffFieldSolid" };
            if (vertices.Length > 65535) solid._mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            solid._mesh.vertices = vertices;
            solid._mesh.triangles = triangles;
            solid._mesh.RecalculateBounds();
            obj.AddComponent<MeshCollider>().sharedMesh = solid._mesh;
            return solid;
        }

        private void OnDestroy()
        {
            if (_mesh != null) Destroy(_mesh);
        }
    }
}

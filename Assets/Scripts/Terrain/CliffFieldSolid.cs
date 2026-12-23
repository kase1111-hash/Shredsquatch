using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Player;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// What a rider meets among a chunk's boulders and cabins below a lip (CliffFieldArt.Built), a mesh collider
    /// each: the boulders and the cabins' walls, tagged Rock on the Obstacles layer, and the cabins' roofs, which
    /// are Ground to land on and ride off. Owns its mesh, which goes when the chunk destroys it.
    /// </summary>
    public class CliffFieldSolid : MonoBehaviour
    {
        public const string BouldersName = "CliffFieldSolid", WallsName = "CliffCabinWalls", RoofsName = "CliffCabinRoofs";

        private Mesh _mesh;

        /// <summary>Stands all of a chunk's share on it.</summary>
        public static void Build(CliffFieldArt.Built field, TerrainChunk chunk)
        {
            if (field == null || chunk == null) return;
            Build(BouldersName, field.Solid, chunk, "Obstacles", "Rock");
            CliffFieldSolid walls = Build(WallsName, field.Walls, chunk, "Obstacles", "Rock");
            if (walls != null) walls.gameObject.AddComponent<RidableTop>();
            CliffFieldSolid roofs = Build(RoofsName, field.Roofs, chunk, "Ground", "Untagged");
            if (roofs != null) RoofDeck.Mark(roofs.gameObject, 0f);
        }

        // points are loose triangles in the chunk's space. Null when there are none
        private static CliffFieldSolid Build(string name, List<Vec3> points, TerrainChunk chunk, string layer, string tag)
        {
            if (points.Count < 3) return null;

            var vertices = new Vector3[points.Count];
            var triangles = new int[points.Count];
            for (int i = 0; i < vertices.Length; i++)
            {
                vertices[i] = new Vector3(points[i].X, points[i].Y, points[i].Z);
                triangles[i] = i;
            }

            var obj = new GameObject(name) { tag = tag };
            int number = LayerMask.NameToLayer(layer);
            if (number >= 0) obj.layer = number;
            var solid = obj.AddComponent<CliffFieldSolid>();
            chunk.AdoptObject(obj, Vector3.zero, Quaternion.identity);

            solid._mesh = new Mesh { name = name };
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

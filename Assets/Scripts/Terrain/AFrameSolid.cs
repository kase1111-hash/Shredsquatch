using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Player;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// What a rider meets at a chunk's A-frame cabins (AFrameArt.Built), two mesh colliders for all of them: the sides and the
    /// gables, tagged Rock on the Obstacles layer and judged by the speed into them, and the roofs and the decks, which are Ground to
    /// land on and ride off. Owns its mesh, which goes when the chunk destroys it.
    /// </summary>
    public class AFrameSolid : MonoBehaviour
    {
        public const string WallsName = "AFrameWalls", RoofsName = "AFrameRoofs";

        private Mesh _mesh;

        /// <summary>Stands all of a chunk's cabins on it.</summary>
        public static void Build(AFrameArt.Built cabins, TerrainChunk chunk)
        {
            if (cabins == null || chunk == null) return;

            AFrameSolid walls = Build(WallsName, cabins.Walls, chunk, "Obstacles", "Rock");
            if (walls != null)
            {
                walls.gameObject.AddComponent<LodgeWall>();
                walls.gameObject.AddComponent<RidableTop>();
            }
            AFrameSolid roofs = Build(RoofsName, cabins.Roofs, chunk, "Ground", "Untagged");
            if (roofs != null) RoofDeck.Mark(roofs.gameObject, 0f);
        }

        // points are loose triangles in the chunk's space. Null when there are none
        private static AFrameSolid Build(string name, List<Vec3> points, TerrainChunk chunk, string layer, string tag)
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
            var solid = obj.AddComponent<AFrameSolid>();
            chunk.AdoptObject(obj, Vector3.zero, Quaternion.identity);

            solid._mesh = new Mesh { name = name, vertices = vertices, triangles = triangles };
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

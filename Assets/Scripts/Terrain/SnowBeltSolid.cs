using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Art;
using Shredsquatch.Player;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// A snow belt's working parts on its chunk: the deck, one smooth sheet of Ground that is ridden like snow (SignedDeck) and pushes
    /// (SnowBeltDeck); the drawn belt on it, in the material SnowBeltScroller moves; and the arch's posts and the motor's cabin, solid and
    /// judged by the speed into them as the lodge's walls are. Owns its meshes, which go when the chunk destroys it.
    /// </summary>
    public class SnowBeltSolid : MonoBehaviour
    {
        public const string DeckName = "SnowBeltDeck", BlocksName = "SnowBeltBlocks", BeltName = "SnowBeltRubber";

        private readonly List<Mesh> _meshes = new List<Mesh>();

        /// <summary>Lays a belt on a chunk (built in the chunk's space). rubber: what the moving part is drawn in.</summary>
        public static SnowBeltSolid Build(in SnowBelt belt, SnowBeltArt.Built built, TerrainChunk chunk, Material rubber)
        {
            var obj = new GameObject(DeckName);
            int ground = LayerMask.NameToLayer("Ground");
            if (ground >= 0) obj.layer = ground;
            var solid = obj.AddComponent<SnowBeltSolid>();
            chunk.AdoptObject(obj, Vector3.zero, Quaternion.identity);

            obj.AddComponent<SignedDeck>();
            obj.AddComponent<SnowBeltDeck>().Belt = belt;
            var deck = new Mesh { name = DeckName, vertices = Points(built.Deck), triangles = built.DeckTriangles };
            deck.RecalculateBounds();
            solid._meshes.Add(deck);
            obj.AddComponent<MeshCollider>().sharedMesh = deck;

            solid.DrawBelt(built, chunk.gameObject.layer, rubber);

            var blocks = new GameObject(BlocksName);
            blocks.AddComponent<LodgeWall>();
            blocks.AddComponent<RidableTop>();
            blocks.transform.SetParent(obj.transform, false);
            foreach (SnowBeltArt.Block block in built.Blocks)
            {
                var stands = new GameObject("SnowBeltBlock") { tag = "Rock", layer = StructureBuilder.ObstaclesLayer };
                stands.transform.SetParent(blocks.transform, false);
                stands.transform.localPosition = new Vector3(block.Middle.X, block.Middle.Y, block.Middle.Z);
                stands.AddComponent<BoxCollider>().size = new Vector3(block.Size.X, block.Size.Y, block.Size.Z);
            }
            return solid;
        }

        private void DrawBelt(SnowBeltArt.Built built, int layer, Material rubber)
        {
            var uvs = new Vector2[built.BeltUv.Count];
            var triangles = new int[built.Belt.Count];
            for (int i = 0; i < uvs.Length; i++)
            {
                uvs[i] = new Vector2(built.BeltUv[i].X, built.BeltUv[i].Y);
                triangles[i] = i;
            }
            var mesh = new Mesh { name = BeltName, vertices = Points(built.Belt.ToArray()), uv = uvs, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            _meshes.Add(mesh);

            var drawn = new GameObject(BeltName) { layer = layer };
            drawn.transform.SetParent(transform, false);
            drawn.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = drawn.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = rubber;
            renderer.shadowCastingMode = ShadowCastingMode.Off;     // it lies on the snow
        }

        private static Vector3[] Points(Vec3[] from)
        {
            var points = new Vector3[from.Length];
            for (int i = 0; i < points.Length; i++) points[i] = new Vector3(from[i].X, from[i].Y, from[i].Z);
            return points;
        }

        private void OnDestroy()
        {
            foreach (Mesh mesh in _meshes) if (mesh != null) Destroy(mesh);
            _meshes.Clear();
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Player;
using Shredsquatch.Procedural;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// Stands a rock face (RockFaceArt) on a terrain chunk, in three steps so that they can be spread
    /// over frames: the cap to ride on (untagged, on Ground), the drawn rock and snow, and the rock to
    /// ride into (tagged Rock, on Obstacles). The component sits on the face's root and owns the two
    /// collider meshes, which go when the chunk destroys it; GroundDetail owns the drawn ones.
    /// </summary>
    public class RockFaceBuilder : MonoBehaviour
    {
        /// <summary>Metres: a cliff is a landmark, so its face is drawn as far off as the cliffs' other rock.</summary>
        public const float ShowDistance = 400f;

        public const string CapName = "RockFaceCap";
        public const string IceName = "RockFaceIce";
        public const string SolidName = "RockFaceSolid";

        private readonly List<Mesh> _meshes = new List<Mesh>();

        /// <summary>
        /// The face's root on the chunk with its cap's collider: do this first, so there is always an edge to ride off. roof: the cap
        /// is the top of something that stands on the snow, not the snow itself (RoofDeck), so what looks for the snow looks through it. It pulls like
        /// snow all the same, and who falls on it gets up on it (SignedDeck). Clear ice on the rock is a collider of its own beside the cap (IceDeck).
        /// </summary>
        public static RockFaceBuilder Begin(RockFaceArt.Built built, TerrainChunk chunk, bool roof = false)
        {
            if (built == null || chunk == null || built.Model == null || built.Model.TriangleCount == 0 && built.Solid.Count == 0) return null;

            var root = new GameObject("RockFace");
            root.layer = chunk.gameObject.layer;
            var face = root.AddComponent<RockFaceBuilder>();
            chunk.AdoptObject(root, Vector3.zero, Quaternion.identity);
            GameObject cap = face.AddCollider(CapName, "Ground", null, built.Cap);
            if (roof && cap != null)
            {
                RoofDeck.Mark(cap, 0f);
                cap.AddComponent<SignedDeck>();
            }

            // The ice on it is ridden just the same, but nothing holds there
            GameObject ice = face.AddCollider(IceName, "Ground", null, built.Ice);
            if (ice != null)
            {
                ice.AddComponent<IceDeck>();
                if (roof) RoofDeck.Mark(ice, 0f);
                if (roof) ice.AddComponent<SignedDeck>();
            }
            return face;
        }

        /// <summary>The drawn rock and snow, one renderer per part. snow and plain are the terrain's own materials.</summary>
        public void Draw(RockFaceArt.Built built, Material snow, Material plain)
        {
            GroundDetail detail = GroundDetail.Build(built.Model, snow, plain, gameObject.layer, ShowDistance);
            if (detail == null) return;

            detail.gameObject.name = "RockFaceArt";
            detail.transform.SetParent(transform, false);
        }

        /// <summary>The rock's collider, and one each for the bodies that stand apart from it.</summary>
        public void AddSolid(RockFaceArt.Built built)
        {
            AddCollider(SolidName, "Obstacles", "Rock", built.Solid);
            for (int i = 0; i < built.MoreSolids.Count; i++) AddCollider(SolidName, "Obstacles", "Rock", built.MoreSolids[i]);
        }

        private GameObject AddCollider(string name, string layerName, string tagName, List<Vec3> points)
        {
            if (points.Count < 3) return null;

            var vertices = new Vector3[points.Count];
            var triangles = new int[points.Count];
            for (int i = 0; i < vertices.Length; i++)
            {
                vertices[i] = new Vector3(points[i].X, points[i].Y, points[i].Z);
                triangles[i] = i;
            }

            var mesh = new Mesh { name = name };
            _meshes.Add(mesh);
            if (vertices.Length > 65535) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();

            var solid = new GameObject(name);
            int layer = LayerMask.NameToLayer(layerName);
            if (layer >= 0) solid.layer = layer;
            if (tagName != null) solid.tag = tagName;
            solid.transform.SetParent(transform, false);
            solid.AddComponent<MeshCollider>().sharedMesh = mesh;
            return solid;
        }

        private void OnDestroy()
        {
            for (int i = 0; i < _meshes.Count; i++)
            {
                if (_meshes[i] != null) Destroy(_meshes[i]);
            }
            _meshes.Clear();
        }
    }
}

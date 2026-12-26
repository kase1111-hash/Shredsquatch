using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;

namespace Shredsquatch.Procedural
{
    /// <summary>
    /// A terrain chunk's ground cover (GroundScatter: drifts, grass, pebbles, twigs) as a few
    /// meshes, one per colour. No colliders: nothing here can be hit. The meshes are this
    /// chunk's own, so they go when it does, and they are only drawn while the camera is near
    /// enough for things this small to be seen.
    /// </summary>
    public class GroundDetail : MonoBehaviour
    {
        // Past this the fog has most of it and what is left is a few pixels
        public const float DefaultShowDistance = 240f;
        private const float CheckInterval = 0.4f;

        private readonly List<Mesh> _meshes = new List<Mesh>();
        private readonly List<Renderer> _renderers = new List<Renderer>();
        private Bounds _bounds;
        private bool _shown = true;
        private float _nextCheck;
        private Transform _viewer;
        private float _showDistance = DefaultShowDistance;

        /// <summary>
        /// Build the objects for a model in chunk space. snow is the terrain's own material: the
        /// drifts are the same snow. plain is what the other colours are copied from
        /// (TerrainGenerator.PlainMaterial; without one, snow). Big landmarks (cliff rock) pass a longer show distance. Things too small to throw
        /// a shadow that reads (under about 1.5 m) pass castShadows false: theirs only shimmer, and
        /// each part would be drawn whole into every shadow cascade it touches. Returns null when
        /// the model is empty.
        /// </summary>
        public static GroundDetail Build(ArtModel model, Material snow, Material plain, int layer,
            float showDistance = DefaultShowDistance, bool castShadows = true)
        {
            if (model == null || model.TriangleCount == 0) return null;

            var root = new GameObject("GroundDetail");
            root.layer = layer;
            var detail = root.AddComponent<GroundDetail>();
            detail._showDistance = Mathf.Max(1f, showDistance);

            bool first = true;
            for (int i = 0; i < model.Parts.Count; i++)
            {
                ArtPart part = model.Parts[i];
                if (part.Vertices.Count == 0) continue;

                Mesh mesh = ArtMeshFactory.BuildMesh(model.Name + "_" + part.Name, part);
                detail._meshes.Add(mesh);

                var child = new GameObject(part.Name);
                child.layer = layer;
                child.transform.SetParent(root.transform, false);
                child.AddComponent<MeshFilter>().sharedMesh = mesh;

                var renderer = child.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = part.Name == GroundScatter.SnowPart && snow != null
                    ? snow
                    : ArtMeshFactory.GetMaterial(part, plain != null ? plain : snow);
                // Paint has no thickness to throw a shadow with
                if (!castShadows || SprayKinds.IsLaidOver(part.Spray)) renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                detail._renderers.Add(renderer);

                if (first) detail._bounds = mesh.bounds;
                else detail._bounds.Encapsulate(mesh.bounds);
                first = false;
            }

            return detail;
        }

        private void OnDestroy()
        {
            for (int i = 0; i < _meshes.Count; i++)
            {
                if (_meshes[i] != null) Destroy(_meshes[i]);
            }
            _meshes.Clear();
        }

        private void LateUpdate()
        {
            if (Time.unscaledTime < _nextCheck) return;
            _nextCheck = Time.unscaledTime + CheckInterval;

            if (_viewer == null)
            {
                Camera main = Camera.main;
                if (main == null) return;
                _viewer = main.transform;
            }

            // The bounds are in the chunk's space, which is only ever moved, never turned or scaled
            Vector3 local = _viewer.position - transform.position;
            bool show = _bounds.SqrDistance(local) < _showDistance * _showDistance;
            if (show == _shown) return;

            _shown = show;
            for (int i = 0; i < _renderers.Count; i++)
            {
                if (_renderers[i] != null) _renderers[i].enabled = show;
            }
        }
    }
}

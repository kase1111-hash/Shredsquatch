using UnityEngine;
using Shredsquatch.Art;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// One drawn thing of the resort: a block, or all the small things of a chunk. One mesh, one material, one draw, and only
    /// while the camera is near enough. It gives its mesh back when its chunk goes.
    /// </summary>
    public class ResortPiece : MonoBehaviour
    {
        private const float CheckInterval = 0.4f;

        private MeshRenderer _renderer;
        private Mesh _own;
        private ResortArt.Style _style;
        private bool _shared;
        private float _show, _nextCheck;
        private Transform _viewer;

        /// <summary>One block; its mesh is shared with every block that looks like it.</summary>
        public static ResortPiece Block(in ResortArt.Style style, Material material, int layer)
        {
            Mesh mesh = ResortLook.Take(style);
            ResortPiece piece = Make("ResortBlock", mesh, material, layer, style.Light);
            piece._style = style;
            piece._shared = true;
            return piece;
        }

        /// <summary>A model of the chunk's own; null when there is nothing in it.</summary>
        public static ResortPiece Own(ArtModel model, Material material, int layer, bool light)
        {
            Mesh mesh = ResortLook.BuildMesh(model);
            if (mesh == null) return null;
            ResortPiece piece = Make("ResortProps", mesh, material, layer, light);
            piece._own = mesh;
            return piece;
        }

        private static ResortPiece Make(string name, Mesh mesh, Material material, int layer, bool light)
        {
            var go = new GameObject(name) { layer = layer };
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            if (light) renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ResortPiece piece = go.AddComponent<ResortPiece>();
            piece._renderer = renderer;
            piece._show = light ? ResortArt.LightShowDistance : ResortArt.ShowDistance;
            return piece;
        }

        private void OnDestroy()
        {
            if (_shared) ResortLook.Release(_style);
            _shared = false;
            if (_own != null) Destroy(_own);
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

            bool show = _renderer.bounds.SqrDistance(_viewer.position) < _show * _show;
            if (_renderer.enabled != show) _renderer.enabled = show;
        }
    }
}

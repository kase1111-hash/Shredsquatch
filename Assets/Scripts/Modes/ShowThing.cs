using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Art;
using Shredsquatch.Procedural;
using Shredsquatch.Sleighs;
using Shredsquatch.Terrain;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// One thing painted from the light show's squares (LightShowModel) that stands on the snow: its mesh, drawn once, and the glow of its lamps.
    /// Made once and stood wherever it is wanted next.
    /// </summary>
    internal sealed class ShowThing
    {
        private readonly LightShowModel _model;
        private readonly Mesh _mesh;
        private readonly LightShowGlowSource _glow;

        public readonly Transform Root;

        public ShowThing(string name, Transform parent, LightShowModel model, Material material, bool shadows)
        {
            _model = model;
            _mesh = ArtMeshFactory.BuildMesh(name, LightShowArt.AsArt(name, model).Parts[0]);
            var body = new GameObject(name);
            Root = body.transform;
            Root.SetParent(parent, false);
            body.AddComponent<MeshFilter>().sharedMesh = _mesh;
            MeshRenderer drawn = body.AddComponent<MeshRenderer>();
            drawn.sharedMaterial = material;
            drawn.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            drawn.receiveShadows = shadows;
            if (model.Lamps.Length > 0)
            {
                // The glow is drawn from an object that is never turned
                var glow = new GameObject(name + " glow");
                glow.transform.SetParent(parent, false);
                _glow = LightShowGlowSource.Add(glow, model.Lamps.Length, Mathf.Max(Reach(model.Min), Reach(model.Max)));
            }
            Show(false);
        }

        private static float Reach(Vec3 corner) => corner.Length;

        /// <summary>Something solid of its own, in its own space.</summary>
        public void Solid(Vector3 centre, Vector3 size)
        {
            var solid = new GameObject(Root.name + " solid") { layer = StructureBuilder.ObstaclesLayer, tag = "Rock" };
            solid.transform.SetParent(Root, false);
            solid.transform.localPosition = centre;
            solid.AddComponent<BoxCollider>().size = size;
        }

        public void Show(bool shown)
        {
            if (Root.gameObject.activeSelf != shown) Root.gameObject.SetActive(shown);
            if (_glow != null && _glow.gameObject.activeSelf != shown) _glow.gameObject.SetActive(shown);
        }

        /// <summary>Stand there. snow: straight up from the snow under it, for the light on it.</summary>
        public void Stand(Vector3 at, Quaternion turn, Vector3 snow)
        {
            Root.SetPositionAndRotation(at, turn);
            Show(true);
            if (_glow == null) return;
            _glow.transform.SetPositionAndRotation(at, Quaternion.identity);
            for (int i = 0; i < _model.Lamps.Length; i++)
            {
                ShowLamp lamp = _model.Lamps[i];
                Vector3 to = turn * SleighOutfit.ToUnity(lamp.At);
                if (lamp.OnSnow && snow.y > 0.2f)
                {
                    lamp.SlopeX = -snow.x / snow.y;
                    lamp.SlopeZ = -snow.z / snow.y;
                    to.y = to.x * lamp.SlopeX + to.z * lamp.SlopeZ + (_model.Lamps[i].At.Y);
                }
                lamp.At = new Vec3(to.x, to.y, to.z);
                _glow.Turn(i, lamp);
            }
        }

        public void Clear()
        {
            SleighBodies.Drop(_mesh);
        }

        /// <summary>
        /// The snow's height at a place and which way is up from it, taken round about it at arm's length. False while it is not built there.
        /// </summary>
        public static bool TrySnow(TerrainGenerator terrain, float x, float z, float reach, out Vector3 at, out Vector3 up)
        {
            at = new Vector3(x, 0f, z);
            up = Vector3.up;
            if (!terrain.TryGetSurfaceHeight(x, z, out at.y) || !terrain.TryGetSurfaceHeight(x - reach, z, out float left) || !terrain.TryGetSurfaceHeight(x + reach, z, out float right)
                || !terrain.TryGetSurfaceHeight(x, z - reach, out float above) || !terrain.TryGetSurfaceHeight(x, z + reach, out float below)) return false;
            up = new Vector3(left - right, 2f * reach, above - below).normalized;
            return true;
        }
    }
}

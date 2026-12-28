using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// The light over the ghost's head, which is what there is to see of it from far off: a tall, thin
    /// spike standing on its point, widest near the top, so that what shows of it over a brow is not a
    /// hair. In the figure's own colours, and through what stands in front of it faintly, like the figure.
    /// Twelve triangles, no shadow, nothing to bump into.
    /// </summary>
    public sealed class GhostBeacon
    {
        private const string ShaderName = "Shredsquatch/Ghost Rider";
        private const int Sides = 6;
        private const float WidestAt = 0.78f;       // of its height

        // As the figure's: what is hidden before anything has written its own depth, then the light
        private const int HiddenQueue = 2996, ColorQueue = 2998;

        // Hazed less than the figure, and its pale edge is broader: a dozen pixels have to stand out against
        // a bright sky, by their dark middle, and against the night, by their light sides
        private const float MostFog = 0.5f, RimPower = 0.8f, MiddleSolid = 1f;

        // What a brow hides of it shows through more plainly than a figure does: it is there to be seen from afar
        private static readonly Color HiddenTone = new Color(0.12f, 0.36f, 0.9f, 0.5f);

        private static readonly int SolidId = Shader.PropertyToID("_Solid");

        private readonly GameObject _object;
        private readonly Transform _root;
        private readonly Mesh _mesh;
        private readonly Material[] _materials;
        private float _solid = -1f;

        /// <summary>The light, out; null when its shader is not in the build.</summary>
        public static GhostBeacon Create(Transform parent)
        {
            Shader shader = Shader.Find(ShaderName);
            return shader != null ? new GhostBeacon(parent, shader) : null;
        }

        private GhostBeacon(Transform parent, Shader shader)
        {
            _object = new GameObject("GhostBeacon");
            _object.layer = parent.gameObject.layer;
            _object.SetActive(false);
            _root = _object.transform;
            _root.SetParent(parent, false);
            _mesh = Spike();
            _materials = new[] { Hidden(shader), Colored(shader) };

            _object.AddComponent<MeshFilter>().sharedMesh = _mesh;
            MeshRenderer renderer = _object.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = _materials;      // one part, drawn once with each
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        /// <summary>Where its point is, over the ghost's head.</summary>
        public Transform Root => _root;

        public bool IsVisible => _object != null && _object.activeSelf;

        // The share of the distance that is drawn at all (EnvironmentController pulls it in when the weather closes in) that the light keeps within
        private const float InsideTheFar = 0.85f;

        /// <summary>
        /// Stand it over a ghost whose feet are here, this far ahead (m), this solid (of 1). Where the view ends short of it, it stands nearer
        /// the eye and as much smaller: in the same place and of the same size on the screen, in any weather.
        /// </summary>
        public void Show(Vector3 feet, double gap, float solid, Camera camera = null)
        {
            float share = solid * (float)GhostGap.Beacon(gap);
            bool visible = share > 0.004f;
            if (_object.activeSelf != visible) _object.SetActive(visible);
            if (!visible) return;

            float width = (float)GhostGap.BeaconWidth(gap);
            _root.position = feet + Vector3.up * (float)GhostGap.BeaconLift(gap);
            _root.localScale = new Vector3(width, (float)GhostGap.BeaconHeight(gap), width);
            if (camera != null)
            {
                Vector3 eye = camera.transform.position, away = _root.position - eye;
                float reach = InsideTheFar * camera.farClipPlane, far = away.magnitude;
                if (far > reach)
                {
                    _root.position = eye + away * (reach / far);
                    _root.localScale *= reach / far;
                }
            }
            if (Mathf.Abs(share - _solid) < 0.004f) return;
            _solid = share;
            for (int i = 0; i < _materials.Length; i++) _materials[i].SetFloat(SolidId, share);
        }

        public void Hide()
        {
            if (_object != null && _object.activeSelf) _object.SetActive(false);
        }

        public void Destroy()
        {
            if (_mesh != null) Object.Destroy(_mesh);
            for (int i = 0; i < _materials.Length; i++) Object.Destroy(_materials[i]);
            if (_object != null) Object.Destroy(_object);
        }

        private static Material Colored(Shader shader)
        {
            var material = new Material(shader) { name = "GhostBeacon", renderQueue = ColorQueue };
            material.SetFloat("_MostFog", MostFog);
            material.SetFloat("_RimPower", RimPower);
            material.SetFloat("_FarSolid", MiddleSolid);
            return material;
        }

        private static Material Hidden(Shader shader)
        {
            var material = new Material(shader) { name = "GhostBeaconHidden", renderQueue = HiddenQueue };
            material.SetColor("_HiddenColor", HiddenTone);
            material.SetFloat("_MostFog", MostFog);
            material.SetFloat("_Flat", 1f);
            material.SetFloat("_ZTest", (float)CompareFunction.Greater);
            return material;
        }

        // One metre tall and one wide, on its point. The normals point straight out all the way up, so the
        // shader gives it a pale edge down either side
        private static Mesh Spike()
        {
            var vertices = new List<Vector3>(Sides * 3);
            var normals = new List<Vector3>(Sides * 3);
            var triangles = new List<int>(Sides * 6);
            for (int i = 0; i < Sides; i++)
            {
                float angle = i * 2f * Mathf.PI / Sides, middle = (i + 0.5f) * 2f * Mathf.PI / Sides;
                var out0 = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
                var outMiddle = new Vector3(Mathf.Sin(middle), 0f, Mathf.Cos(middle));
                vertices.Add(out0 * 0.5f + Vector3.up * WidestAt);
                normals.Add(out0);
                vertices.Add(Vector3.zero);
                normals.Add(outMiddle);
                vertices.Add(Vector3.up);
                normals.Add(outMiddle);

                int here = i * 3, next = (i + 1) % Sides * 3;
                triangles.Add(here);
                triangles.Add(here + 1);
                triangles.Add(next);
                triangles.Add(here);
                triangles.Add(next);
                triangles.Add(here + 2);
            }

            var mesh = new Mesh { name = "GhostBeacon" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}

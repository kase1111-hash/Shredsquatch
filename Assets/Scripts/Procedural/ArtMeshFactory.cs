using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;

namespace Shredsquatch.Procedural
{
    /// <summary>
    /// Turns the engine-free models of Shredsquatch.Art into meshes and materials. Each model
    /// variant is built once and shared by every object that shows it; so is each surface's
    /// material, however many models use the same colour.
    /// </summary>
    public static class ArtMeshFactory
    {
        private sealed class BuiltPart
        {
            public string Name;
            public Mesh Mesh;
            public Material Material;
        }

        private static readonly Dictionary<int, BuiltPart[]> _models = new Dictionary<int, BuiltPart[]>();
        private static readonly Dictionary<string, Material> _materials = new Dictionary<string, Material>();

        // With domain reload off in the editor, statics outlive the objects they point at
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _models.Clear();
            _materials.Clear();
        }

        /// <summary>
        /// Add a model under parent as a child named "Art". template is a material whose shader
        /// is known to be in the build (any lit material already on the object will do).
        /// </summary>
        public static Transform Attach(ArtKind kind, int variant, Transform parent, Material template = null)
        {
            BuiltPart[] parts = GetParts(kind, variant, template);

            var root = new GameObject("Art");
            root.layer = parent.gameObject.layer;
            root.transform.SetParent(parent, false);

            for (int i = 0; i < parts.Length; i++)
            {
                var part = new GameObject(parts[i].Name);
                part.layer = root.layer;
                part.transform.SetParent(root.transform, false);
                part.AddComponent<MeshFilter>().sharedMesh = parts[i].Mesh;
                part.AddComponent<MeshRenderer>().sharedMaterial = parts[i].Material;
            }

            return root.transform;
        }

        private static BuiltPart[] GetParts(ArtKind kind, int variant, Material template)
        {
            int count = ArtLibrary.VariantCount(kind);
            variant = ((variant % count) + count) % count;
            int key = (int)kind * 1000 + variant;

            if (_models.TryGetValue(key, out BuiltPart[] parts) && parts.Length > 0 && parts[0].Mesh != null)
            {
                return parts;
            }

            ArtModel model = ArtLibrary.Build(kind, variant);
            var built = new List<BuiltPart>(model.Parts.Count);
            for (int i = 0; i < model.Parts.Count; i++)
            {
                ArtPart part = model.Parts[i];
                if (part.Vertices.Count == 0) continue;

                built.Add(new BuiltPart
                {
                    Name = part.Name,
                    Mesh = BuildMesh(model.Name + "_" + part.Name, part),
                    Material = GetMaterial(part, template)
                });
            }

            parts = built.ToArray();
            _models[key] = parts;
            return parts;
        }

        /// <summary>A part as a mesh of its own (flat shaded). The caller owns it.</summary>
        public static Mesh BuildMesh(string name, ArtPart part)
        {
            int count = part.Vertices.Count;
            var vertices = new Vector3[count];
            var normals = new Vector3[count];
            var triangles = new int[count];

            for (int i = 0; i < count; i++)
            {
                Vec3 v = part.Vertices[i];
                Vec3 n = part.Normals[i];
                vertices[i] = new Vector3(v.X, v.Y, v.Z);
                normals[i] = new Vector3(n.X, n.Y, n.Z);
                triangles[i] = i;       // flat shaded: no vertex is shared
            }

            var mesh = new Mesh { name = name };
            if (count > 65535) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            return mesh;
        }

        /// <summary>The shared material for a part's colour and finish, made on first use.</summary>
        public static Material GetMaterial(ArtPart part, Material template)
        {
            string key = part.Color.R.ToString("F3") + "," + part.Color.G.ToString("F3") + "," + part.Color.B.ToString("F3")
                + "|" + part.Emission.R.ToString("F3") + "," + part.Emission.G.ToString("F3") + "," + part.Emission.B.ToString("F3")
                + "|" + part.Smoothness.ToString("F2") + "|" + part.Metallic.ToString("F2");

            if (_materials.TryGetValue(key, out Material material) && material != null) return material;

            material = ProceduralRig.CreateMaterial(template, new Color(part.Color.R, part.Color.G, part.Color.B));
            material.name = "Art " + key;
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", part.Smoothness);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", part.Metallic);

            // A copied template may glow; a part glows only if the model says so
            if (part.Emission.IsBlack)
            {
                material.DisableKeyword("_EMISSION");
                if (material.HasProperty("_EmissionColor")) material.SetColor("_EmissionColor", Color.black);
            }
            else
            {
                ProceduralRig.SetEmission(material, new Color(part.Emission.R, part.Emission.G, part.Emission.B));
            }

            _materials[key] = material;
            return material;
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;

namespace Shredsquatch.Procedural
{
    /// <summary>
    /// Turns the engine-free models of Shredsquatch.Art into meshes and materials. Each model
    /// variant is built once and shared by every object that shows it; so is each surface's
    /// material, however many models use the same colour and pattern.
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
        private static readonly Dictionary<string, BuiltPart[]> _namedModels = new Dictionary<string, BuiltPart[]>();
        private static readonly Dictionary<string, Material> _materials = new Dictionary<string, Material>();

        // Kept between meshes, so that a chunk's worth of them does not leave a list each behind
        private static readonly List<Vec2> _projected = new List<Vec2>();

        // The same for the arrays a mesh is copied through: they stay as roomy as the biggest mesh yet, up to
        // KeptRoom vertices. A mesh bigger than that gets its own.
        private const int KeptRoom = 1 << 16;
        private static Vector3[] _vertices = new Vector3[0], _normals = new Vector3[0];
        private static Vector2[] _uvs = new Vector2[0];
        private static int[] _triangles = new int[0];

        // With domain reload off in the editor, statics outlive the objects they point at
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _models.Clear();
            _namedModels.Clear();
            _materials.Clear();
        }

        /// <summary>
        /// Add a model that is not one of the ArtKinds (a prop, an NPC, a piece of the rider's
        /// outfit) under parent as a child named "Art", one child per part, named after the part.
        /// key names the model: build runs only the first time a key is asked for, and every
        /// object with the same key shares its meshes. Use one key per distinct model
        /// ("Snowman/Body/2"). Parts with no triangles are skipped.
        /// </summary>
        public static Transform AttachModel(string key, System.Func<ArtModel> build, Transform parent, Material template = null)
        {
            if (!_namedModels.TryGetValue(key, out BuiltPart[] parts) || parts.Length == 0 || parts[0].Mesh == null)
            {
                parts = BuildParts(build(), template);
                _namedModels[key] = parts;
            }

            return AttachParts(parts, parent);
        }

        /// <summary>
        /// Add a model under parent as a child named "Art". template is a material whose shader
        /// is known to be in the build (any lit material already on the object will do).
        /// </summary>
        public static Transform Attach(ArtKind kind, int variant, Transform parent, Material template = null)
        {
            return AttachParts(GetParts(kind, variant, template), parent);
        }

        private static Transform AttachParts(BuiltPart[] parts, Transform parent)
        {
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

            parts = BuildParts(ArtLibrary.Build(kind, variant), template);
            _models[key] = parts;
            return parts;
        }

        private static BuiltPart[] BuildParts(ArtModel model, Material template)
        {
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

            return built.ToArray();
        }

        /// <summary>
        /// A part as a mesh of its own, with the part's own normals and with UVs when it has some or when
        /// it has a texture to be laid on it. The caller owns it.
        /// A mesh that is only drawn gives its copy in memory up. One that a MeshCollider is made from has
        /// to keep it (forCollider): without it a player cannot make the collider and logs an engine error
        /// each time, while the Editor makes it all the same, so nothing shows there.
        /// </summary>
        public static Mesh BuildMesh(string name, ArtPart part, bool forCollider = false)
        {
            int count = part.Vertices.Count;
            MakeRoom(count);
            Vector3[] vertices = _vertices, normals = _normals;
            int[] triangles = _triangles;

            for (int i = 0; i < count; i++)
            {
                Vec3 v = part.Vertices[i];
                Vec3 n = part.Normals[i];
                vertices[i] = new Vector3(v.X, v.Y, v.Z);
                normals[i] = new Vector3(n.X, n.Y, n.Z);
                triangles[i] = i;       // no vertex is shared
            }

            var mesh = new Mesh { name = name };
            if (count > 65535) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(vertices, 0, count);
            mesh.SetNormals(normals, 0, count);
            if (LayUvs(part)) mesh.SetUVs(0, _uvs, 0, count);
            mesh.SetTriangles(triangles, 0, count, 0, false);
            mesh.RecalculateBounds();
            if (count > KeptRoom) LetGo();
            if (!forCollider) mesh.UploadMeshData(true);
            return mesh;
        }

        // Room for a mesh of this many vertices in the arrays every mesh is copied through
        private static void MakeRoom(int count)
        {
            if (_vertices.Length >= count) return;

            int room = Mathf.Max(count, Mathf.Min(KeptRoom, Mathf.NextPowerOfTwo(Mathf.Max(count, 1024))));
            _vertices = new Vector3[room];
            _normals = new Vector3[room];
            _uvs = new Vector2[room];
            _triangles = new int[room];
        }

        private static void LetGo()
        {
            _vertices = _normals = new Vector3[0];
            _uvs = new Vector2[0];
            _triangles = new int[0];
        }

        // Puts the part's own UVs, or the ones its texture is projected with, into _uvs; false when it needs none
        private static bool LayUvs(ArtPart part)
        {
            List<Vec2> from = part.Uvs;
            if (from.Count != part.Vertices.Count || from.Count == 0)
            {
                if (part.Texture == ArtTexture.None) return false;
                from = _projected;
                ArtProjection.Box(part, ArtTextureArt.Metres(part.Texture), from);
            }

            for (int i = 0; i < from.Count; i++) _uvs[i] = new Vector2(from[i].X, from[i].Y);
            _projected.Clear();
            return true;
        }

        /// <summary>
        /// GetMaterial without the part's texture: for a mesh that was not made by BuildMesh and has no
        /// UVs, on which a texture would be one flat, darker shade.
        /// </summary>
        public static Material GetPlainMaterial(ArtPart part, Material template)
        {
            if (part.Texture == ArtTexture.None && part.Spray == SprayKind.None && !part.Needles) return GetMaterial(part, template);

            ArtPart plain = part.CopyFinish();
            plain.Texture = ArtTexture.None;
            plain.Spray = SprayKind.None;
            plain.Needles = false;
            return GetMaterial(plain, template);
        }

        /// <summary>
        /// The shared material for a part's colour, finish and texture, made on first use. A texture
        /// darkens what it lies on, so the colour under it is lifted by as much: the part keeps the
        /// colour it was painted, whichever it wears. What was sprayed wears the one material of its kind, and all needles wear one.
        /// </summary>
        public static Material GetMaterial(ArtPart part, Material template)
        {
            if (part.Spray != SprayKind.None) return SprayPaintMaterial.Get(part.Spray, template);
            if (part.Needles) return NeedleMaterial.Get(template);

            string key = part.Color.R.ToString("F3") + "," + part.Color.G.ToString("F3") + "," + part.Color.B.ToString("F3")
                + "|" + part.Emission.R.ToString("F3") + "," + part.Emission.G.ToString("F3") + "," + part.Emission.B.ToString("F3")
                + "|" + part.Smoothness.ToString("F2") + "|" + part.Metallic.ToString("F2");
            if (part.Texture != ArtTexture.None) key += "|" + part.Texture;

            if (_materials.TryGetValue(key, out Material material) && material != null) return material;

            Texture2D texture = ArtTextureCache.Get(part.Texture);
            ArtColor color = texture != null ? ArtTextureArt.Lift(part.Color, part.Texture) : part.Color;
            material = ProceduralRig.CreateMaterial(template, new Color(color.R, color.G, color.B));
            material.name = "Art " + key;
            if (texture != null) SetTexture(material, texture);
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

        /// <summary>Lay a texture on a lit material, once over the UVs whatever its template was tiled by.</summary>
        public static void SetTexture(Material material, Texture texture)
        {
            string slot = material.HasProperty("_BaseMap") ? "_BaseMap" : "_MainTex";
            if (!material.HasProperty(slot)) return;
            material.SetTexture(slot, texture);
            material.SetTextureScale(slot, Vector2.one);
            material.SetTextureOffset(slot, Vector2.zero);
        }
    }
}

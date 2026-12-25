using System;
using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Procedural;
using Shredsquatch.Terrain;

namespace Shredsquatch.MiniGames
{
    /// <summary>
    /// The mini games' models, each in one draw or two: every plain part's colour and light is one dot of a small
    /// picture that they all share, so that only what has a pattern (wood) is a surface of its own. What they give off
    /// goes down by day and up at night with the town's lights. Every model is built once, and kept.
    /// </summary>
    public static class MiniGameModels
    {
        private const int Size = 16, Dots = Size * Size;
        private const float Smoothness = 0.25f;

        private struct Built
        {
            public Mesh Mesh;
            public Material Material;
        }

        private static readonly Dictionary<string, Built[]> _models = new Dictionary<string, Built[]>();
        private static readonly Dictionary<(int, int), int> _dots = new Dictionary<(int, int), int>();
        private static readonly Color32[] _colorOf = new Color32[Dots], _lightOf = new Color32[Dots];
        private static Material _material;
        private static Texture2D _colors, _lights;

        /// <summary>A lit material whose shader is known to be in the build, for the sets to copy (MiniGameDirector sets it; null: the shader by name).</summary>
        public static Material Template { get; set; }

        // With domain reload off in the editor, statics outlive the objects they point at
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _models.Clear();
            _dots.Clear();
            _material = Template = null;
            _colors = _lights = null;
        }

        /// <summary>
        /// Add a model under a new child of parent, and give that child back. key names the model: build runs only the
        /// first time it is asked for.
        /// </summary>
        public static Transform Attach(string key, Func<ArtModel> build, Transform parent, Material template)
        {
            if (!_models.TryGetValue(key, out Built[] parts) || parts.Length == 0 || parts[0].Mesh == null || parts[0].Material == null)
            {
                parts = Build(build(), template);
                _models[key] = parts;
            }

            var root = new GameObject(key);
            root.layer = parent.gameObject.layer;
            root.transform.SetParent(parent, false);
            for (int i = 0; i < parts.Length; i++)
            {
                GameObject on = root;
                if (i > 0)
                {
                    on = new GameObject("Pattern");
                    on.layer = root.layer;
                    on.transform.SetParent(root.transform, false);
                }
                on.AddComponent<MeshFilter>().sharedMesh = parts[i].Mesh;
                on.AddComponent<MeshRenderer>().sharedMaterial = parts[i].Material;
            }
            return root.transform;
        }

        private static Built[] Build(ArtModel model, Material template)
        {
            var built = new List<Built>();
            var plain = new ArtPart { Name = model.Name };
            bool more = false;
            for (int i = 0; i < model.Parts.Count; i++)
            {
                ArtPart part = model.Parts[i];
                if (part.Vertices.Count == 0) continue;
                if (part.Texture != ArtTexture.None)
                {
                    built.Add(new Built { Mesh = ArtMeshFactory.BuildMesh(model.Name + "_" + part.Name, part), Material = ArtMeshFactory.GetMaterial(part, template) });
                    continue;
                }

                int dot = DotOf(part.Color, part.Emission, ref more);
                var uv = new Vec2((dot % Size + 0.5f) / Size, (dot / Size + 0.5f) / Size);
                for (int k = 0; k < part.Vertices.Count; k++)
                {
                    plain.Vertices.Add(part.Vertices[k]);
                    plain.Normals.Add(part.Normals[k]);
                    plain.Uvs.Add(uv);
                }
            }

            if (plain.Vertices.Count > 0)
            {
                built.Insert(0, new Built { Mesh = ArtMeshFactory.BuildMesh(model.Name, plain), Material = MaterialOf(template) });
                if (more) Show();
            }
            return built.ToArray();
        }

        // The dot with this colour and this light, a new one if there is none yet
        private static int DotOf(ArtColor color, ArtColor light, ref bool more)
        {
            Color32 c = new Color(color.R, color.G, color.B), l = new Color(light.R, light.G, light.B);
            var key = (c.r | c.g << 8 | c.b << 16, l.r | l.g << 8 | l.b << 16);
            if (_dots.TryGetValue(key, out int dot)) return dot;

            // Far more than all the games have colours; if there were ever too many, the last is shared
            dot = Mathf.Min(_dots.Count, Dots - 1);
            _dots[key] = dot;
            _colorOf[dot] = c;
            _lightOf[dot] = l;
            more = true;
            return dot;
        }

        private static Material MaterialOf(Material template)
        {
            if (_material != null) return _material;
            _colors = NewPicture("Mini game colours", false);
            // Linear: a material's emission colour is taken as it is written, and so is this
            _lights = NewPicture("Mini game lights", true);
            Show();

            _material = ProceduralRig.CreateMaterial(template, Color.white);
            _material.name = "Mini games";
            ArtMeshFactory.SetTexture(_material, _colors);
            if (_material.HasProperty("_EmissionMap")) _material.SetTexture("_EmissionMap", _lights);
            if (_material.HasProperty("_Smoothness")) _material.SetFloat("_Smoothness", Smoothness);
            if (_material.HasProperty("_Metallic")) _material.SetFloat("_Metallic", 0f);
            TownBuilder.RegisterGlow(_material, Color.white);
            return _material;
        }

        private static void Show()
        {
            _colors.SetPixels32(_colorOf);
            _colors.Apply(false);
            _lights.SetPixels32(_lightOf);
            _lights.Apply(false);
        }

        private static Texture2D NewPicture(string name, bool linear)
        {
            // Flat dots of colour: no blending between them, near or far
            return new Texture2D(Size, Size, TextureFormat.RGBA32, false, linear)
            {
                name = name,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Point
            };
        }
    }
}

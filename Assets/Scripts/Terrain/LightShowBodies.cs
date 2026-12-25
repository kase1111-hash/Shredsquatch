using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Procedural;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// What all of the light show shares: the one material everything in it is drawn with, its two pictures of LightShowPalette (the colours
    /// by day, and the light each has at this moment, which LightShowLamps writes again and again), and the meshes of the giant tree, the
    /// workshop, its cogs and the gifts on its belt. So thousands of bulbs blink for one small picture a few times a
    /// second. TerrainGenerator.LightShow.cs lets the meshes go when no light show is left.
    /// </summary>
    public static class LightShowBodies
    {
        private static Material _material;
        private static Texture2D _colors, _lights;
        private static readonly byte[] _picture = new byte[LightShowPalette.Cells * 4];
        private static Mesh _tree, _workshop, _cog, _smallCog, _gifts;

        // With domain reload off in the editor, statics outlive the objects they point at
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _material = null;
            _colors = _lights = null;
            _tree = _workshop = _cog = _smallCog = _gifts = null;
            LightShowArt.Forget();
        }

        /// <summary>True once something of a light show has been drawn: before that there are no lights to turn.</summary>
        public static bool HasMaterial => _material != null;

        /// <summary>The picture of the lights (for tests).</summary>
        public static Texture2D Lights => _lights;

        /// <summary>The one material, made on first use from the terrain's plain one.</summary>
        public static Material MaterialOf(Material template)
        {
            if (_material != null) return _material;

            _colors = NewPicture("Light show colours", false);
            var colors = new Color32[LightShowPalette.Cells];
            for (int cell = 0; cell < colors.Length; cell++)
            {
                ArtColor c = LightShowPalette.Color(cell);
                colors[cell] = new Color(c.R, c.G, c.B);
            }
            _colors.SetPixels32(colors);
            _colors.Apply(false, true);

            // Linear: a material's emission colour is taken as it is written, and so is this
            _lights = NewPicture("Light show lights", true);
            WriteLights(0);

            _material = ProceduralRig.CreateMaterial(template, Color.white);
            _material.name = "Light show";
            ArtMeshFactory.SetTexture(_material, _colors);
            if (_material.HasProperty("_EmissionMap")) _material.SetTexture("_EmissionMap", _lights);
            if (_material.HasProperty("_Smoothness")) _material.SetFloat("_Smoothness", LightShowPalette.Smoothness);
            if (_material.HasProperty("_Metallic")) _material.SetFloat("_Metallic", 0f);
            // By day a quarter of it is left, as of the town's windows
            TownBuilder.RegisterGlow(_material, Color.white);
            return _material;
        }

        /// <summary>Every light as it is seconds into its rounds.</summary>
        public static void WriteLights(double seconds)
        {
            if (_lights == null) return;
            LightShowPalette.WriteLights(seconds, _picture);
            _lights.SetPixelData(_picture, 0);
            _lights.Apply(false);
        }

        /// <summary>The mesh every giant tree, or every workshop, shows.</summary>
        public static Mesh Shared(LightShowKind kind, bool light)
        {
            if (kind == LightShowKind.GiantTree) return _tree != null ? _tree : _tree = Build(kind.ToString(), LightShowArt.Model(kind, 0, light));
            return _workshop != null ? _workshop : _workshop = Build(kind.ToString(), LightShowArt.Model(kind, 0, light));
        }

        public static Mesh Cog(bool small)
        {
            if (small) return _smallCog != null ? _smallCog : _smallCog = Build("SmallCog", LightShowArt.Cog(true));
            return _cog != null ? _cog : _cog = Build("Cog", LightShowArt.Cog(false));
        }

        public static Mesh BeltGifts() => _gifts != null ? _gifts : _gifts = Build("BeltGifts", LightShowArt.BeltGifts());

        private static Mesh Build(string name, LightShowModel model)
        {
            return ArtMeshFactory.BuildMesh("LightShow_" + name, LightShowArt.AsArt(name, model).Parts[0]);
        }

        /// <summary>No light show is left: its meshes and models go. The material stays, which is two pictures of 256 dots.</summary>
        public static void Release()
        {
            Drop(ref _tree);
            Drop(ref _workshop);
            Drop(ref _cog);
            Drop(ref _smallCog);
            Drop(ref _gifts);
            LightShowArt.Forget();
        }

        private static void Drop(ref Mesh mesh)
        {
            if (mesh != null)
            {
                if (Application.isPlaying) Object.Destroy(mesh);
                else Object.DestroyImmediate(mesh);
            }
            mesh = null;
        }

        private static Texture2D NewPicture(string name, bool linear)
        {
            // Flat squares of colour: no blending between them, near or far
            return new Texture2D(LightShowPalette.Size, LightShowPalette.Size, TextureFormat.RGBA32, false, linear)
            {
                name = name,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Point
            };
        }
    }
}

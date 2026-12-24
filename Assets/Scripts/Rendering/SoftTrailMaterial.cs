using UnityEngine;

namespace Shredsquatch.Rendering
{
    /// <summary>
    /// The material the board trails and the snow dust are drawn with: the Soft Trail shader and the
    /// one picture they share (SoftAtlas, made once). A build without the shader falls back to the
    /// sprites' own, which covers but cannot add light (HasAdd), and knows neither fog nor the fade
    /// in front of the lens: SoftMeshView then works those into the colours itself.
    /// </summary>
    public static class SoftTrailMaterial
    {
        private const string ShaderName = "Shredsquatch/Soft Trail";
        private const string FallbackName = "Sprites/Default";

        /// <summary>
        /// Draw order: over the marks in the snow (SnowTrackSystem.RenderQueue) and under the falling
        /// snow (3000). The dust veils the trail, and both lie over the fog in the hollows.
        /// </summary>
        public const int FogQueue = 2994;
        public const int TrailQueue = 2995;
        public const int DustQueue = 2996;

        private static Texture2D s_atlas;
        private static Shader s_shader;

        /// <summary>Whether a point's third texture coordinate makes it add its light. Known once a material has been made.</summary>
        public static bool HasAdd { get; private set; } = true;

        // With domain reload off in the editor, statics outlive the objects they point at
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_atlas = null;
            s_shader = null;
            HasAdd = true;
        }

        /// <summary>The shapes and shades, built on first use and kept.</summary>
        public static Texture2D Atlas
        {
            get
            {
                if (s_atlas != null) return s_atlas;

                // Its colours are multipliers of light, not a picture: no display curve is undone
                s_atlas = new Texture2D(SoftAtlas.Size, SoftAtlas.Size, TextureFormat.RGBA32, true, true)
                {
                    name = "SoftAtlas",
                    wrapModeU = TextureWrapMode.Repeat,
                    wrapModeV = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear,
                    anisoLevel = 1,
                    hideFlags = HideFlags.DontSave
                };
                s_atlas.SetPixelData(SoftAtlas.Build(), 0);
                s_atlas.Apply(true, true);
                return s_atlas;
            }
        }

        /// <summary>A new material drawn at queue; the caller destroys it. Null when neither shader is there.</summary>
        public static Material Create(int queue, string name)
        {
            if (s_shader == null)
            {
                s_shader = Shader.Find(ShaderName);
                HasAdd = s_shader != null && s_shader.isSupported;
                if (!HasAdd) s_shader = Shader.Find(FallbackName);
            }
            if (s_shader == null) return null;

            return new Material(s_shader) { name = name, mainTexture = Atlas, renderQueue = queue };
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;

namespace Shredsquatch.Procedural
{
    /// <summary>
    /// The tiling textures of ArtTextureArt as Unity textures, each made the first time something
    /// wears it and shared from then on (87 KB each, with mipmaps).
    /// </summary>
    public static class ArtTextureCache
    {
        private static readonly Dictionary<ArtTexture, Texture2D> _textures = new Dictionary<ArtTexture, Texture2D>();
        private static bool _failed;

        // With domain reload off in the editor, statics outlive the objects they point at
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _textures.Clear();
            _failed = false;
        }

        /// <summary>The texture of a kind; null for None, and when it cannot be made (the surface is then plain).</summary>
        public static Texture2D Get(ArtTexture kind)
        {
            if (kind == ArtTexture.None) return null;
            if (_textures.TryGetValue(kind, out Texture2D texture) && texture != null) return texture;
            if (_failed) return null;

            try
            {
                texture = Make(kind);
            }
            catch (System.Exception e)
            {
                _failed = true;
                Debug.LogWarning("[ArtTextureCache] A surface texture could not be made: " + e.Message);
                return null;
            }

            _textures[kind] = texture;
            return texture;
        }

        private static Texture2D Make(ArtTexture kind)
        {
            byte[] shades = ArtTextureArt.Build(kind);
            var pixels = new Color32[shades.Length];
            for (int i = 0; i < shades.Length; i++) pixels[i] = new Color32(shades[i], shades[i], shades[i], 255);

            var texture = new Texture2D(ArtTextureArt.Size, ArtTextureArt.Size, TextureFormat.RGBA32, true, false)
            {
                name = "Art " + kind,
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 2
            };
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }
    }
}

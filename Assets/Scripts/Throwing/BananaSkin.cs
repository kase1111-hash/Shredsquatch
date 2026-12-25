using UnityEngine;
using Shredsquatch.Art;

namespace Shredsquatch.Throwing
{
    /// <summary>
    /// Puts the brown on a banana's ends: ArtMeshFactory gives it the one yellow its part is painted, and this
    /// a copy of that material with the strip of shades (ProjectileArt.BananaShade) laid along it. Made with the
    /// first banana and shared by them all; without it they are yellow from end to end.
    /// </summary>
    public static class BananaSkin
    {
        private static Texture2D _shades;
        private static Material _material;
        private static bool _failed;

        // With domain reload off in the editor, statics outlive the objects they point at
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _shades = null;
            _material = null;
            _failed = false;
        }

        /// <summary>Dress every renderer under art, a banana that ArtMeshFactory has just attached.</summary>
        public static void PutOn(Transform art)
        {
            MeshRenderer[] renderers = art.GetComponentsInChildren<MeshRenderer>(true);
            if (renderers.Length == 0 || _failed) return;

            try
            {
                if (_material == null) _material = Make(renderers[0].sharedMaterial);
            }
            catch (System.Exception e)
            {
                _failed = true;
                Debug.LogWarning("[Throwing] The shades could not be laid on: " + e.Message);
                return;
            }
            for (int i = 0; i < renderers.Length; i++) renderers[i].sharedMaterial = _material;
        }

        private static Material Make(Material plain)
        {
            if (_shades == null)
            {
                var pixels = new Color32[ProjectileArt.BananaShades];
                for (int i = 0; i < pixels.Length; i++)
                {
                    ArtColor c = ProjectileArt.BananaShade(i);
                    pixels[i] = new Color(c.R, c.G, c.B);
                }
                _shades = new Texture2D(pixels.Length, 1, TextureFormat.RGBA32, false)
                {
                    name = "Crescent Shades",
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear
                };
                _shades.SetPixels32(pixels);
                _shades.Apply(false, true);
            }

            var material = new Material(plain) { name = "Art Crescent" };
            Procedural.ArtMeshFactory.SetTexture(material, _shades);
            return material;
        }
    }
}

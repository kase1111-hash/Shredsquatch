using UnityEngine;
using Shredsquatch.Art;

namespace Shredsquatch.Procedural
{
    /// <summary>
    /// The one material of the evergreens' needles, with the small picture of their colours (NeedleColours) on
    /// it: the lit material everything wears, solid, no keyword and no glow. ArtMeshFactory hands it to every
    /// part marked as needles, so the pines, spruces, firs, blue spruces and ponderosas of a chunk are one draw.
    /// Shared: never recolour or destroy it. The picture is a couple of KB and made with the material.
    /// </summary>
    public static class NeedleMaterial
    {
        private static Material _material;

        // With domain reload off in the editor, statics outlive the objects they point at
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _material = null;
        }

        /// <summary>The needles' material. template: a lit material whose shader is known to be in the build, or null.</summary>
        public static Material Get(Material template)
        {
            if (_material != null) return _material;

            Texture2D picture = Picture();
            // Without its picture everything is the pines' green, not white
            ArtColor plain = NeedleColours.Of(NeedleTone.Pine);
            Material material = ProceduralRig.CreateMaterial(template, picture != null ? Color.white : new Color(plain.R, plain.G, plain.B));
            material.name = "Needles";
            if (picture != null) ArtMeshFactory.SetTexture(material, picture);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", NeedleColours.Smoothness);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
            material.DisableKeyword("_EMISSION");
            if (material.HasProperty("_EmissionColor")) material.SetColor("_EmissionColor", Color.black);
            _material = material;
            return material;
        }

        private static Texture2D Picture()
        {
            try
            {
                var picture = new Texture2D(NeedleColours.Width, NeedleColours.Height, TextureFormat.RGBA32, NeedleColours.Mips, false)
                {
                    name = "NeedleColours",
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Trilinear,
                    anisoLevel = 1
                };
                picture.SetPixelData(NeedleColours.Build(), 0);
                picture.Apply(true, true);
                return picture;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[NeedleMaterial] The needles' colours could not be made: " + e.Message);
                return null;
            }
        }
    }
}

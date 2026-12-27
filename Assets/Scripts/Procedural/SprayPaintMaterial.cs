using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Art;

namespace Shredsquatch.Procedural
{
    /// <summary>
    /// The materials of what was painted with a spray can (SprayPaint, SprayBoards), and of what is written in the snow (SoakedSnow), one a kind for the whole
    /// mountain. ArtMeshFactory hands them to every part that asks for one.
    /// The lime coat is the lit material everything wears, blended over what it was sprayed on through the
    /// shader's own blend properties and no keyword (as SnowTrackSystem's and ClearIceMaterial's), so that a
    /// WebGL build cannot have stripped the variant: it takes the sun, shade, headlamp and fog as solid paint
    /// did, and its glow fades out with its cover. It lies under the tracks a board presses into it. Should the
    /// blending fail it is the solid lime it used to be. The boards are plain solid materials with a picture.
    /// Each picture is made the first time something wears it (171 KB for the coat, 341 KB for a sheet, on the graphics card).
    /// </summary>
    public static class SprayPaintMaterial
    {
        /// <summary>Just before the tracks in the snow (2990), after everything solid.</summary>
        public const int CoatQueue = 2989;

        /// <summary>What is written in the snow lies under any paint that is sprayed on it.</summary>
        public const int SoakedQueue = 2988;

        // Past these mipmaps a sheet's strips would run together
        private const int SheetMips = 5;

        private static readonly Material[] Made = new Material[SprayKinds.Count];     // by SprayKind
        private static readonly Texture2D[] Pictures = new Texture2D[SprayKinds.Count];

        // With domain reload off in the editor, statics outlive the objects they point at
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            for (int i = 0; i < Made.Length; i++)
            {
                Made[i] = null;
                Pictures[i] = null;
            }
        }

        /// <summary>The material of a kind of paint. template: a lit material whose shader is known to be in the build, or null. Null for None.</summary>
        public static Material Get(SprayKind kind, Material template)
        {
            int at = (int)kind;
            if (at <= 0 || at >= Made.Length) return null;
            if (Made[at] != null) return Made[at];

            Material material = kind == SprayKind.Coat ? Coat(kind, "SprayedLime", SprayPaint.Lime, SprayPaint.LimeGlow, SprayPaint.Smoothness, CoatQueue, template)
                : kind == SprayKind.Soaked ? Coat(kind, "SoakedSnow", SoakedSnow.Yellow, SoakedSnow.Glow, SoakedSnow.Smoothness, SoakedQueue, template)
                : Sheet(kind, template);
            Made[at] = material;
            return material;
        }

        // What is laid over the snow or a deck (SprayKinds.IsLaidOver)
        private static Material Coat(SprayKind kind, string name, ArtColor color, ArtColor glow, float smoothness, int queue, Material template)
        {
            Material material = ProceduralRig.CreateMaterial(template, new Color(color.R, color.G, color.B, 1f));
            material.name = name;
            // A glow of its own, so the place to jump still reads lime at dusk and at night
            ProceduralRig.SetEmission(material, new Color(glow.R, glow.G, glow.B));
            Finish(material, smoothness);

            Texture2D picture = Picture(kind);
            if (picture == null) return material;

            ArtMeshFactory.SetTexture(material, picture);
            if (material.HasProperty("_Surface")) material.SetFloat("_Surface", 1f);
            if (material.HasProperty("_SrcBlend")) material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (material.HasProperty("_DstBlend")) material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            if (material.HasProperty("_SrcBlendAlpha")) material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            if (material.HasProperty("_DstBlendAlpha")) material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            if (material.HasProperty("_ZWrite")) material.SetFloat("_ZWrite", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = queue;
            return material;
        }

        private static Material Sheet(SprayKind kind, Material template)
        {
            Material material = ProceduralRig.CreateMaterial(template, Color.white);
            material.name = "Sprayed" + kind;
            material.DisableKeyword("_EMISSION");
            Finish(material, SprayPaint.Smoothness);
            Texture2D picture = Picture(kind);
            if (picture != null) ArtMeshFactory.SetTexture(material, picture);
            return material;
        }

        private static void Finish(Material material, float smoothness)
        {
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
        }

        private static Texture2D Picture(SprayKind kind)
        {
            int at = (int)kind;
            if (Pictures[at] != null) return Pictures[at];
            try
            {
                Pictures[at] = Make(kind);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[SprayPaintMaterial] A sprayed picture could not be made: " + e.Message);
            }
            return Pictures[at];
        }

        private static Texture2D Make(SprayKind kind)
        {
            if (kind == SprayKind.Soaked)
            {
                // Its lines repeat up the picture; only the few mipmaps its strips stay apart in
                var soaked = new Texture2D(SoakedSnow.Width, SoakedSnow.Height, TextureFormat.RGBA32, SheetMips, false)
                {
                    name = "SoakedSnow", wrapModeU = TextureWrapMode.Clamp, wrapModeV = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 8
                };
                soaked.SetPixelData(SoakedSnow.Build(), 0);
                soaked.Apply(true, true);
                return soaked;
            }

            bool coat = kind == SprayKind.Coat;
            byte[] rgba = coat ? SprayPaint.Build() : SprayBoards.Build(kind == SprayKind.Park ? TrickParkArt.LineColours : SprayBoards.BoxColours);
            int width = coat ? SprayPaint.Width : SprayBoards.Size, height = coat ? SprayPaint.Height : SprayBoards.Size;
            var picture = coat
                ? new Texture2D(width, height, TextureFormat.RGBA32, true, false)
                : new Texture2D(width, height, TextureFormat.RGBA32, SheetMips, false);
            picture.name = "Sprayed" + kind;
            picture.wrapModeU = coat ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            picture.wrapModeV = TextureWrapMode.Clamp;
            picture.filterMode = FilterMode.Trilinear;
            // Decks are seen flat from behind a rider: without this the passes blur into one
            picture.anisoLevel = 4;
            picture.SetPixelData(rgba, 0);
            picture.Apply(true, true);
            return picture;
        }
    }
}

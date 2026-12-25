using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Art;
using Shredsquatch.Procedural;

namespace Shredsquatch.Rendering
{
    /// <summary>
    /// Ice that is seen through: the lit material the rest of the ice wears, blended over what is behind it through the shader's own
    /// blend properties and no keyword (as SnowTrackSystem's), so that a WebGL build cannot have stripped the variant. It takes the sun, the tunnel's
    /// light, the headlamp and the fog as opaque ice does. Drawn after the tracks and before mist, trails and dust, with its back faces
    /// culled; nothing sorts the faces of one mesh (ClearIceArt.Finish does that beforehand). Should the blending fail to
    /// work it is solid blue ice.
    /// </summary>
    public static class ClearIceMaterial
    {
        /// <summary>After the tracks in the snow (2990), before the wisps of mist (2994).</summary>
        public const int GlassQueue = 2992, MarkQueue = 2991;

        /// <summary>How dark the ring is where an icicle comes down.</summary>
        public const float MarkAlpha = 0.6f;

        private static readonly Dictionary<string, Material> Made = new Dictionary<string, Material>();

        // With domain reload off in the editor, statics outlive the objects they point at
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Made.Clear();

        /// <summary>The formations' glass. template: a lit material whose shader is known to be in the build, or null.</summary>
        public static Material Glass(Material template) => Of(ClearIceArt.NewGlass(), ClearIceArt.Alpha, GlassQueue, template);

        /// <summary>The ring on the bed under an icicle that is coming down.</summary>
        public static Material Mark(Material template) => Of(IcicleArt.Mark().Parts[0], MarkAlpha, MarkQueue, template);

        private static Material Of(ArtPart part, float alpha, int queue, Material template)
        {
            if (Made.TryGetValue(part.Name, out Material material) && material != null) return material;

            material = ProceduralRig.CreateMaterial(template, new Color(part.Color.R, part.Color.G, part.Color.B, alpha));
            material.name = part.Name;
            if (!part.Emission.IsBlack) ProceduralRig.SetEmission(material, new Color(part.Emission.R, part.Emission.G, part.Emission.B));
            else material.DisableKeyword("_EMISSION");
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", part.Smoothness);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
            if (material.HasProperty("_Surface")) material.SetFloat("_Surface", 1f);
            if (material.HasProperty("_SrcBlend")) material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (material.HasProperty("_DstBlend")) material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            if (material.HasProperty("_SrcBlendAlpha")) material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            if (material.HasProperty("_DstBlendAlpha")) material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            if (material.HasProperty("_ZWrite")) material.SetFloat("_ZWrite", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = queue;
            Made[part.Name] = material;
            return material;
        }
    }
}

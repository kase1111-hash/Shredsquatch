// The snow on the ground: URP Lit's own lighting with a pattern laid over it by world position, since
// the mesh's UVs carry the ground tint's palette (GroundTint). Grain and glinting crystals near the
// rider, wind ripples and soft patches further off, and on groomed runs the comb's lines and the tracks of
// everybody who came down before (OldTracks).
//
// Everything but the albedo and the normal is Lit's: the vertex stage, the shadows, the ambient light,
// the reflections, the headlamp and the fog, from the same includes and with the same keywords. The ski
// tracks are drawn over the snow with Lit itself, so any other light would show round every one of them.
//
// The glacier's ice is the same with _ClearCoatMask at 1 (Lit's own value, which does nothing without its
// keyword): pale cracks between plates, and the material's glow, brighter and darker with the pattern.
//
// _SnowPattern is set for all snow at once (TerrainGenerator.Snow.cs): how strong the grain, the lean,
// the comb's lines and the glints are. It starts at 0, where this is Lit's plain snow. It is not a
// property and LitInput's block of properties is taken whole: that keeps the SRP batcher going.
Shader "Shredsquatch/Snow Ground"
{
    Properties
    {
        [MainTexture] _BaseMap("Palette", 2D) = "white" {}
        [MainColor] _BaseColor("Color", Color) = (0.95, 0.97, 1, 1)
        _Smoothness("Smoothness", Range(0.0, 1.0)) = 0.3
        _Metallic("Metallic", Range(0.0, 1.0)) = 0.0
        [NoScaleOffset] _SnowGrain("Grain (SnowTile.Grain)", 2D) = "linearGrey" {}
        [NoScaleOffset] _SnowWind("Wind (SnowTile.Wind)", 2D) = "linearGrey" {}
        [NoScaleOffset] _SnowTracks("Old tracks (OldTracks)", 2D) = "linearGrey" {}

        // The rest of Lit's block, at Lit's own values, so that a material copied from this one is whole
        [HideInInspector] _Cutoff("Alpha Cutoff", Range(0.0, 1.0)) = 0.5
        [HideInInspector] _SpecColor("Specular", Color) = (0.2, 0.2, 0.2)
        [HideInInspector] _EmissionColor("Emission", Color) = (0, 0, 0)
        [HideInInspector] _BumpScale("Scale", Float) = 1.0
        [HideInInspector] _Parallax("Parallax", Float) = 0.005
        [HideInInspector] _OcclusionStrength("Occlusion", Float) = 1.0
        [HideInInspector] _ClearCoatMask("Clear Coat", Float) = 0.0
        [HideInInspector] _ClearCoatSmoothness("Clear Coat Smoothness", Float) = 0.0
        [HideInInspector] _DetailAlbedoMapScale("Detail Albedo", Float) = 1.0
        [HideInInspector] _DetailNormalMapScale("Detail Normal", Float) = 1.0
        [HideInInspector] _Surface("Surface", Float) = 0.0
        [HideInInspector] _MainTex("BaseMap", 2D) = "white" {}
        [HideInInspector] _Color("Base Color", Color) = (0.95, 0.97, 1, 1)
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "UniversalMaterialType" = "Lit"
            "IgnoreProjector" = "True"
            "Queue" = "Geometry"
        }
        LOD 300

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex LitPassVertex
            #pragma fragment SnowPassFragment

            // Lit's own keywords, those the game's quality levels can switch on
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH

            // The scene's fog is always the squared exponential one: named here, it costs no variant
            #define FOG_EXP2 1

            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"

            TEXTURE2D(_SnowGrain);      SAMPLER(sampler_SnowGrain);
            TEXTURE2D(_SnowWind);       SAMPLER(sampler_SnowWind);
            TEXTURE2D(_SnowTracks);     SAMPLER(sampler_SnowTracks);

            // x: how much lighter and darker the grain is, y: how far the surface leans,
            // z: the comb's lines, w: the glints. Set for every material at once.
            half4 _SnowPattern;

            // The old tracks. x: how much darker the cut snow is, y: how far a groove's walls lean.
            half4 _SnowTracksPattern;

            half4 SnowPassFragment(Varyings input) : SV_Target0
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                SurfaceData surface;
                InitializeStandardLitSurfaceData(input.uv, surface);

                InputData data;
                InitializeInputData(input, surface.normalTS, data);

                // Kept in full precision until the texture is read: z runs to thousands of metres, and
                // half of that has no centimetres left. All three tiles come round exactly when the world is
                // shifted under the rider (SnowTileTests, OldTracksTests).
                float2 at = input.positionWS.xz;
                half4 grain = half4(SAMPLE_TEXTURE2D(_SnowGrain, sampler_SnowGrain, at * 0.5));
                half4 wind = half4(SAMPLE_TEXTURE2D(_SnowWind, sampler_SnowWind, float2(2.0 * at.x + at.y, 2.0 * at.y - at.x) * 0.03125));

                // 128 of 255 is no change
                half3 fine = grain.rgb * 2.0 - 1.00392;
                half3 broad = wind.rgb * 2.0 - 1.00392;

                // An upright face, the side of a drift or a bank, would only stretch the pattern
                half lies = saturate(data.normalWS.y * 3.0 - 1.2);

                // On a groomed run the palette's U drops below the snow's own texel, which looks the same
                // (GroundTint.Combed). Meshes with no UVs have a V of 0, which the ground never has.
                half combed = saturate(1.0 - input.uv.x * 16.0) * step(0.1, input.uv.y);

                // The comb leaves a ridge every 20 cm down the hill. They fade out before a ridge is
                // two pixels wide, where they would crawl.
                float stripe = at.x * 5.0;
                half ridge = half(abs(frac(stripe) * 2.0 - 1.0) * 2.0 - 1.0);
                half width = half(fwidth(stripe));
                half comb = combed * saturate(1.5 - width * 3.6) * saturate(wind.r * 2.4 - 0.45);
                half side = (frac(stripe) < 0.5 ? -1.0 : 1.0) * saturate(3.0 - 3.0 * abs(ridge));

                // Old tracks, on groomed runs alone, snowed in here and there: the wind's patches again, so no two
                // copies of the picture look alike. It lies as straight as the runs do (OldTracks has its size).
                half2 tracks = half2(SAMPLE_TEXTURE2D(_SnowTracks, sampler_SnowTracks, at * float2(0.03125, 0.0078125)).rg) * 2.0 - 1.00392;
                tracks *= lies * combed * clamp(wind.r * 3.2 - 1.0, 0.25, 1.0);

                half level = fine.x + broad.x * 0.8;
                half2 lean = fine.yz + broad.yz * (1.0 - 0.75 * combed);

                surface.albedo *= 1.0 + lies * (_SnowPattern.x * level + _SnowPattern.z * 0.5 * comb * ridge)
                    + _SnowTracksPattern.x * tracks.x * half3(1.25, 1.0, 0.65);     // bluer in the cuts, as the live tracks are

                // The odd crystal, on and off as the eye moves past it. Only snow has them, not bare earth.
                half blink = frac(grain.a * 9.0 + dot(data.viewDirectionWS.xz, half2(7.0, 11.0)));
                half glint = saturate(grain.a * 3.0 - 1.0) * saturate(blink * 4.0 - 2.6);
                surface.albedo += _SnowPattern.w * glint * lies * saturate(1.4 - input.uv.x * 6.0);

                // Ice: at night there is only its glow, so the pattern has to show in that too
                half crack = _ClearCoatMask * wind.a * lies;
                surface.albedo = lerp(surface.albedo, half3(0.95, 0.98, 1.0), 0.6 * crack);
                surface.emission = _ClearCoatMask * _EmissionColor.rgb * (1.0 + 2.0 * crack + 4.0 * _SnowPattern.x * lies * level);

                data.normalWS = normalize(data.normalWS + lies * half3(
                    _SnowPattern.y * lean.x + _SnowPattern.z * comb * side, 0.0, _SnowPattern.y * lean.y)
                    + half3(_SnowTracksPattern.y * tracks.y, 0.0, 0.0));

                half4 color = UniversalFragmentPBR(data, surface);
                color.rgb = MixFog(color.rgb, data.fogCoord);
                return half4(color.rgb, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment

            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}

// The see-through rider, and the light over it: a pale edge round a deep, clear blue, unlit, fogged
// like the slope but never all the way.
// Drawn three times over with three materials of this one shader (GhostRider): its depth alone, so
// the far arm never shows through the chest; its colours; and, where something stands in front of it,
// one faint flat tone. The passes differ by render state and numbers only: one variant.
Shader "Shredsquatch/Ghost Rider"
{
    Properties
    {
        // The middle of the body, and how solid it is; the edge the same
        _BaseColor("Color", Color) = (0.09, 0.27, 0.84, 0.7)
        _RimColor("Edge", Color) = (0.37, 0.85, 1, 0.95)
        // The faint tone (rgb, and in alpha how solid) of what stands behind something
        _HiddenColor("Hidden", Color) = (0.24, 0.55, 0.96, 0.28)
        _RimPower("Edge falloff", Float) = 1.5
        _TopLight("Light from above", Range(0, 1)) = 0.3
        // The middle grows this much more solid by FarDistance, where the figure is small
        _FarSolid("More solid far off", Range(0, 1)) = 0.2
        _FarDistance("Far off (m)", Float) = 30
        // The haze takes no more of it than it would where this is the fog factor: a little under half,
        // so that it is still to be seen far down the slope. Nearer than that it is hazed as the slope is
        _MostFog("Most fog factor", Float) = 0.93
        _Solid("Solid", Range(0, 1)) = 1

        [ToggleUI] _Flat("Flat (hidden)", Float) = 0
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest("Depth test", Float) = 4
        [ToggleUI] _ZWrite("Depth write", Float) = 0
        _ColorMask("Colour mask", Float) = 15
        [Enum(UnityEngine.Rendering.CompareFunction)] _StencilComp("Stencil test", Float) = 8
        [Enum(UnityEngine.Rendering.StencilOp)] _StencilPass("Stencil pass", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "ForwardUnlit"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZTest [_ZTest]
            ZWrite [_ZWrite]
            ColorMask [_ColorMask]
            Cull Back

            // The hidden tone lies once where an arm is in front of the body, not twice
            Stencil
            {
                Ref 128
                ReadMask 128
                WriteMask 128
                Comp [_StencilComp]
                Pass [_StencilPass]
            }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            // The scene's fog is always the squared exponential one: named here, it costs no variant
            #define FOG_EXP2 1

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 viewWS : TEXCOORD1;
                float fogFactor : TEXCOORD2;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _RimColor;
                half4 _HiddenColor;
                float _RimPower;
                half _TopLight;
                half _FarSolid;
                float _FarDistance;
                float _MostFog;
                half _Solid;
                half _Flat;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = posInputs.positionCS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.viewWS = GetWorldSpaceViewDir(posInputs.positionWS);
                output.fogFactor = min(ComputeFogFactor(posInputs.positionCS.z), _MostFog);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 normal = normalize(input.normalWS);
                float away = length(input.viewWS);
                float facing = saturate(dot(normal, input.viewWS / max(away, 0.0001)));

                half edge = pow(1.0 - facing, _RimPower);
                half pale = saturate(edge * 1.1 + _TopLight * saturate(normal.y));
                half core = saturate(_BaseColor.a + _FarSolid * saturate(away / _FarDistance));

                half4 color;
                color.rgb = lerp(_BaseColor.rgb, _RimColor.rgb, pale);
                color.a = lerp(core, _RimColor.a, edge);

                color = lerp(color, _HiddenColor, _Flat);
                color.rgb = MixFog(color.rgb, input.fogFactor);
                color.a *= _Solid;
                return color;
            }
            ENDHLSL
        }
    }
}

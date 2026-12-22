// What the board trails and the snow dust are drawn with: one small picture (SoftAtlas) times the
// mesh's own colours, unlit and see-through. A point's colour is linear light and is not yet
// multiplied by its alpha; the third of its texture coordinates is the share of it that adds its
// light to what is behind (1) instead of covering it (0), so fire can cover sunlit snow and glow
// at night in one draw. Fades out from two metres to one in front of the lens, where a puff would
// fill the picture. One variant: the scene's fog is always the squared exponential one, and it is
// worked out here by hand. Nothing here moves by itself, so a pause holds it still.
Shader "Shredsquatch/Soft Trail"
{
    Properties
    {
        [NoScaleOffset] _MainTex("Shapes", 2D) = "white" {}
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

            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 color : COLOR;
                float3 uv : TEXCOORD0;      // z: the share that adds
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                half2 addClear : TEXCOORD1; // the share that adds; how much of it the fog leaves
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);

                // Metres in front of the lens
                float depth = output.positionCS.w;
                float thick = unity_FogParams.x * depth;
                output.addClear = half2(input.uv.z, saturate(exp2(-thick * thick)));
                output.color = half4(input.color.rgb, input.color.a * saturate(depth - 1.0));
                output.uv = input.uv.xy;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half4 shape = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                half3 color = input.color.rgb * shape.rgb;
                half alpha = input.color.a * shape.a;
                half add = input.addClear.x;
                half clear = input.addClear.y;

                // What covers turns into fog with distance; what adds only gets weaker
                half3 covers = lerp(half3(unity_FogColor.rgb), color, clear);
                half3 light = lerp(covers, color * clear, add);
                return half4(light * alpha, alpha * (1.0h - add));
            }
            ENDHLSL
        }
    }
}

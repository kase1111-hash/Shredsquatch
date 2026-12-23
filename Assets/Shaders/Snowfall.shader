// The falling snow: one mesh of flakes that never changes, drawn round the view (Rendering/Snowfall
// sets the numbers, once a frame; SnowfallRules says what they mean and does the same sums in C#).
// Each point of the mesh knows its flake's place in a box of air (0-1 along each side), which corner of
// it it is, which picture it wears and which of the three kinds it is, and four dice of its own.
//
// The box repeats, so a flake leaving on one side comes in on the other, and it is always bigger than
// what can be seen: a flake is faded by its depth in the picture, never by its distance, and that is
// what keeps the edges of a wide screen as full as the middle. The eye is handed over rather than taken
// from the camera that is drawing, so another camera cannot pull the snow to itself.
//
// Unlit and see-through, like the snow dust. One variant: the scene's fog is always the squared
// exponential one, and it is worked out here by hand.
Shader "Shredsquatch/Snowfall"
{
    Properties
    {
        [NoScaleOffset] _MainTex("Flakes", 2D) = "black" {}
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

            // For each kind of flake: clump, star, pellet
            float4 _SnowBox[3];     // the box's three sides, m; how many times a flake sways in a round of the clock
            float4 _SnowOffset[3];  // from the eye to the box's middle, m; how far a flake sways, m
            float4 _SnowPhase[3];   // how far round the box they have come, 0-1; 1 if they turn as they fall
            float4 _SnowKind[3];    // how deep they are drawn, m; the smallest and largest across, m; strength
            float4 _SnowMove[3];    // past the eye, m in one opening of the lens; the longest streak, in sizes
            float4 _SnowShow[3];    // how many of them are falling, 0-1; the tallest in the picture, share

            float4 _SnowEye;        // where the eye is; the clock, 0-1
            float4 _SnowRight;      // its right; the tangent of half the view's height
            float4 _SnowUp;
            float4 _SnowForward;
            float4 _SnowLit;        // the light on a flake
            float4 _SnowShade;      // and on its underside
            float4 _SnowLamp;       // where the headlamp points; how bright, 0 when it is off

            struct Attributes
            {
                float3 seed : POSITION;
                float4 which : COLOR;       // corner, picture, kind (bytes)
                float4 dice : TEXCOORD0;    // size, phase, turn, rank
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 lit : TEXCOORD1;        // and the flake's strength
                half4 shade : TEXCOORD2;      // and what the fog leaves of it
                float2 uv : TEXCOORD0;
            };

            static const float Circle = 6.2831853;

            Varyings vert(Attributes input)
            {
                Varyings output;
                int kind = (int)(input.which.w * 255.0 + 0.5);
                float4 box = _SnowBox[kind];
                float4 offset = _SnowOffset[kind];
                float4 phase = _SnowPhase[kind];
                float4 looks = _SnowKind[kind];
                float4 move = _SnowMove[kind];
                float4 show = _SnowShow[kind];
                float clock = _SnowEye.w;

                // Where it is from the eye
                float3 at = offset.xyz + (frac(input.seed + phase.xyz) - 0.5) * box.xyz;
                at.x += sin(Circle * (box.w * clock + input.dice.y)) * offset.w;
                at.z += sin(Circle * (box.w * clock + input.dice.z)) * offset.w;

                // And in the picture
                float depth = dot(at, _SnowForward.xyz);
                float2 view = float2(dot(at, _SnowRight.xyz), dot(at, _SnowUp.xyz));
                float deep = 1.0 - smoothstep(0.65 * looks.x, looks.x, depth);
                float lens = saturate((depth - 0.6) / 0.9);
                float shown = saturate((show.x * 1.05 - input.dice.w) / 0.05);
                float strength = looks.w * deep * lens * shown;

                // Never under so many pixels, which costs it strength, nor over its share of the picture
                float tall = 2.0 * max(depth, 0.1) * _SnowRight.w;
                float size = lerp(looks.y, looks.z, input.dice.x);
                float drawn = max(size, 1.6 / _ScaledScreenParams.y * tall);
                strength *= (size / drawn) * (size / drawn);
                drawn = min(drawn, show.y * tall);

                // A star turns in the picture, and tumbles: one way across it narrows and widens
                float2 side = input.which.xy * 2.0 - 1.0;
                float2 corner = side;
                float turns = floor(input.dice.z * 8.99) - 4.0;
                float angle = Circle * (input.dice.y + turns * clock) * phase.w;
                float tumbles = floor(input.dice.x * 9.0) + 8.0;
                float narrow = max(0.35, abs(cos(Circle * 0.5 * (tumbles * clock + input.dice.z))));
                corner.x *= lerp(1.0, narrow, phase.w);
                float s = sin(angle);
                float c = cos(angle);
                corner = float2(corner.x * c - corner.y * s, corner.x * s + corner.y * c) * 0.5 * drawn;

                // Drawn out along the way it goes past, and thinner for it
                float2 streak = float2(dot(move.xyz, _SnowRight.xyz), dot(move.xyz, _SnowUp.xyz))
                    - view / max(depth, 0.1) * dot(move.xyz, _SnowForward.xyz);
                float smear = length(streak);
                float2 along = streak / max(smear, 0.00001);
                float longer = min(smear / drawn, move.w - 1.0);
                corner = (corner + along * dot(corner, along) * longer) / sqrt(1.0 + 0.7 * longer);

                float3 world = _SnowEye.xyz + at + _SnowRight.xyz * corner.x + _SnowUp.xyz * corner.y;
                output.positionCS = TransformWorldToHClip(world);

                // Nothing to see of it: all four corners in one place outside the picture
                if (strength < 0.004) output.positionCS = float4(2.0, 2.0, 2.0, 1.0);

                // The headlamp's beam
                float away = length(at);
                float beam = smoothstep(0.927, 0.985, dot(at, _SnowLamp.xyz) / max(away, 0.1));
                float glow = _SnowLamp.w * beam * (1.0 - smoothstep(4.0, 14.0, away));
                float3 lamp = float3(1.0, 0.96, 0.86) * glow;

                float thick = unity_FogParams.x * depth;
                output.lit = half4(_SnowLit.rgb + lamp, strength);
                output.shade = half4(_SnowShade.rgb + lamp * 0.5, saturate(exp2(-thick * thick)));

                // The picture's cell, inside its gutter
                float cell = floor(input.which.z * 255.0 + 0.5);
                float2 place = float2(fmod(cell, 4.0), floor(cell / 4.0));
                output.uv = (place + 0.5 + side * 0.4375) / 4.0;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half4 shape = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                half3 color = lerp(input.shade.rgb, input.lit.rgb, shape.r);
                color = lerp(half3(unity_FogColor.rgb), color, input.shade.a);
                half alpha = input.lit.a * shape.a;
                return half4(color * alpha, alpha);
            }
            ENDHLSL
        }
    }
}

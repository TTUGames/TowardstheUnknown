// The thrusts of Estoc and Impale (AttackPierceBuild): a mesh particle whose uv.x runs along the thrust (0 at its tail, 1 at its
// tip) or across a ring, uv.y around it. The age of the particle drives it: the head draws it from the tail to the tip during
// _Travel of its life, then the noise eats it from the tail after _Hold. Premultiplied: _Darken keeps it readable on the snow.
// Vertex streams: position, normal, color, uv, age percent, stable random x
Shader "Towards the Unknown/VFX/Pierce"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (2, 2, 4, 1)
        [HDR] _CoreColor ("Core color", Color) = (4, 4, 5, 1)
        _Core ("Core width", Range(0, 1)) = 0.4
        _Rim ("Rim instead of core", Range(0, 1)) = 0
        _NoiseTex ("Noise", 2D) = "white" {}
        _Tiling ("Noise tiling: along, around", Vector) = (0.6, 2, 0, 0)
        _Scroll ("Noise scroll along, per life", Float) = 1.5
        _Noise ("Noise amount", Range(0, 1)) = 0.6
        _Travel ("Share of the life the head takes to the tip", Range(0.01, 1)) = 0.2
        _Hold ("Share of the life before it erodes", Range(0, 0.95)) = 0.3
        _Tail ("Fade at the tail", Range(0.001, 1)) = 0.3
        _Tip ("Fade at the tip", Range(0.001, 1)) = 0.05
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("Depth test: Always shows through the bodies it pierces", Float) = 4
        _Darken ("Darken what is behind", Range(0, 1)) = 0.4
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Pierce"
            Tags { "LightMode" = "UniversalForward" }

            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest [_ZTest]
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_NoiseTex);
            SAMPLER(sampler_NoiseTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _NoiseTex_ST;
                half4 _Color;
                half4 _CoreColor;
                float4 _Tiling;
                half _Core;
                half _Rim;
                half _Scroll;
                half _Noise;
                half _Travel;
                half _Hold;
                half _Tail;
                half _Tip;
                half _Darken;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                // uv, age percent, stable random
                float4 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float4 uv : TEXCOORD0;
                half facing : TEXCOORD1;
                half fog : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(positionWS);
                output.color = input.color;
                output.uv = input.uv;
                output.facing = abs(dot(SafeNormalize(TransformObjectToWorldNormal(input.normalOS)), GetWorldSpaceNormalizeViewDir(positionWS)));
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half along = saturate(input.uv.x), age = saturate(input.uv.z);
                // The head runs to the tip, hottest where it is
                half head = age / _Travel * 1.15;
                half drawn = smoothstep(head, head - 0.12, along);
                half front = drawn * smoothstep(head - 0.4, head, along);
                // Then the noise eats it from the tail
                float2 uv = float2(along * _Tiling.x - age * _Scroll, input.uv.y * _Tiling.y) + input.uv.w * 7.31;
                half noise = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, uv).r;
                half gone = saturate((age - _Hold) / (1 - _Hold));
                half left = smoothstep(0, 0.25, noise * 0.6 + along * 0.4 + 0.25 - gone * 1.5);

                half facing = lerp(input.facing, 1 - input.facing, _Rim);
                half shape = smoothstep(0, 0.7, facing) * smoothstep(0, _Tail, along) * smoothstep(0, _Tip, 1 - along);
                half core = smoothstep(1 - _Core, 1, facing) * shape;
                half body = shape * lerp(1, noise * 1.6, _Noise);

                half fade = drawn * left * input.color.a;
                half3 color = _Color.rgb * input.color.rgb * body + _CoreColor.rgb * (core * (1 - 0.5 * gone) + front * shape * 0.6);
                half alpha = saturate(body + core) * _Darken * fade;
                color = MixFogColor(color * fade, half3(0, 0, 0), input.fog);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}

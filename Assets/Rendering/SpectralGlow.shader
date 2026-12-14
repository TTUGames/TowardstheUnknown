// Spectral creature: a plain lit surface whose silhouette glows (a Fresnel rim, the whole surface with a rim power of 0), in
// a color and an intensity in exposure stops, with a slow pulse (Glow.hlsl)
// Used by the enemies' glow materials (Art/VFX/GlowEffect/BlueGlow), variants of EnemyGlow.mat
Shader "Towards the Unknown/Spectral Glow"
{
    Properties
    {
        [Header(Surface)]
        [MainColor] _BaseColor ("Albedo", Color) = (0.5, 0.5, 0.5, 1)
        _Metallic ("Metallic", Range(0, 1)) = 0
        _Smoothness ("Smoothness", Range(0, 1)) = 0.5

        [Header(Glow)]
        _GlowColor ("Glow Color", Color) = (0.91, 0.165, 0.396, 1)
        _GlowIntensity ("Glow Intensity, in stops", Range(-4, 8)) = 1.5
        _RimPower ("Rim Power, 0 lights the whole surface", Range(0, 8)) = 1
        _GlowMultiplier ("Glow Multiplier, set at runtime", Float) = 1

        [Header(Pulse)]
        _PulseAmount ("Pulse Amount", Range(0, 1)) = 0.5
        _PulseSpeed ("Pulse Speed", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Glow.hlsl"
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex GlowVert
            #pragma fragment GlowFrag
            #include_with_pragmas "LitKeywords.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "LitFragment.hlsl"
            #include "Glow.hlsl"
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
            #pragma vertex ShadowVert
            #pragma fragment DepthFrag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing
            #include "DepthPasses.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing
            #include "DepthPasses.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On

            HLSLPROGRAM
            #pragma vertex DepthNormalsVert
            #pragma fragment DepthNormalsFrag
            #pragma multi_compile_instancing
            #include "DepthPasses.hlsl"
            ENDHLSL
        }
    }
}

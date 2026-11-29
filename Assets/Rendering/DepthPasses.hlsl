// The shadow caster, depth and depth normals passes of the lit shaders (Character Glow, Spectral Glow, Magic Crystal, Nature
// Lit, Snow Lit, Relic Orb...): each pass includes this file and picks its functions. A shader whose vertices move defines,
// before the include: DEPTH_PASSES_POSITION_OS(input), the vertex's object position once moved (Relic Orb), or
// DEPTH_PASSES_MOVE_WS(positionWS, input), its world position once moved (the wind), with DEPTH_PASSES_COLOR for the
// vertex color in input.color
#ifndef DEPTH_PASSES_INCLUDED
#define DEPTH_PASSES_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

float3 _LightDirection;
float3 _LightPosition;

struct DepthAttributes
{
    float4 positionOS : POSITION;
    float3 normalOS : NORMAL;
    #if defined(DEPTH_PASSES_COLOR)
        half4 color : COLOR;
    #endif
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct DepthNormalsVaryings
{
    float4 positionCS : SV_POSITION;
    float3 normalWS : TEXCOORD0;
};

#if !defined(DEPTH_PASSES_POSITION_OS)
    #define DEPTH_PASSES_POSITION_OS(input) input.positionOS.xyz
#endif

float3 DepthPositionWS(DepthAttributes input)
{
    float3 positionWS = TransformObjectToWorld(DEPTH_PASSES_POSITION_OS(input));
    #if defined(DEPTH_PASSES_MOVE_WS)
        positionWS = DEPTH_PASSES_MOVE_WS(positionWS, input);
    #endif
    return positionWS;
}

float4 DepthPositionCS(DepthAttributes input)
{
    #if defined(DEPTH_PASSES_MOVE_WS)
        return TransformWorldToHClip(DepthPositionWS(input));
    #else
        return TransformObjectToHClip(DEPTH_PASSES_POSITION_OS(input));
    #endif
}

float4 ShadowVert(DepthAttributes input) : SV_POSITION
{
    UNITY_SETUP_INSTANCE_ID(input);
    float3 positionWS = DepthPositionWS(input);
    float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
    #if _CASTING_PUNCTUAL_LIGHT_SHADOW
        float3 lightDirection = normalize(_LightPosition - positionWS);
    #else
        float3 lightDirection = _LightDirection;
    #endif
    float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirection));
    #if UNITY_REVERSED_Z
        positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
    #else
        positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
    #endif
    return positionCS;
}

float4 DepthVert(DepthAttributes input) : SV_POSITION
{
    UNITY_SETUP_INSTANCE_ID(input);
    return DepthPositionCS(input);
}

half4 DepthFrag() : SV_Target { return 0; }

DepthNormalsVaryings DepthNormalsVert(DepthAttributes input)
{
    UNITY_SETUP_INSTANCE_ID(input);
    DepthNormalsVaryings output;
    output.positionCS = DepthPositionCS(input);
    output.normalWS = TransformObjectToWorldNormal(input.normalOS);
    return output;
}

half4 DepthNormalsFrag(DepthNormalsVaryings input) : SV_Target
{
    return half4(NormalizeNormalPerPixel(input.normalWS), 0);
}

#endif

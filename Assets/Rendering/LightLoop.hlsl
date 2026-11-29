// Runs a statement for each additional light reaching a point, lightIndex naming the light: in Forward+ the additional
// directional lights first, out of the clusters, then those of the pixel's clusters (pixelUV, its screen position), as URP's
// Lit does. Include after Lighting.hlsl, and call it on one line, under _ADDITIONAL_LIGHTS
#ifndef LIGHT_LOOP_INCLUDED
#define LIGHT_LOOP_INCLUDED

#if USE_CLUSTER_LIGHT_LOOP
    #define ADDITIONAL_DIRECTIONAL_LIGHTS(statement) \
        for (uint lightIndex = 0; lightIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); lightIndex++) { statement; }
#else
    #define ADDITIONAL_DIRECTIONAL_LIGHTS(statement)
#endif

#define FOR_EACH_ADDITIONAL_LIGHT(pointWS, pixelUV, statement) \
    { \
        InputData inputData = (InputData)0; \
        inputData.positionWS = pointWS; \
        inputData.normalizedScreenSpaceUV = pixelUV; \
        uint count = GetAdditionalLightsCount(); \
        ADDITIONAL_DIRECTIONAL_LIGHTS(statement) \
        LIGHT_LOOP_BEGIN(count) \
            statement; \
        LIGHT_LOOP_END \
    }

#endif

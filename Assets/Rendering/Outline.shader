// Used by OutlineFeature: pass 0 draws the outlined renderers in the mask, pass 1 draws the outline around the mask,
// pass 2 draws a hit entity's renderers in a flat color over themselves (hit flash), pass 3 draws the silhouetted
// entities through everything in their color, pass 4 erases them where they are seen, pass 5 lays what is left, their
// color where they are hidden, over the camera color
Shader "Hidden/Outline"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        // The passes drawing the entities' meshes
        float4 vert(float4 positionOS : POSITION) : SV_POSITION
        {
            return TransformObjectToHClip(positionOS.xyz);
        }
        ENDHLSL

        Pass
        {
            Name "Mask"

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            half frag() : SV_Target
            {
                return 1;
            }
            ENDHLSL
        }

        Pass
        {
            Name "Outline"
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            #define DIRECTIONS 16

            half4 _OutlineColor;
            float2 _OutlineStep; // outline width in UV

            half Mask(float2 uv)
            {
                return SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv).r;
            }

            // Covered when a point of the mask lies within the outline width: samples two rings around the pixel
            half4 frag(Varyings input) : SV_Target
            {
                float2 uv = input.texcoord;
                half coverage = 0;
                [unroll]
                for (int i = 0; i < DIRECTIONS; i++)
                {
                    float angle = i * (TWO_PI / DIRECTIONS);
                    float2 offset = float2(cos(angle), sin(angle)) * _OutlineStep;
                    coverage = max(coverage, max(Mask(uv + offset), Mask(uv + offset * 0.5)));
                }
                return half4(_OutlineColor.rgb, _OutlineColor.a * coverage * (1 - Mask(uv)));
            }
            ENDHLSL
        }

        Pass
        {
            Name "Flash"
            // Over the entity's own surface only: hidden where something stands in front of it
            ZTest LEqual
            Cull Back
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            half4 _FlashColor;
            half _FlashAmount;

            half4 frag() : SV_Target
            {
                return half4(_FlashColor.rgb, _FlashColor.a * _FlashAmount);
            }
            ENDHLSL
        }

        Pass
        {
            Name "SilhouetteAll"

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            half4 _SilhouetteColor;

            half4 frag() : SV_Target
            {
                return _SilhouetteColor;
            }
            ENDHLSL
        }

        Pass
        {
            Name "SilhouetteSeen"
            // Where nothing stands in front, the entity's own pixels, the color drawn by SilhouetteAll is erased: the parts
            // of an entity hidden behind itself don't count
            ZTest LEqual
            Blend Zero Zero

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            half4 frag() : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "Silhouette"
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            // The entities' color where they are drawn but not seen
            half4 frag(Varyings input) : SV_Target
            {
                return SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, input.texcoord);
            }
            ENDHLSL
        }
    }
}

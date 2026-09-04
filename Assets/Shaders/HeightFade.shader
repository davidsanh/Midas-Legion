Shader "Custom/Height Fade"
{
    Properties
    {
        _FadeColor ("Fade Color", Color) = (1, 0, 0, 1)

        _FadeStartY ("Fade Start Y", Float) = -5

        _FadeEndY ("Fade End Y", Float) = -20

        _FadeCurve ("Fade Curve", Range(0.1, 5.0)) = 1

        _FadeStrength ("Fade Strength", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Name "Height Fade"

            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM

            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            // ====================================================
            // PROPERTIES
            // ====================================================

            float4 _FadeColor;

            float _FadeStartY;
            float _FadeEndY;

            float _FadeCurve;

            float _FadeStrength;

            // ====================================================
            // FRAGMENT
            // ====================================================

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.texcoord;

                // ------------------------------------------------
                // SCENE COLOR
                // ------------------------------------------------

                half4 sceneColor =
                    SAMPLE_TEXTURE2D_X(
                        _BlitTexture,
                        sampler_LinearClamp,
                        uv
                    );

                // ------------------------------------------------
                // SCENE DEPTH
                // ------------------------------------------------

                float depth =
                    SampleSceneDepth(uv);

                // ------------------------------------------------
                // WORLD POSITION
                // ------------------------------------------------

                float3 worldPosition =
                    ComputeWorldSpacePosition(
                        uv,
                        depth,
                        UNITY_MATRIX_I_VP
                    );

                // ------------------------------------------------
                // WORLD Y
                // ------------------------------------------------

                float worldY =
                    worldPosition.y;

                // ------------------------------------------------
                // BELOW Y = 0 MASK
                // ------------------------------------------------
                //
                // Above or equal to Y = 0:
                //     Fade = 0
                //
                // Below Y = 0:
                //     Fade can be applied normally.
                //
                // ------------------------------------------------

                float belowZero =
                    step(worldY, 0.0);

                // ------------------------------------------------
                // NORMALIZED HEIGHT
                // ------------------------------------------------
                //
                // Start = 0
                // End   = 1
                //
                // Example:
                //
                // Y = -5      → 0
                // Y = -12.5   → 0.5
                // Y = -20     → 1
                //
                // ------------------------------------------------

                float fade =
                    saturate(
                        (_FadeStartY - worldY) /
                        (_FadeStartY - _FadeEndY)
                    );

                // ------------------------------------------------
                // FADE CURVE
                // ------------------------------------------------

                fade =
                    pow(
                        fade,
                        _FadeCurve
                    );

                // ------------------------------------------------
                // STRENGTH
                // ------------------------------------------------

                fade *= _FadeStrength;

                // ------------------------------------------------
                // ONLY AFFECT BELOW Y = 0
                // ------------------------------------------------

                fade *= belowZero;

                // ------------------------------------------------
                // FINAL BLEND
                // ------------------------------------------------

                float3 finalColor =
                    lerp(
                        sceneColor.rgb,
                        _FadeColor.rgb,
                        fade
                    );

                return half4(
                    finalColor,
                    sceneColor.a
                );
            }

            ENDHLSL
        }
    }
}
Shader "Midas/UI Blur"
{
    Properties
    {
        _BlurRadius
            ("Blur Radius", Range(0, 10)) = 3

        _BlurDirection
            ("Blur Direction", Vector) =
            (1, 0, 0, 0)
    }

    SubShader
    {
        Tags
        {
            "RenderType"="Opaque"
            "RenderPipeline"="UniversalPipeline"
        }

        Pass
        {
            Name "UI Blur"

            ZTest Always
            ZWrite Off
            Cull Off
            Blend One Zero

            HLSLPROGRAM

            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float _BlurRadius;
            float4 _BlurDirection;

            half4 Frag(
                Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(
                    input
                );

                float2 uv =
                    input.texcoord;

                float2 direction =
                    _BlurDirection.xy *
                    _BlurRadius;

                half4 color = 0;

                color +=
                    SAMPLE_TEXTURE2D_X(
                        _BlitTexture,
                        sampler_LinearClamp,
                        uv
                    ) *
                    0.227027;

                color +=
                    SAMPLE_TEXTURE2D_X(
                        _BlitTexture,
                        sampler_LinearClamp,
                        uv +
                        direction * 1.0
                    ) *
                    0.1945946;

                color +=
                    SAMPLE_TEXTURE2D_X(
                        _BlitTexture,
                        sampler_LinearClamp,
                        uv -
                        direction * 1.0
                    ) *
                    0.1945946;

                color +=
                    SAMPLE_TEXTURE2D_X(
                        _BlitTexture,
                        sampler_LinearClamp,
                        uv +
                        direction * 2.0
                    ) *
                    0.1216216;

                color +=
                    SAMPLE_TEXTURE2D_X(
                        _BlitTexture,
                        sampler_LinearClamp,
                        uv -
                        direction * 2.0
                    ) *
                    0.1216216;

                color +=
                    SAMPLE_TEXTURE2D_X(
                        _BlitTexture,
                        sampler_LinearClamp,
                        uv +
                        direction * 3.0
                    ) *
                    0.054054;

                color +=
                    SAMPLE_TEXTURE2D_X(
                        _BlitTexture,
                        sampler_LinearClamp,
                        uv -
                        direction * 3.0
                    ) *
                    0.054054;

                color +=
                    SAMPLE_TEXTURE2D_X(
                        _BlitTexture,
                        sampler_LinearClamp,
                        uv +
                        direction * 4.0
                    ) *
                    0.016216;

                color +=
                    SAMPLE_TEXTURE2D_X(
                        _BlitTexture,
                        sampler_LinearClamp,
                        uv -
                        direction * 4.0
                    ) *
                    0.016216;

                return color;
            }

            ENDHLSL
        }
    }
}
Shader "Midas/UI Overlay Effect"
{
    Properties
    {
        _Color
            ("Tint", Color) = (1, 1, 1, 1)

        _NoiseColor
            ("Noise Color", Color) = (0.35, 0.55, 1, 1)

        _NoiseStrength
            ("Noise Strength", Range(0, 1)) = 0.015

        _DarknessStrength
            ("Darkness Strength", Range(0, 1)) = 0.45

        _NoiseScale
            ("Noise Scale", Float) = 8

        _NoiseSpeed
            ("Noise Speed", Float) = 0.15

        _OverlayAlpha
            ("Overlay Alpha", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "RenderType"="Transparent"
            "RenderPipeline"="UniversalPipeline"
        }

        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        ZTest Always
        Cull Off

        Pass
        {
            Name "UI Overlay Effect"

            HLSLPROGRAM

            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            TEXTURE2D(_MidasUIBlurTexture);

            CBUFFER_START(UnityPerMaterial)

                float4 _Color;
                float4 _NoiseColor;

                float _NoiseStrength;
                float _DarknessStrength;

                float _NoiseScale;
                float _NoiseSpeed;

                float _OverlayAlpha;

            CBUFFER_END

            Varyings vert(
                Attributes input)
            {
                Varyings output;

                output.positionHCS =
                    TransformObjectToHClip(
                        input.positionOS.xyz
                    );

                output.uv =
                    input.uv;

                output.color =
                    input.color *
                    _Color;

                return output;
            }

            float RandomNoise(
                float2 position)
            {
                return frac(
                    sin(
                        dot(
                            position,
                            float2(
                                12.9898,
                                78.233
                            )
                        )
                    ) *
                    43758.5453
                );
            }

            float SmoothNoise(
                float2 position)
            {
                float2 cell =
                    floor(position);

                float2 fraction =
                    frac(position);

                fraction =
                    fraction *
                    fraction *
                    (3.0 - 2.0 * fraction);

                float bottomLeft =
                    RandomNoise(
                        cell
                    );

                float bottomRight =
                    RandomNoise(
                        cell +
                        float2(1, 0)
                    );

                float topLeft =
                    RandomNoise(
                        cell +
                        float2(0, 1)
                    );

                float topRight =
                    RandomNoise(
                        cell +
                        float2(1, 1)
                    );

                float bottom =
                    lerp(
                        bottomLeft,
                        bottomRight,
                        fraction.x
                    );

                float top =
                    lerp(
                        topLeft,
                        topRight,
                        fraction.x
                    );

                return lerp(
                    bottom,
                    top,
                    fraction.y
                );
            }

            half4 frag(
                Varyings input) : SV_Target
            {
                float2 uv =
                    input.uv;

                half4 blurredScene =
                    SAMPLE_TEXTURE2D(
                        _MidasUIBlurTexture,
                        sampler_LinearClamp,
                        uv
                    );

                float3 finalColor =
                    blurredScene.rgb;

                finalColor =
                    lerp(
                        finalColor,
                        float3(0, 0, 0),
                        _DarknessStrength
                    );

                float2 noisePosition =
                    uv *
                    _NoiseScale;

                noisePosition +=
                    _Time.y *
                    _NoiseSpeed;

                float noise =
                    SmoothNoise(
                        noisePosition
                    );

                float noiseAmount =
                    (noise - 0.5) *
                    _NoiseStrength;

                float3 noiseOffset =
                    (_NoiseColor.rgb - 0.5) *
                    2.0;

                finalColor +=
                    noiseOffset *
                    noiseAmount;

                finalColor =
                    saturate(
                        finalColor
                    );

                float finalAlpha =
                    input.color.a *
                    _OverlayAlpha;

                return half4(
                    finalColor,
                    finalAlpha
                );
            }

            ENDHLSL
        }
    }
}
Shader "Custom/Height Fade"
{
    Properties
    {
        _FadeColor ("Fog Color", Color) = (0.25, 0.35, 0.45, 1)

        _FadeStartY ("Fade Start Y", Float) = -5

        _FadeEndY ("Fade End Y", Float) = -20

        _FadeCurve ("Fade Curve", Range(0.1, 5.0)) = 1

        _FadeStrength ("Fade Strength", Range(0, 1)) = 1

        _NoiseTexture ("Large Smoke Noise", 2D) = "white" {}

        _NoiseScale ("Large Noise Scale", Float) = 0.04

        _NoiseSpeedX ("Noise Speed X", Float) = 0.01

        _NoiseSpeedY ("Noise Speed Y", Float) = 0.005

        _NoiseStrength ("Noise Strength", Range(0, 1)) = 0.5

        _NoiseContrast ("Noise Contrast", Range(0.1, 5.0)) = 1

        _DetailTexture ("Detail Smoke Noise", 2D) = "white" {}

        _DetailScale ("Detail Noise Scale", Float) = 0.12

        _DetailSpeedX ("Detail Speed X", Float) = -0.02

        _DetailSpeedY ("Detail Speed Y", Float) = 0.01

        _DetailStrength ("Detail Strength", Range(0, 1)) = 0.25

        _FogOpacity ("Fog Opacity", Range(0, 1)) = 0.8

        _TriplanarSharpness ("Triplanar Sharpness", Range(1, 16)) = 4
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

            TEXTURE2D(_NoiseTexture);
            SAMPLER(sampler_NoiseTexture);

            TEXTURE2D(_DetailTexture);
            SAMPLER(sampler_DetailTexture);

            float4 _FadeColor;

            float _FadeStartY;
            float _FadeEndY;

            float _FadeCurve;
            float _FadeStrength;

            float _NoiseScale;
            float _NoiseSpeedX;
            float _NoiseSpeedY;
            float _NoiseStrength;
            float _NoiseContrast;

            float _DetailScale;
            float _DetailSpeedX;
            float _DetailSpeedY;
            float _DetailStrength;

            float _FogOpacity;

            float _TriplanarSharpness;

            // ----------------------------------------------------
            // RECONSTRUCT WORLD NORMAL FROM DEPTH
            // ----------------------------------------------------

            float3 ReconstructWorldNormal(
                float2 uv,
                float3 worldPosition)
            {
                float2 texelSize =
                    1.0 / _ScreenParams.xy;

                float2 uvX =
                    uv +
                    float2(texelSize.x, 0);

                float2 uvY =
                    uv +
                    float2(0, texelSize.y);

                float depthX =
                    SampleSceneDepth(uvX);

                float depthY =
                    SampleSceneDepth(uvY);

                float3 worldPositionX =
                    ComputeWorldSpacePosition(
                        uvX,
                        depthX,
                        UNITY_MATRIX_I_VP
                    );

                float3 worldPositionY =
                    ComputeWorldSpacePosition(
                        uvY,
                        depthY,
                        UNITY_MATRIX_I_VP
                    );

                float3 derivativeX =
                    worldPositionX -
                    worldPosition;

                float3 derivativeY =
                    worldPositionY -
                    worldPosition;

                float3 normal =
                    cross(
                        derivativeY,
                        derivativeX
                    );

                return normalize(normal);
            }

            // ----------------------------------------------------
            // TRIPLANAR LARGE NOISE
            // ----------------------------------------------------

            float SampleLargeNoise(
                float3 worldPosition,
                float3 worldNormal)
            {
                float3 weights =
                    pow(
                        abs(worldNormal),
                        _TriplanarSharpness
                    );

                weights /=
                    max(
                        weights.x +
                        weights.y +
                        weights.z,
                        0.0001
                    );

                float2 uvXY =
                    worldPosition.xy *
                    _NoiseScale;

                float2 uvXZ =
                    worldPosition.xz *
                    _NoiseScale;

                float2 uvYZ =
                    worldPosition.zy *
                    _NoiseScale;

                float2 movement =
                    float2(
                        _NoiseSpeedX,
                        _NoiseSpeedY
                    ) * _Time.y;

                uvXY += movement;
                uvXZ += movement;
                uvYZ += movement;

                float noiseXY =
                    SAMPLE_TEXTURE2D(
                        _NoiseTexture,
                        sampler_NoiseTexture,
                        uvXY
                    ).r;

                float noiseXZ =
                    SAMPLE_TEXTURE2D(
                        _NoiseTexture,
                        sampler_NoiseTexture,
                        uvXZ
                    ).r;

                float noiseYZ =
                    SAMPLE_TEXTURE2D(
                        _NoiseTexture,
                        sampler_NoiseTexture,
                        uvYZ
                    ).r;

                return
                    noiseXY * weights.z +
                    noiseXZ * weights.y +
                    noiseYZ * weights.x;
            }

            // ----------------------------------------------------
            // TRIPLANAR DETAIL NOISE
            // ----------------------------------------------------

            float SampleDetailNoise(
                float3 worldPosition,
                float3 worldNormal)
            {
                float3 weights =
                    pow(
                        abs(worldNormal),
                        _TriplanarSharpness
                    );

                weights /=
                    max(
                        weights.x +
                        weights.y +
                        weights.z,
                        0.0001
                    );

                float2 uvXY =
                    worldPosition.xy *
                    _DetailScale;

                float2 uvXZ =
                    worldPosition.xz *
                    _DetailScale;

                float2 uvYZ =
                    worldPosition.zy *
                    _DetailScale;

                float2 movement =
                    float2(
                        _DetailSpeedX,
                        _DetailSpeedY
                    ) * _Time.y;

                uvXY += movement;
                uvXZ += movement;
                uvYZ += movement;

                float noiseXY =
                    SAMPLE_TEXTURE2D(
                        _DetailTexture,
                        sampler_DetailTexture,
                        uvXY
                    ).r;

                float noiseXZ =
                    SAMPLE_TEXTURE2D(
                        _DetailTexture,
                        sampler_DetailTexture,
                        uvXZ
                    ).r;

                float noiseYZ =
                    SAMPLE_TEXTURE2D(
                        _DetailTexture,
                        sampler_DetailTexture,
                        uvYZ
                    ).r;

                return
                    noiseXY * weights.z +
                    noiseXZ * weights.y +
                    noiseYZ * weights.x;
            }

            // ----------------------------------------------------
            // FRAGMENT
            // ----------------------------------------------------

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv =
                    input.texcoord;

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

                float worldY =
                    worldPosition.y;

                // ------------------------------------------------
                // WORLD NORMAL
                // ------------------------------------------------

                float3 worldNormal =
                    ReconstructWorldNormal(
                        uv,
                        worldPosition
                    );

                // ------------------------------------------------
                // BELOW ZERO
                // ------------------------------------------------

                float belowZero =
                    step(worldY, 0.0);

                // ------------------------------------------------
                // BASE HEIGHT FOG
                // ------------------------------------------------

                float fade =
                    saturate(
                        (_FadeStartY - worldY) /
                        (_FadeStartY - _FadeEndY)
                    );

                fade =
                    pow(
                        fade,
                        _FadeCurve
                    );

                // ------------------------------------------------
                // LARGE NOISE
                // ------------------------------------------------

                float largeNoise =
                    SampleLargeNoise(
                        worldPosition,
                        worldNormal
                    );

                largeNoise =
                    saturate(
                        (largeNoise - 0.5) *
                        _NoiseContrast +
                        0.5
                    );

                // ------------------------------------------------
                // DETAIL NOISE
                // ------------------------------------------------

                float detailNoise =
                    SampleDetailNoise(
                        worldPosition,
                        worldNormal
                    );

                // ------------------------------------------------
                // CENTER NOISE
                // ------------------------------------------------

                float largeVariation =
                    (largeNoise - 0.5) *
                    2.0;

                float detailVariation =
                    (detailNoise - 0.5) *
                    2.0;

                // ------------------------------------------------
                // ADDITIVE SMOKE VARIATION
                // ------------------------------------------------

                float smokeVariation =
                    largeVariation *
                    _NoiseStrength;

                smokeVariation +=
                    detailVariation *
                    _DetailStrength;

                // ------------------------------------------------
                // ADD NOISE ON TOP OF BASE FOG
                // ------------------------------------------------

                float fogDensity =
                    fade +
                    smokeVariation * fade;

                // ------------------------------------------------
                // NEVER REMOVE BASE FOG
                // ------------------------------------------------

                fogDensity =
                    max(
                        fogDensity,
                        fade
                    );

                // ------------------------------------------------
                // STRENGTH
                // ------------------------------------------------

                fogDensity *=
                    _FadeStrength;

                fogDensity *=
                    _FogOpacity;

                // ------------------------------------------------
                // ONLY BELOW Y = 0
                // ------------------------------------------------

                fogDensity *=
                    belowZero;

                fogDensity =
                    saturate(
                        fogDensity
                    );

                // ------------------------------------------------
                // FINAL FOG
                // ------------------------------------------------

                float3 finalColor =
                    lerp(
                        sceneColor.rgb,
                        _FadeColor.rgb,
                        fogDensity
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
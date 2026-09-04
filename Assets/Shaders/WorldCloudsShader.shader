Shader "Midas/World Clouds"
{
    Properties
    {
        [Header(Cloud Texture)]

        _CloudTexture ("Cloud Texture", 2D) = "black" {}


        [Header(Global Mask)]

        _GlobalMask ("Global Mask", 2D) = "white" {}

        _GlobalMaskThreshold ("Global Mask Threshold", Range(0,1)) = 0.5


        [Header(Cloud Appearance)]

        _CloudColor ("Cloud Color", Color) = (1,1,1,1)

        _CloudOpacity ("Cloud Opacity", Range(0,1)) = 0.8


        [Header(Cloud Layers)]

        _LayerOpacity ("Layer Opacity", Range(0,1)) = 1.0

        _LayerNoiseOffset ("Layer Noise Offset", Float) = 0.0


        [Header(Cloud Density)]

        _CloudThreshold ("Cloud Threshold", Range(0,1)) = 0.5

        _CloudSoftness ("Cloud Softness", Range(0.001,1)) = 0.15

        _CloudContrast ("Cloud Contrast", Range(0.1,5)) = 1.0


        [Header(Noise A)]

        _NoiseTextureA ("Noise Texture A", 2D) = "gray" {}

        _NoiseTilingA ("Noise A Tiling", Range(0.1,20)) = 2.0

        _NoiseSpeedA ("Noise A Speed", Range(-0.05,0.05)) = 0.002

        _NoiseStrengthA ("Noise A Strength", Range(0,1)) = 0.5


        [Header(Noise B)]

        _NoiseTextureB ("Noise Texture B", 2D) = "gray" {}

        _NoiseTilingB ("Noise B Tiling", Range(0.1,50)) = 8.0

        _NoiseSpeedB ("Noise B Speed", Range(-0.05,0.05)) = -0.004

        _NoiseStrengthB ("Noise B Strength", Range(0,1)) = 0.25


        [Header(Noise Blend)]

        _NoiseBlend ("Noise Blend", Range(0,1)) = 0.5

        _NoiseContrast ("Noise Contrast", Range(0.1,5)) = 1.0


        [Header(Lighting)]

        _SunDirection ("Sun Direction", Vector) = (0,1,0,0)

        _SunStrength ("Sun Strength", Range(0,2)) = 1.0

        _AmbientStrength ("Ambient Strength", Range(0,1)) = 0.35
    }


    SubShader
    {
        Tags
        {
            "RenderType"="Transparent"
            "Queue"="Transparent"
            "RenderPipeline"="UniversalPipeline"
        }


        Pass
        {
            Name "Clouds"

            Blend SrcAlpha OneMinusSrcAlpha

            ZWrite Off

            Cull Off


            HLSLPROGRAM

            #pragma vertex Vert

            #pragma fragment Frag


            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"


            struct Attributes
            {
                float4 positionOS : POSITION;

                float2 uv : TEXCOORD0;

                float3 normalOS : NORMAL;
            };


            struct Varyings
            {
                float4 positionHCS : SV_POSITION;

                float2 cloudUV : TEXCOORD0;

                float2 worldUV : TEXCOORD1;

                float3 normalWS : TEXCOORD2;
            };


            TEXTURE2D(_CloudTexture);

            SAMPLER(sampler_CloudTexture);


            TEXTURE2D(_GlobalMask);

            SAMPLER(sampler_GlobalMask);


            TEXTURE2D(_NoiseTextureA);

            SAMPLER(sampler_NoiseTextureA);


            TEXTURE2D(_NoiseTextureB);

            SAMPLER(sampler_NoiseTextureB);


            CBUFFER_START(UnityPerMaterial)

                float4 _CloudTexture_ST;


                float4 _GlobalMask_ST;

                float _GlobalMaskThreshold;


                float4 _CloudColor;

                float _CloudOpacity;


                float _LayerOpacity;

                float _LayerNoiseOffset;


                float _CloudThreshold;

                float _CloudSoftness;

                float _CloudContrast;


                float _NoiseTilingA;

                float _NoiseSpeedA;

                float _NoiseStrengthA;


                float _NoiseTilingB;

                float _NoiseSpeedB;

                float _NoiseStrengthB;


                float _NoiseBlend;

                float _NoiseContrast;


                float4 _SunDirection;

                float _SunStrength;

                float _AmbientStrength;

            CBUFFER_END


            Varyings Vert(
                Attributes IN)
            {
                Varyings OUT;


                VertexPositionInputs positionInputs =
                    GetVertexPositionInputs(
                        IN.positionOS.xyz
                    );


                VertexNormalInputs normalInputs =
                    GetVertexNormalInputs(
                        IN.normalOS
                    );


                OUT.positionHCS =
                    positionInputs.positionCS;


                OUT.cloudUV =
                    TRANSFORM_TEX(
                        IN.uv,
                        _CloudTexture
                    );


                OUT.worldUV =
                    IN.uv;


                OUT.normalWS =
                    normalize(
                        normalInputs.normalWS
                    );


                return OUT;
            }


            half4 Frag(
                Varyings IN,
                bool isFrontFace : SV_IsFrontFace) : SV_Target
            {
                float3 normalWS =
                    normalize(
                        IN.normalWS
                    );


                if (!isFrontFace)
                {
                    normalWS *= -1.0;
                }


                // =================================================
                // BASE CLOUD MAP
                // =================================================

                float2 cloudUV =
                    IN.cloudUV;


                cloudUV.x +=
                    _Time.y * 0.001;


                cloudUV.x +=
                    _LayerNoiseOffset;


                cloudUV.x =
                    frac(
                        cloudUV.x
                    );


                float cloudValue =
                    SAMPLE_TEXTURE2D(
                        _CloudTexture,
                        sampler_CloudTexture,
                        cloudUV
                    ).r;


                cloudValue =
                    saturate(
                        cloudValue
                    );


                cloudValue =
                    pow(
                        cloudValue,
                        _CloudContrast
                    );


                // =================================================
                // NOISE A
                // =================================================

                float2 noiseUVA =
                    IN.cloudUV *
                    _NoiseTilingA;


                noiseUVA.x +=
                    _Time.y *
                    _NoiseSpeedA;


                noiseUVA.x +=
                    _LayerNoiseOffset;


                float noiseA =
                    SAMPLE_TEXTURE2D(
                        _NoiseTextureA,
                        sampler_NoiseTextureA,
                        noiseUVA
                    ).r;


                noiseA =
                    saturate(
                        noiseA
                    );


                // =================================================
                // NOISE B
                // =================================================

                float2 noiseUVB =
                    IN.cloudUV *
                    _NoiseTilingB;


                noiseUVB.x +=
                    _Time.y *
                    _NoiseSpeedB;


                noiseUVB.x +=
                    _LayerNoiseOffset *
                    1.37;


                float noiseB =
                    SAMPLE_TEXTURE2D(
                        _NoiseTextureB,
                        sampler_NoiseTextureB,
                        noiseUVB
                    ).r;


                noiseB =
                    saturate(
                        noiseB
                    );


                // =================================================
                // BLEND NOISE
                // =================================================

                float noise =
                    lerp(
                        noiseA,
                        noiseB,
                        _NoiseBlend
                    );


                noise =
                    pow(
                        noise,
                        _NoiseContrast
                    );


                // =================================================
                // APPLY NOISE
                // =================================================

                float noiseEffect =
                    lerp(
                        1.0,
                        noise,
                        _NoiseStrengthA
                    );


                noiseEffect *=
                    lerp(
                        1.0,
                        noise,
                        _NoiseStrengthB
                    );


                cloudValue *=
                    noiseEffect;


                // =================================================
                // CLOUD THRESHOLD
                // =================================================

                float cloud =
                    smoothstep(
                        _CloudThreshold -
                        _CloudSoftness,

                        _CloudThreshold +
                        _CloudSoftness,

                        cloudValue
                    );


                // =================================================
                // GLOBAL MASK
                // =================================================

                float globalMask =
                    SAMPLE_TEXTURE2D(
                        _GlobalMask,
                        sampler_GlobalMask,
                        IN.worldUV
                    ).r;


                globalMask =
                    step(
                        _GlobalMaskThreshold,
                        globalMask
                    );


                // =================================================
                // LIGHTING
                // =================================================

                float3 sunDirection =
                    normalize(
                        _SunDirection.xyz
                    );


                float sun =
                    saturate(
                        dot(
                            normalWS,
                            sunDirection
                        )
                    );


                sun =
                    lerp(
                        _AmbientStrength,
                        1.0,
                        sun
                    );


                sun *=
                    _SunStrength;


                // =================================================
                // FINAL COLOR
                // =================================================

                float3 color =
                    _CloudColor.rgb *
                    sun;


                // =================================================
                // FINAL ALPHA
                // =================================================

                float alpha =
                    cloud *
                    _CloudOpacity *
                    _LayerOpacity *
                    globalMask;


                return half4(
                    color,
                    alpha
                );
            }


            ENDHLSL
        }
    }
}
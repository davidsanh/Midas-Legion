Shader "Midas/World Clouds"
{
    Properties
    {
        [Header(Cloud)]

        _CloudTexture
        (
            "Cloud Texture",
            2D
        ) = "white" {}

        _CloudColor
        (
            "Cloud Color",
            Color
        ) = (1,1,1,1)

        _CloudOpacity
        (
            "Cloud Opacity",
            Range(0,1)
        ) = 1

        _LayerOpacity
        (
            "Layer Opacity",
            Range(0,1)
        ) = 1

        _LayerNoiseOffset
        (
            "Layer Noise Offset",
            Float
        ) = 0


        [Header(Global Mask)]

        _GlobalMask
        (
            "Global Mask",
            2D
        ) = "white" {}

        _GlobalMaskThreshold
        (
            "Global Mask Threshold",
            Range(0,1)
        ) = 0.5


        [Header(Cloud Shape)]

        _CloudThreshold
        (
            "Cloud Threshold",
            Range(0,1)
        ) = 0.5

        _CloudSoftness
        (
            "Cloud Softness",
            Range(0.001,1)
        ) = 0.2

        _CloudContrast
        (
            "Cloud Contrast",
            Range(0.1,5)
        ) = 1


        [Header(Noise A)]

        _NoiseA
        (
            "Noise A",
            2D
        ) = "white" {}

        _NoiseATiling
        (
            "Noise A Tiling",
            Float
        ) = 1

        _NoiseASpeed
        (
            "Noise A Speed",
            Vector
        ) = (0.01,0.01,0,0)

        _NoiseAStrength
        (
            "Noise A Strength",
            Range(0,1)
        ) = 0.25


        [Header(Noise B)]

        _NoiseB
        (
            "Noise B",
            2D
        ) = "white" {}

        _NoiseBTiling
        (
            "Noise B Tiling",
            Float
        ) = 1

        _NoiseBSpeed
        (
            "Noise B Speed",
            Vector
        ) = (-0.01,0.01,0,0)

        _NoiseBStrength
        (
            "Noise B Strength",
            Range(0,1)
        ) = 0.25


        [Header(Noise)]

        _NoiseBlend
        (
            "Noise Blend",
            Range(0,1)
        ) = 0.5

        _NoiseContrast
        (
            "Noise Contrast",
            Range(0.1,5)
        ) = 1


        [Header(Lighting)]

        _SunStrength
        (
            "Sun Strength",
            Range(0,5)
        ) = 1

        _AmbientStrength
        (
            "Ambient Strength",
            Range(0,2)
        ) = 0.5


        [Header(Day Night)]

        _DayNightTransition
        (
            "Day Night Transition",
            Float
        ) = 5

        _NightBrightness
        (
            "Night Brightness",
            Range(0,1)
        ) = 0.25

        _NightContrast
        (
            "Night Contrast",
            Range(0,2)
        ) = 1


        [Header(Cloud Shadows)]

        _CloudShadowThreshold
        (
            "Cloud Shadow Threshold",
            Range(0,1)
        ) = 0.25
    }


    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
        }


        Pass
        {
            Name "Forward"

            Tags
            {
                "LightMode" = "UniversalForward"
            }


            Blend SrcAlpha OneMinusSrcAlpha

            ZWrite Off

            Cull Off


            HLSLPROGRAM

            #pragma vertex vert
            #pragma fragment frag


            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"


            struct Attributes
            {
                float4 positionOS : POSITION;

                float2 uv : TEXCOORD0;
            };


            struct Varyings
            {
                float4 positionHCS : SV_POSITION;

                float2 uv : TEXCOORD0;

                float3 positionWS : TEXCOORD1;

                float2 worldUV : TEXCOORD2;
            };


            TEXTURE2D(_CloudTexture);
            SAMPLER(sampler_CloudTexture);

            TEXTURE2D(_GlobalMask);
            SAMPLER(sampler_GlobalMask);

            TEXTURE2D(_NoiseA);
            SAMPLER(sampler_NoiseA);

            TEXTURE2D(_NoiseB);
            SAMPLER(sampler_NoiseB);


            CBUFFER_START(UnityPerMaterial)

                float4 _CloudTexture_ST;

                float4 _CloudColor;

                float _CloudOpacity;
                float _LayerOpacity;
                float _LayerNoiseOffset;

                float _GlobalMaskThreshold;

                float _CloudThreshold;
                float _CloudSoftness;
                float _CloudContrast;

                float _NoiseATiling;
                float4 _NoiseASpeed;
                float _NoiseAStrength;

                float _NoiseBTiling;
                float4 _NoiseBSpeed;
                float _NoiseBStrength;

                float _NoiseBlend;
                float _NoiseContrast;

                float _SunStrength;
                float _AmbientStrength;

                float _DayNightTransition;
                float _NightBrightness;
                float _NightContrast;

                float _CloudShadowThreshold;

            CBUFFER_END


            float4 _DayNightPositionWS;
            float4 _DayNightDirectionWS;
            float _ChapterNightMode;


            Varyings vert(
                Attributes input
            )
            {
                Varyings output =
                    (Varyings)0;


                VertexPositionInputs positionInputs =
                    GetVertexPositionInputs(
                        input.positionOS.xyz
                    );


                output.positionHCS =
                    positionInputs.positionCS;


                output.positionWS =
                    positionInputs.positionWS;


                output.uv =
                    input.uv;


                output.worldUV =
                    input.uv;


                return output;
            }


            float GetDayNightBlend(
                float3 positionWS
            )
            {
                if (_ChapterNightMode != 0.0)
                    return step(0.0, _ChapterNightMode);

                float3 direction =
                    normalize(
                        _DayNightDirectionWS.xyz
                    );


                float signedPosition =
                    dot(
                        positionWS -
                        _DayNightPositionWS.xyz,
                        direction
                    );


                float feather =
                    max(
                        _DayNightTransition,
                        0.0001
                    );


                float nightBlend =
                    smoothstep(
                        -feather,
                        feather,
                        signedPosition
                    );


                return saturate(
                    nightBlend
                );
            }


            float3 ApplyNightBrightness(
                float3 color,
                float nightBlend
            )
            {
                float brightness =
                    lerp(
                        1.0,
                        _NightBrightness,
                        nightBlend
                    );


                float contrast =
                    lerp(
                        1.0,
                        _NightContrast,
                        nightBlend
                    );


                color =
                    (
                        color -
                        0.5
                    )
                    *
                    contrast
                    +
                    0.5;


                color *=
                    brightness;


                return saturate(
                    color
                );
            }


            float GetCloudDensity(
                float2 uv
            )
            {
                float2 cloudUV =
                    TRANSFORM_TEX(
                        uv,
                        _CloudTexture
                    );


                cloudUV.x +=
                    _LayerNoiseOffset;


                cloudUV.x +=
                    _Time.y *
                    0.001;


                cloudUV.x =
                    frac(
                        cloudUV.x
                    );


                float cloud =
                    SAMPLE_TEXTURE2D(
                        _CloudTexture,
                        sampler_CloudTexture,
                        cloudUV
                    ).r;


                cloud =
                    pow(
                        saturate(cloud),
                        _CloudContrast
                    );


                float noiseA =
                    SAMPLE_TEXTURE2D(
                        _NoiseA,
                        sampler_NoiseA,
                        cloudUV *
                        _NoiseATiling +
                        _Time.y *
                        _NoiseASpeed.xy
                    ).r;


                float noiseB =
                    SAMPLE_TEXTURE2D(
                        _NoiseB,
                        sampler_NoiseB,
                        cloudUV *
                        _NoiseBTiling +
                        _Time.y *
                        _NoiseBSpeed.xy
                    ).r;


                noiseA =
                    pow(
                        saturate(noiseA),
                        _NoiseContrast
                    );


                noiseB =
                    pow(
                        saturate(noiseB),
                        _NoiseContrast
                    );


                float noise =
                    lerp(
                        noiseA,
                        noiseB,
                        _NoiseBlend
                    );


                float noiseStrength =
                    lerp(
                        _NoiseAStrength,
                        _NoiseBStrength,
                        _NoiseBlend
                    );


                cloud =
                    lerp(
                        cloud,
                        cloud * noise,
                        noiseStrength
                    );


                float cloudMin =
                    _CloudThreshold -
                    _CloudSoftness;


                float cloudMax =
                    _CloudThreshold +
                    _CloudSoftness;


                cloud =
                    smoothstep(
                        cloudMin,
                        cloudMax,
                        cloud
                    );


                return saturate(
                    cloud
                );
            }


            float GetGlobalMask(
                float2 uv
            )
            {
                float mask =
                    SAMPLE_TEXTURE2D(
                        _GlobalMask,
                        sampler_GlobalMask,
                        uv
                    ).r;


                return step(
                    _GlobalMaskThreshold,
                    mask
                );
            }


            half4 frag(
                Varyings input
            ) : SV_Target
            {
                float cloud =
                    GetCloudDensity(
                        input.uv
                    );


                float globalMask =
                    GetGlobalMask(
                        input.worldUV
                    );


                float alpha =
                    cloud *
                    _CloudOpacity *
                    _LayerOpacity *
                    globalMask;


                float3 normalWS =
                    float3(
                        0,
                        1,
                        0
                    );


                Light mainLight =
                    GetMainLight();


                float NdotL =
                    saturate(
                        dot(
                            normalWS,
                            mainLight.direction
                        )
                    );


                float3 sunLighting =
                    mainLight.color *
                    NdotL *
                    _SunStrength;


                float3 ambientLighting =
                    SampleSH(
                        normalWS
                    )
                    *
                    _AmbientStrength;


                float3 lighting =
                    sunLighting +
                    ambientLighting;


                float3 finalColor =
                    _CloudColor.rgb *
                    lighting;


                float nightBlend =
                    GetDayNightBlend(
                        input.positionWS
                    );


                finalColor =
                    ApplyNightBrightness(
                        finalColor,
                        nightBlend
                    );


                return half4(
                    saturate(finalColor),
                    alpha
                );
            }

            ENDHLSL
        }


        Pass
        {
            Name "ShadowCaster"

            Tags
            {
                "LightMode" = "ShadowCaster"
            }


            ZWrite On

            ZTest LEqual

            Cull Off


            HLSLPROGRAM

            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag


            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"


            struct ShadowAttributes
            {
                float4 positionOS : POSITION;

                float3 normalOS : NORMAL;

                float2 uv : TEXCOORD0;
            };


            struct ShadowVaryings
            {
                float4 positionCS : SV_POSITION;

                float2 uv : TEXCOORD0;
            };


            TEXTURE2D(_CloudTexture);
            SAMPLER(sampler_CloudTexture);

            TEXTURE2D(_GlobalMask);
            SAMPLER(sampler_GlobalMask);

            TEXTURE2D(_NoiseA);
            SAMPLER(sampler_NoiseA);

            TEXTURE2D(_NoiseB);
            SAMPLER(sampler_NoiseB);


            CBUFFER_START(UnityPerMaterial)

                float4 _CloudTexture_ST;

                float _CloudOpacity;
                float _LayerOpacity;
                float _LayerNoiseOffset;

                float _GlobalMaskThreshold;

                float _CloudThreshold;
                float _CloudSoftness;
                float _CloudContrast;

                float _NoiseATiling;
                float4 _NoiseASpeed;
                float _NoiseAStrength;

                float _NoiseBTiling;
                float4 _NoiseBSpeed;
                float _NoiseBStrength;

                float _NoiseBlend;
                float _NoiseContrast;

                float _CloudShadowThreshold;

            CBUFFER_END


            ShadowVaryings ShadowVert(
                ShadowAttributes input
            )
            {
                ShadowVaryings output =
                    (ShadowVaryings)0;


                VertexPositionInputs positionInputs =
                    GetVertexPositionInputs(
                        input.positionOS.xyz
                    );


                VertexNormalInputs normalInputs =
                    GetVertexNormalInputs(
                        input.normalOS
                    );


                float3 positionWS =
                    positionInputs.positionWS;


                float3 normalWS =
                    normalInputs.normalWS;


                float shadowBias =
                    0.005;


                positionWS +=
                    normalWS *
                    shadowBias;


                output.positionCS =
                    TransformWorldToHClip(
                        positionWS
                    );


                #if UNITY_REVERSED_Z

                    output.positionCS.z =
                        min(
                            output.positionCS.z,
                            output.positionCS.w *
                            UNITY_NEAR_CLIP_VALUE
                        );

                #else

                    output.positionCS.z =
                        max(
                            output.positionCS.z,
                            output.positionCS.w *
                            UNITY_NEAR_CLIP_VALUE
                        );

                #endif


                output.uv =
                    input.uv;


                return output;
            }


            float GetShadowCloudDensity(
                float2 uv
            )
            {
                float2 cloudUV =
                    TRANSFORM_TEX(
                        uv,
                        _CloudTexture
                    );


                cloudUV.x +=
                    _LayerNoiseOffset;


                cloudUV.x +=
                    _Time.y *
                    0.001;


                cloudUV.x =
                    frac(
                        cloudUV.x
                    );


                float cloud =
                    SAMPLE_TEXTURE2D(
                        _CloudTexture,
                        sampler_CloudTexture,
                        cloudUV
                    ).r;


                cloud =
                    pow(
                        saturate(cloud),
                        _CloudContrast
                    );


                float noiseA =
                    SAMPLE_TEXTURE2D(
                        _NoiseA,
                        sampler_NoiseA,
                        cloudUV *
                        _NoiseATiling +
                        _Time.y *
                        _NoiseASpeed.xy
                    ).r;


                float noiseB =
                    SAMPLE_TEXTURE2D(
                        _NoiseB,
                        sampler_NoiseB,
                        cloudUV *
                        _NoiseBTiling +
                        _Time.y *
                        _NoiseBSpeed.xy
                    ).r;


                noiseA =
                    pow(
                        saturate(noiseA),
                        _NoiseContrast
                    );


                noiseB =
                    pow(
                        saturate(noiseB),
                        _NoiseContrast
                    );


                float noise =
                    lerp(
                        noiseA,
                        noiseB,
                        _NoiseBlend
                    );


                float noiseStrength =
                    lerp(
                        _NoiseAStrength,
                        _NoiseBStrength,
                        _NoiseBlend
                    );


                cloud =
                    lerp(
                        cloud,
                        cloud * noise,
                        noiseStrength
                    );


                float cloudMin =
                    _CloudThreshold -
                    _CloudSoftness;


                float cloudMax =
                    _CloudThreshold +
                    _CloudSoftness;


                cloud =
                    smoothstep(
                        cloudMin,
                        cloudMax,
                        cloud
                    );


                return saturate(
                    cloud
                );
            }


            float GetShadowGlobalMask(
                float2 uv
            )
            {
                float mask =
                    SAMPLE_TEXTURE2D(
                        _GlobalMask,
                        sampler_GlobalMask,
                        uv
                    ).r;


                return step(
                    _GlobalMaskThreshold,
                    mask
                );
            }


            half4 ShadowFrag(
                ShadowVaryings input
            ) : SV_TARGET
            {
                float cloud =
                    GetShadowCloudDensity(
                        input.uv
                    );


                float globalMask =
                    GetShadowGlobalMask(
                        input.uv
                    );


                float cloudAlpha =
                    cloud *
                    _CloudOpacity *
                    _LayerOpacity *
                    globalMask;


                clip(
                    cloudAlpha -
                    _CloudShadowThreshold
                );


                return 0;
            }

            ENDHLSL
        }
    }
}
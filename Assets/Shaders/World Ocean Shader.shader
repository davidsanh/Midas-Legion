Shader "Midas/WorldOceanShader"
{
    Properties
    {
        [Header(Textures)]

        _OceanNoise
        (
            "Ocean Noise",
            2D
        ) = "white" {}

        _CoastDistance
        (
            "Coast Distance",
            2D
        ) = "black" {}

        _NormalMap
        (
            "Normal Map",
            2D
        ) = "bump" {}


        [Header(Ocean)]

        _OceanColor
        (
            "Ocean Color",
            Color
        ) = (0.05, 0.2, 0.35, 1)

        _OceanDarkColor
        (
            "Ocean Dark Color",
            Color
        ) = (0.02, 0.08, 0.18, 1)

        _OceanWaveColor
        (
            "Ocean Wave Color",
            Color
        ) = (0.12, 0.35, 0.5, 1)


        [Header(Transparency)]

        _OceanTransparency
        (
            "Ocean Transparency",
            Range(0, 1)
        ) = 1


        [Header(Ocean Waves)]

        _OceanWaveStrength
        (
            "Wave Strength",
            Range(0, 1)
        ) = 0.25

        _OceanWaveScale
        (
            "Wave Scale",
            Range(0.1, 100)
        ) = 8

        _OceanWaveSpeed
        (
            "Wave Speed",
            Range(0, 5)
        ) = 0.25

        _OceanWaveDirection
        (
            "Wave Direction",
            Vector
        ) = (1, 0, 0, 0)


        [Header(Secondary Waves)]

        _SecondaryWaveStrength
        (
            "Secondary Strength",
            Range(0, 1)
        ) = 0.12

        _SecondaryWaveScale
        (
            "Secondary Scale",
            Range(0.1, 100)
        ) = 20

        _SecondaryWaveSpeed
        (
            "Secondary Speed",
            Range(0, 5)
        ) = 0.5

        _SecondaryWaveDirection
        (
            "Secondary Direction",
            Vector
        ) = (-0.5, 1, 0, 0)


        [Header(Wave Coloring)]

        _WaveContrast
        (
            "Wave Contrast",
            Range(0.1, 5)
        ) = 1

        _WaveSharpness
        (
            "Wave Sharpness",
            Range(0.1, 10)
        ) = 2


        [Header(Coast)]

        _CoastColor
        (
            "Coast Color",
            Color
        ) = (0.35, 0.65, 0.75, 1)

        _CoastStart
        (
            "Coast Start",
            Range(-1, 1)
        ) = 0

        _CoastEnd
        (
            "Coast End",
            Range(-1, 1)
        ) = 0.8

        _CoastTravelTime
        (
            "Travel Time",
            Range(0.1, 60)
        ) = 8

        _CoastSpacing
        (
            "Coast Spacing",
            Range(0.001, 1)
        ) = 0.15

        _CoastWidth
        (
            "Coast Width",
            Range(0.001, 1)
        ) = 0.025

        _CoastFadeIn
        (
            "Fade In",
            Range(0.001, 1)
        ) = 0.15

        _CoastFadeOut
        (
            "Fade Out",
            Range(0.001, 1)
        ) = 0.3

        _CoastColorContrast
        (
            "Color Contrast",
            Range(0.1, 5)
        ) = 1.5


        [Header(Lighting)]

        _NormalStrength
        (
            "Normal Strength",
            Range(0, 2)
        ) = 1

        _LightingStrength
        (
            "Lighting Strength",
            Range(0, 2)
        ) = 1

        _ShadowStrength
        (
            "Shadow Strength",
            Range(0, 1)
        ) = 1


        [Header(Day Night)]

        _DayNightTransition
        (
            "Day Night Transition",
            Float
        ) = 5

        _NightBrightness
        (
            "Night Brightness",
            Range(0, 1)
        ) = 0.25

        _NightContrast
        (
            "Night Contrast",
            Range(0, 2)
        ) = 1
    }


    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
        }


        Pass
        {
            Name "ForwardLit"

            Tags
            {
                "LightMode" = "UniversalForward"
            }


            Blend SrcAlpha OneMinusSrcAlpha

            ZWrite Off

            ZTest LEqual

            Cull Back


            HLSLPROGRAM

            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN


            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "ChapterSelection.hlsl"
            #define _SURFACE_TYPE_TRANSPARENT 1
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"


            TEXTURE2D(_OceanNoise);
            SAMPLER(sampler_OceanNoise);

            TEXTURE2D(_CoastDistance);
            SAMPLER(sampler_CoastDistance);

            TEXTURE2D(_NormalMap);
            SAMPLER(sampler_NormalMap);


            CBUFFER_START(UnityPerMaterial)

                float4 _OceanColor;
                float4 _OceanDarkColor;
                float4 _OceanWaveColor;

                float4 _CoastColor;

                float _OceanTransparency;

                float _OceanWaveStrength;
                float _OceanWaveScale;
                float _OceanWaveSpeed;
                float4 _OceanWaveDirection;

                float _SecondaryWaveStrength;
                float _SecondaryWaveScale;
                float _SecondaryWaveSpeed;
                float4 _SecondaryWaveDirection;

                float _WaveContrast;
                float _WaveSharpness;

                float _CoastStart;
                float _CoastEnd;
                float _CoastTravelTime;
                float _CoastSpacing;
                float _CoastWidth;
                float _CoastFadeIn;
                float _CoastFadeOut;
                float _CoastColorContrast;

                float _NormalStrength;
                float _LightingStrength;

                float _ShadowStrength;

                float _DayNightTransition;
                float _NightBrightness;
                float _NightContrast;

            CBUFFER_END


            float4 _DayNightPositionWS;
            float4 _DayNightDirectionWS;
            float _ChapterNightMode;


            struct Attributes
            {
                float4 positionOS : POSITION;

                float2 uv : TEXCOORD0;

                float3 normalOS : NORMAL;

                float4 tangentOS : TANGENT;
            };


            struct Varyings
            {
                float4 positionHCS : SV_POSITION;

                float2 uv : TEXCOORD0;

                float3 positionWS : TEXCOORD1;

                float3 normalWS : TEXCOORD2;

                float3 tangentWS : TEXCOORD3;

                float3 bitangentWS : TEXCOORD4;

                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                    float4 shadowCoord : TEXCOORD5;
                #endif
            };


            Varyings vert(
                Attributes input
            )
            {
                Varyings output;


                VertexPositionInputs positionInputs =
                    GetVertexPositionInputs(
                        input.positionOS.xyz
                    );


                VertexNormalInputs normalInputs =
                    GetVertexNormalInputs(
                        input.normalOS
                    );


                output.positionHCS =
                    positionInputs.positionCS;


                output.positionWS =
                    positionInputs.positionWS;


                output.normalWS =
                    normalInputs.normalWS;


                output.uv =
                    input.uv;


                output.tangentWS =
                    TransformObjectToWorldDir(
                        input.tangentOS.xyz
                    );


                output.bitangentWS =
                    cross(
                        output.normalWS,
                        output.tangentWS
                    )
                    *
                    input.tangentOS.w;


                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                    output.shadowCoord = GetShadowCoord(positionInputs);
                #endif


                return output;
            }


            float GetOceanWave(
                float2 uv
            )
            {
                float time =
                    _Time.y;


                float2 direction1 =
                    normalize(
                        _OceanWaveDirection.xy
                    );


                float2 uv1 =
                    uv *
                    _OceanWaveScale;


                uv1 +=
                    direction1 *
                    time *
                    _OceanWaveSpeed;


                float wave1 =
                    SAMPLE_TEXTURE2D(
                        _OceanNoise,
                        sampler_OceanNoise,
                        uv1
                    ).r;


                float2 direction2 =
                    normalize(
                        _SecondaryWaveDirection.xy
                    );


                float2 uv2 =
                    uv *
                    _SecondaryWaveScale;


                uv2 +=
                    direction2 *
                    time *
                    _SecondaryWaveSpeed;


                float wave2 =
                    SAMPLE_TEXTURE2D(
                        _OceanNoise,
                        sampler_OceanNoise,
                        uv2
                    ).r;


                wave1 =
                    wave1 *
                    2 -
                    1;


                wave2 =
                    wave2 *
                    2 -
                    1;


                float wave =
                    wave1 *
                    _OceanWaveStrength;


                wave +=
                    wave2 *
                    _SecondaryWaveStrength;


                wave *=
                    _WaveContrast;


                wave =
                    sign(wave) *
                    pow(
                        abs(wave),
                        _WaveSharpness
                    );


                return wave;
            }


            float3 GetOceanColor(
                float2 uv
            )
            {
                float wave =
                    GetOceanWave(
                        uv
                    );


                float3 color =
                    _OceanColor.rgb;


                float dark =
                    saturate(
                        -wave
                    );


                float light =
                    saturate(
                        wave
                    );


                color =
                    lerp(
                        color,
                        _OceanDarkColor.rgb,
                        dark
                    );


                color =
                    lerp(
                        color,
                        _OceanWaveColor.rgb,
                        light
                    );


                return color;
            }


            float GetCoastEffect(
                float2 uv
            )
            {
                float distanceValue =
                    SAMPLE_TEXTURE2D(
                        _CoastDistance,
                        sampler_CoastDistance,
                        uv
                    ).r;


                float oceanDistance =
                    1.0 -
                    distanceValue;


                float travelDistance =
                    abs(
                        _CoastEnd -
                        _CoastStart
                    );


                travelDistance =
                    max(
                        travelDistance,
                        0.0001
                    );


                float travelTime =
                    max(
                        _CoastTravelTime,
                        0.001
                    );


                float cycle =
                    _Time.y /
                    travelTime;


                float spacing =
                    max(
                        _CoastSpacing,
                        0.001
                    );


                int coastCount =
                    (int)ceil(
                        travelDistance /
                        spacing
                    );


                coastCount =
                    clamp(
                        coastCount,
                        1,
                        64
                    );


                float effect =
                    0.0;


                for (
                    int i = 0;
                    i < 64;
                    i++
                )
                {
                    if (
                        i >=
                        coastCount
                    )
                    {
                        break;
                    }


                    float phaseOffset =
                        (
                            (float)i *
                            spacing
                        )
                        /
                        travelDistance;


                    float coastPhase =
                        frac(
                            cycle -
                            phaseOffset
                        );


                    float currentPosition =
                        lerp(
                            _CoastStart,
                            _CoastEnd,
                            coastPhase
                        );


                    float positionDifference =
                        abs(
                            oceanDistance -
                            currentPosition
                        );


                    float width =
                        max(
                            _CoastWidth,
                            0.0001
                        );


                    float band =
                        1.0 -
                        smoothstep(
                            0.0,
                            width,
                            positionDifference
                        );


                    float fadeIn =
                        max(
                            _CoastFadeIn,
                            0.0001
                        );


                    float fadeInAmount =
                        smoothstep(
                            0.0,
                            fadeIn,
                            coastPhase
                        );


                    float fadeOut =
                        max(
                            _CoastFadeOut,
                            0.0001
                        );


                    float fadeOutAmount =
                        1.0 -
                        smoothstep(
                            1.0 -
                            fadeOut,
                            1.0,
                            coastPhase
                        );


                    float coastOpacity =
                        fadeInAmount *
                        fadeOutAmount;


                    effect =
                        max(
                            effect,
                            band *
                            coastOpacity
                        );
                }


                return saturate(
                    effect
                );
            }


            float3 ApplyCoastColor(
                float3 baseColor,
                float coastAmount
            )
            {
                float contrast =
                    max(
                        _CoastColorContrast,
                        0.001
                    );


                float adjusted =
                    pow(
                        saturate(
                            coastAmount
                        ),
                        contrast
                    );


                return lerp(
                    baseColor,
                    _CoastColor.rgb,
                    adjusted
                );
            }


            float3 SampleOceanNormal(
                float2 uv
            )
            {
                float4 normalSample =
                    SAMPLE_TEXTURE2D(
                        _NormalMap,
                        sampler_NormalMap,
                        uv
                    );


                float3 normalTS =
                    UnpackNormal(
                        normalSample
                    );


                normalTS.xy *=
                    _NormalStrength;


                normalTS.z =
                    sqrt(
                        saturate(
                            1.0 -
                            dot(
                                normalTS.xy,
                                normalTS.xy
                            )
                        )
                    );


                return normalize(
                    normalTS
                );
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


            half4 frag(
                Varyings input
            ) : SV_Target
            {
                float3 oceanColor =
                    GetOceanColor(
                        input.uv
                    );


                float coastAmount =
                    GetCoastEffect(
                        input.uv
                    );


                oceanColor =
                    ApplyCoastColor(
                        oceanColor,
                        coastAmount
                    );


                float3 normalTS =
                    SampleOceanNormal(
                        input.uv
                    );


                float3 normalWS =
                    normalize(
                        normalTS.x *
                        input.tangentWS

                        +

                        normalTS.y *
                        input.bitangentWS

                        +

                        normalTS.z *
                        input.normalWS
                    );


                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                    Light mainLight = GetMainLight(input.shadowCoord);
                #elif defined(MAIN_LIGHT_CALCULATE_SHADOWS)
                    // Select the cascade at the shaded pixel, where the shadows are sampled.
                    Light mainLight = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                #else
                    Light mainLight = GetMainLight();
                #endif


                float NdotL =
                    saturate(
                        dot(
                            normalWS,
                            mainLight.direction
                        )
                    );


                float3 diffuse =
                    oceanColor *
                    mainLight.color *
                    NdotL;


                float3 ambient =
                    oceanColor *
                    SampleSH(
                        normalWS
                    );


                float3 finalColor =
                    diffuse +
                    ambient;


                float shadow =
                    lerp(
                        1.0,
                        mainLight.shadowAttenuation,
                        _ShadowStrength
                    );


                finalColor *=
                    shadow;


                finalColor *=
                    _LightingStrength;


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
                    ApplyChapterSelection(finalColor, input.positionWS.xz),
                    _OceanTransparency
                );
            }


            ENDHLSL
        }
    }
}

Shader "Midas/World Terrain"
{
    Properties
    {
        // ========================================================
        // TEXTURES
        // ========================================================

        [Header(Textures)]

        _LandOceanMask
        (
            "Land / Ocean Mask",
            2D
        ) = "black" {}

        _TerrainTexture
        (
            "Terrain Texture",
            2D
        ) = "white" {}

        _NormalMap
        (
            "Normal Map",
            2D
        ) = "bump" {}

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


        // ========================================================
        // TERRAIN TEXTURE
        // ========================================================

        [Header(Terrain Texture)]

        _TerrainTextureStrength
        (
            "Texture Strength",
            Range(0, 1)
        ) = 1

        _TerrainTextureBrightness
        (
            "Texture Brightness",
            Range(0, 2)
        ) = 1


        // ========================================================
        // TERRAIN HEIGHT
        // ========================================================

        [Header(Terrain Height)]

        _TerrainHeightMin
        (
            "Terrain Height Min",
            Float
        ) = 0

        _TerrainHeightMax
        (
            "Terrain Height Max",
            Float
        ) = 1


        // ========================================================
        // MOUNTAINS
        // ========================================================

        [Header(Mountains)]

        _MountainColor
        (
            "Mountain Color",
            Color
        ) = (0.35, 0.30, 0.25, 1)

        _MountainStart
        (
            "Mountain Start",
            Range(0, 1)
        ) = 0.45

        _MountainBlend
        (
            "Mountain Blend",
            Range(0.001, 1)
        ) = 0.1

        _MountainStrength
        (
            "Mountain Strength",
            Range(0, 1)
        ) = 1


        // ========================================================
        // SNOW
        // ========================================================

        [Header(Snow)]

        _SnowColor
        (
            "Snow Color",
            Color
        ) = (0.9, 0.9, 0.9, 1)

        _SnowStart
        (
            "Snow Start",
            Range(0, 1)
        ) = 0.8

        _SnowBlend
        (
            "Snow Blend",
            Range(0.001, 1)
        ) = 0.1

        _SnowStrength
        (
            "Snow Strength",
            Range(0, 1)
        ) = 1


        // ========================================================
        // OCEAN
        // ========================================================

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


        // ========================================================
        // OCEAN WAVES
        // ========================================================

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


        // ========================================================
        // SECONDARY WAVES
        // ========================================================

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


        // ========================================================
        // WAVE COLORING
        // ========================================================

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


        // ========================================================
        // COAST
        // ========================================================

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


        // ========================================================
        // INNER COAST
        // ========================================================

        [Header(Inner Coast)]

        _CoastInnerWidth
        (
            "Inner Coast Width",
            Range(0.001, 0.1)
        ) = 0.01

        _CoastInnerSoftness
        (
            "Inner Coast Softness",
            Range(0.001, 0.1)
        ) = 0.01

        _CoastLandBlend
        (
            "Land Coast Blend",
            Range(0, 1)
        ) = 0.65


        // ========================================================
        // LIGHTING
        // ========================================================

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
    }


    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }


        Pass
        {
            Name "ForwardLit"

            Tags
            {
                "LightMode" = "UniversalForward"
            }


            HLSLPROGRAM

            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"


            // ====================================================
            // TEXTURES
            // ====================================================

            TEXTURE2D(_LandOceanMask);
            SAMPLER(sampler_LandOceanMask);

            TEXTURE2D(_TerrainTexture);
            SAMPLER(sampler_TerrainTexture);

            TEXTURE2D(_NormalMap);
            SAMPLER(sampler_NormalMap);

            TEXTURE2D(_OceanNoise);
            SAMPLER(sampler_OceanNoise);

            TEXTURE2D(_CoastDistance);
            SAMPLER(sampler_CoastDistance);


            // ====================================================
            // MATERIAL
            // ====================================================

            CBUFFER_START(UnityPerMaterial)

                float4 _MountainColor;
                float4 _SnowColor;

                float4 _OceanColor;
                float4 _OceanDarkColor;
                float4 _OceanWaveColor;

                float4 _CoastColor;

                float _TerrainTextureStrength;
                float _TerrainTextureBrightness;

                float _TerrainHeightMin;
                float _TerrainHeightMax;

                float _MountainStart;
                float _MountainBlend;
                float _MountainStrength;

                float _SnowStart;
                float _SnowBlend;
                float _SnowStrength;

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

                float _CoastInnerWidth;
                float _CoastInnerSoftness;
                float _CoastLandBlend;

                float _NormalStrength;
                float _LightingStrength;

            CBUFFER_END


            // ====================================================
            // STRUCTS
            // ====================================================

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
            };


            // ====================================================
            // VERTEX
            // ====================================================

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
                    ) *
                    input.tangentOS.w;

                return output;
            }


            // ====================================================
            // MASK
            // ====================================================

            float SampleMask(
                float2 uv
            )
            {
                return SAMPLE_TEXTURE2D(
                    _LandOceanMask,
                    sampler_LandOceanMask,
                    uv
                ).r;
            }


            // ====================================================
            // TERRAIN HEIGHT
            // ====================================================

            float SampleTerrainHeight(
                float3 positionWS
            )
            {
                float heightRange =
                    max(
                        _TerrainHeightMax -
                        _TerrainHeightMin,
                        0.0001
                    );

                float normalizedHeight =
                    (
                        positionWS.y -
                        _TerrainHeightMin
                    )
                    /
                    heightRange;

                return saturate(
                    normalizedHeight
                );
            }


            // ====================================================
            // NORMAL MAP
            // ====================================================

            float3 SampleTerrainNormal(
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


            // ====================================================
            // TERRAIN TEXTURE
            // ====================================================

            float3 SampleTerrainTexture(
                float2 uv
            )
            {
                float3 terrain =
                    SAMPLE_TEXTURE2D(
                        _TerrainTexture,
                        sampler_TerrainTexture,
                        uv
                    ).rgb;

                terrain *=
                    _TerrainTextureBrightness;

                return terrain;
            }


            // ====================================================
            // BASE LAND COLOR
            // ====================================================

            float3 GetLandBiomeColor(
                float2 uv,
                float height
            )
            {
                float3 color =
                    float3(
                        1,
                        1,
                        1
                    );

                float mountain =
                    smoothstep(
                        _MountainStart -
                        _MountainBlend,

                        _MountainStart +
                        _MountainBlend,

                        height
                    );

                mountain *=
                    _MountainStrength;

                color =
                    lerp(
                        color,
                        color *
                        _MountainColor.rgb,
                        mountain
                    );

                float snow =
                    smoothstep(
                        _SnowStart -
                        _SnowBlend,

                        _SnowStart +
                        _SnowBlend,

                        height
                    );

                snow *=
                    _SnowStrength;

                color =
                    lerp(
                        color,
                        _SnowColor.rgb,
                        snow
                    );

                return color;
            }


            // ====================================================
            // OCEAN WAVE
            // ====================================================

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


            // ====================================================
            // OCEAN COLOR
            // ====================================================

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


            // ====================================================
            // INNER COAST
            // ====================================================

            float GetInnerCoastEffect(
                float2 uv
            )
            {
                float mask =
                    SampleMask(
                        uv
                    );

                float landAmount =
                    smoothstep(
                        0.5,
                        0.6,
                        mask
                    );

                if (
                    landAmount <=
                    0.001
                )
                {
                    return 0.0;
                }

                float2 uvDx =
                    ddx(uv);

                float2 uvDy =
                    ddy(uv);

                float2 stepX =
                    normalize(
                        uvDx
                    ) *
                    max(
                        length(uvDx),
                        0.000001
                    );

                float2 stepY =
                    normalize(
                        uvDy
                    ) *
                    max(
                        length(uvDy),
                        0.000001
                    );

                float width =
                    max(
                        _CoastInnerWidth,
                        0.0001
                    );

                float sampleStep =
                    max(
                        min(
                            length(stepX),
                            length(stepY)
                        ),
                        0.0001
                    );

                float sampleCount =
                    clamp(
                        ceil(
                            width /
                            sampleStep
                        ),
                        1.0,
                        8.0
                    );

                float coastFound =
                    0.0;

                for (
                    int i = 1;
                    i <= 8;
                    i++
                )
                {
                    if (
                        i >
                        (int)sampleCount
                    )
                    {
                        break;
                    }

                    float distance01 =
                        (float)i /
                        sampleCount;

                    float2 offsetX =
                        stepX *
                        (float)i;

                    float2 offsetY =
                        stepY *
                        (float)i;

                    float sampleLeft =
                        SAMPLE_TEXTURE2D(
                            _CoastDistance,
                            sampler_CoastDistance,
                            uv -
                            offsetX
                        ).r;

                    float sampleRight =
                        SAMPLE_TEXTURE2D(
                            _CoastDistance,
                            sampler_CoastDistance,
                            uv +
                            offsetX
                        ).r;

                    float sampleDown =
                        SAMPLE_TEXTURE2D(
                            _CoastDistance,
                            sampler_CoastDistance,
                            uv -
                            offsetY
                        ).r;

                    float sampleUp =
                        SAMPLE_TEXTURE2D(
                            _CoastDistance,
                            sampler_CoastDistance,
                            uv +
                            offsetY
                        ).r;

                    float leftCoast =
                        smoothstep(
                            0.75,
                            0.95,
                            sampleLeft
                        );

                    float rightCoast =
                        smoothstep(
                            0.75,
                            0.95,
                            sampleRight
                        );

                    float downCoast =
                        smoothstep(
                            0.75,
                            0.95,
                            sampleDown
                        );

                    float upCoast =
                        smoothstep(
                            0.75,
                            0.95,
                            sampleUp
                        );

                    float nearbyCoast =
                        max(
                            max(
                                leftCoast,
                                rightCoast
                            ),
                            max(
                                downCoast,
                                upCoast
                            )
                        );

                    float distanceFade =
                        1.0 -
                        smoothstep(
                            0.0,
                            1.0,
                            distance01
                        );

                    coastFound =
                        max(
                            coastFound,
                            nearbyCoast *
                            distanceFade
                        );
                }

                float softness =
                    max(
                        _CoastInnerSoftness,
                        0.0001
                    );

                coastFound =
                    smoothstep(
                        0.0,
                        softness,
                        coastFound
                    );

                return saturate(
                    coastFound *
                    landAmount
                );
            }


            // ====================================================
            // COAST RIPPLE
            // ====================================================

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


            // ====================================================
            // COAST COLOR CONTRAST
            // ====================================================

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


            // ====================================================
            // FRAGMENT
            // ====================================================

            half4 frag(
                Varyings input
            ) : SV_Target
            {
                // =================================================
                // HEIGHT / MASK
                // =================================================

                float height =
                    SampleTerrainHeight(
                        input.positionWS
                    );

                float mask =
                    SampleMask(
                        input.uv
                    );


                // =================================================
                // OCEAN
                // =================================================

                float3 oceanColor =
                    GetOceanColor(
                        input.uv
                    );


                // =================================================
                // INNER COAST
                // =================================================

                float innerCoast =
                    GetInnerCoastEffect(
                        input.uv
                    );

                float3 landBaseColor =
                    lerp(
                        float3(
                            1,
                            1,
                            1
                        ),

                        _CoastColor.rgb,

                        innerCoast
                    );

                float landBlend =
                    lerp(
                        1.0,
                        _CoastLandBlend,
                        innerCoast
                    );


                // =================================================
                // BIOME
                // =================================================

                float3 biomeColor =
                    GetLandBiomeColor(
                        input.uv,
                        height
                    );

                landBaseColor =
                    lerp(
                        landBaseColor,
                        biomeColor,
                        landBlend
                    );


                // =================================================
                // TERRAIN TEXTURE
                // =================================================

                float3 terrainTexture =
                    SampleTerrainTexture(
                        input.uv
                    );

                float3 landColor =
                    lerp(
                        landBaseColor,
                        landBaseColor *
                        terrainTexture,
                        _TerrainTextureStrength
                    );


                // =================================================
                // LAND / OCEAN
                // =================================================

                float3 terrainColor =
                    lerp(
                        oceanColor,
                        landColor,
                        mask
                    );


                // =================================================
                // OCEAN RIPPLE
                // =================================================

                float coastAmount =
                    GetCoastEffect(
                        input.uv
                    );

                coastAmount *=
                    1.0 -
                    mask;

                terrainColor =
                    ApplyCoastColor(
                        terrainColor,
                        coastAmount
                    );


                // =================================================
                // NORMAL MAP LIGHTING
                // =================================================

                float3 normalTS =
                    SampleTerrainNormal(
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


                // =================================================
                // LIGHTING
                // =================================================

                Light mainLight =
                    GetMainLight();

                float NdotL =
                    saturate(
                        dot(
                            normalWS,
                            mainLight.direction
                        )
                    );

                float3 diffuse =
                    terrainColor *
                    mainLight.color *
                    NdotL;

                float3 ambient =
                    terrainColor *
                    SampleSH(
                        normalWS
                    );

                float3 finalColor =
                    diffuse +
                    ambient;


                // =================================================
                // TERRAIN LIGHTING
                // =================================================

                finalColor *=
                    _LightingStrength;


                // =================================================
                // OUTPUT
                // =================================================

                return half4(
                    finalColor,
                    1
                );
            }


            ENDHLSL
        }
    }
}
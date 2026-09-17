Shader "Midas/WorldLandShader"
{
    Properties
    {
        [Header(Textures)]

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

        _CoastDistance
        (
            "Coast Distance",
            2D
        ) = "black" {}

        _NightTexture
        (
            "Night Texture",
            2D
        ) = "black" {}


        [Header(Terrain Texture)]

        _TerrainTextureStrength
        (
            "Texture Strength",
            Range(0, 1)
        ) = 1

        _TerrainTextureBrightness
        (
            "Brightness",
            Range(0, 2)
        ) = 1

        _TerrainTextureContrast
        (
            "Contrast",
            Range(0, 2)
        ) = 1

        _TerrainTextureSaturation
        (
            "Saturation",
            Range(0, 2)
        ) = 1

        _TerrainTextureBlur
        (
            "Blur",
            Range(0, 5)
        ) = 0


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

        _CoastColor
        (
            "Coast Color",
            Color
        ) = (0.35, 0.65, 0.75, 1)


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


        [Header(Day Night)]

        _DayNightTransition
        (
            "Day Night Feather",
            Float
        ) = 5

        _NightTextureStrength
        (
            "Night Texture Strength",
            Range(0, 1)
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

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS_SCREEN


            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"


            TEXTURE2D(_TerrainTexture);
            SAMPLER(sampler_TerrainTexture);

            TEXTURE2D(_NormalMap);
            SAMPLER(sampler_NormalMap);

            TEXTURE2D(_CoastDistance);
            SAMPLER(sampler_CoastDistance);

            TEXTURE2D(_NightTexture);
            SAMPLER(sampler_NightTexture);


            float4 _TerrainTexture_TexelSize;


            CBUFFER_START(UnityPerMaterial)

                float4 _MountainColor;
                float4 _SnowColor;
                float4 _CoastColor;

                float _TerrainTextureStrength;
                float _TerrainTextureBrightness;
                float _TerrainTextureContrast;
                float _TerrainTextureSaturation;
                float _TerrainTextureBlur;

                float _TerrainHeightMin;
                float _TerrainHeightMax;

                float _MountainStart;
                float _MountainBlend;
                float _MountainStrength;

                float _SnowStart;
                float _SnowBlend;
                float _SnowStrength;

                float _CoastInnerWidth;
                float _CoastInnerSoftness;
                float _CoastLandBlend;

                float _NormalStrength;
                float _LightingStrength;

                float _DayNightTransition;
                float _NightTextureStrength;

            CBUFFER_END


            float4 _DayNightPositionWS;
            float4 _DayNightDirectionWS;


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

                float4 shadowCoord : TEXCOORD5;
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
                    ) *
                    input.tangentOS.w;


                output.shadowCoord =
                    GetShadowCoord(
                        positionInputs
                    );


                return output;
            }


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


            float3 SampleTerrainTextureBlurred(
                float2 uv
            )
            {
                float blur =
                    _TerrainTextureBlur;


                if (blur <= 0.001)
                {
                    return SAMPLE_TEXTURE2D(
                        _TerrainTexture,
                        sampler_TerrainTexture,
                        uv
                    ).rgb;
                }


                float2 offset =
                    _TerrainTexture_TexelSize.xy *
                    blur *
                    4.0;


                float3 color =
                    float3(
                        0.0,
                        0.0,
                        0.0
                    );


                color +=
                    SAMPLE_TEXTURE2D(
                        _TerrainTexture,
                        sampler_TerrainTexture,
                        uv
                    ).rgb *
                    4.0;


                color +=
                    SAMPLE_TEXTURE2D(
                        _TerrainTexture,
                        sampler_TerrainTexture,
                        uv +
                        float2(
                            offset.x,
                            0.0
                        )
                    ).rgb *
                    2.0;


                color +=
                    SAMPLE_TEXTURE2D(
                        _TerrainTexture,
                        sampler_TerrainTexture,
                        uv -
                        float2(
                            offset.x,
                            0.0
                        )
                    ).rgb *
                    2.0;


                color +=
                    SAMPLE_TEXTURE2D(
                        _TerrainTexture,
                        sampler_TerrainTexture,
                        uv +
                        float2(
                            0.0,
                            offset.y
                        )
                    ).rgb *
                    2.0;


                color +=
                    SAMPLE_TEXTURE2D(
                        _TerrainTexture,
                        sampler_TerrainTexture,
                        uv -
                        float2(
                            0.0,
                            offset.y
                        )
                    ).rgb *
                    2.0;


                color +=
                    SAMPLE_TEXTURE2D(
                        _TerrainTexture,
                        sampler_TerrainTexture,
                        uv +
                        float2(
                            offset.x,
                            offset.y
                        )
                    ).rgb;


                color +=
                    SAMPLE_TEXTURE2D(
                        _TerrainTexture,
                        sampler_TerrainTexture,
                        uv +
                        float2(
                            offset.x,
                            -offset.y
                        )
                    ).rgb;


                color +=
                    SAMPLE_TEXTURE2D(
                        _TerrainTexture,
                        sampler_TerrainTexture,
                        uv +
                        float2(
                            -offset.x,
                            offset.y
                        )
                    ).rgb;


                color +=
                    SAMPLE_TEXTURE2D(
                        _TerrainTexture,
                        sampler_TerrainTexture,
                        uv -
                        float2(
                            offset.x,
                            offset.y
                        )
                    ).rgb;


                return color / 20.0;
            }


            float3 ProcessTerrainTexture(
                float2 uv
            )
            {
                float3 textureColor =
                    SampleTerrainTextureBlurred(
                        uv
                    );


                textureColor *=
                    _TerrainTextureBrightness;


                textureColor =
                    (
                        textureColor -
                        0.5
                    )
                    *
                    _TerrainTextureContrast
                    +
                    0.5;


                float luminance =
                    dot(
                        textureColor,
                        float3(
                            0.2126,
                            0.7152,
                            0.0722
                        )
                    );


                float3 grayscale =
                    float3(
                        luminance,
                        luminance,
                        luminance
                    );


                textureColor =
                    lerp(
                        grayscale,
                        textureColor,
                        _TerrainTextureSaturation
                    );


                return saturate(
                    textureColor
                );
            }


            float3 GetLandBiomeColor(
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


            float GetInnerCoastEffect(
                float2 uv
            )
            {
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
                    coastFound
                );
            }


            float GetDayNightBlend(
                float3 positionWS
            )
            {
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


            half4 frag(
                Varyings input
            ) : SV_Target
            {
                float height =
                    SampleTerrainHeight(
                        input.positionWS
                    );


                float innerCoast =
                    GetInnerCoastEffect(
                        input.uv
                    );


                float3 landBaseColor =
                    lerp(
                        float3(
                            1.0,
                            1.0,
                            1.0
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


                float3 biomeColor =
                    GetLandBiomeColor(
                        height
                    );


                landBaseColor =
                    lerp(
                        landBaseColor,
                        biomeColor,
                        landBlend
                    );


                float3 terrainTexture =
                    ProcessTerrainTexture(
                        input.uv
                    );


                float3 landColor =
                    lerp(
                        landBaseColor,
                        landBaseColor *
                        terrainTexture,
                        _TerrainTextureStrength
                    );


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


                Light mainLight =
                    GetMainLight(
                        input.shadowCoord
                    );


                float NdotL =
                    saturate(
                        dot(
                            normalWS,
                            mainLight.direction
                        )
                    );


                float shadowAttenuation =
                    mainLight.shadowAttenuation;


                float nightBlend =
                    GetDayNightBlend(
                        input.positionWS
                    );


                float dayBlend =
                    1.0 -
                    nightBlend;


                float3 diffuse =
                    landColor *
                    mainLight.color *
                    NdotL *
                    shadowAttenuation *
                    dayBlend;


                float3 ambient =
                    landColor *
                    SampleSH(
                        normalWS
                    ) *
                    dayBlend;


                float3 dayColor =
                    diffuse +
                    ambient;


                dayColor *=
                    _LightingStrength;


                float3 nightTexture =
                    SAMPLE_TEXTURE2D(
                        _NightTexture,
                        sampler_NightTexture,
                        input.uv
                    ).rgb;


                float3 nightColor =
                    lerp(
                        dayColor,
                        nightTexture,
                        _NightTextureStrength
                    );


                float3 finalColor =
                    lerp(
                        dayColor,
                        nightColor,
                        nightBlend
                    );


                return half4(
                    finalColor,
                    1
                );
            }


            ENDHLSL
        }
    }
}
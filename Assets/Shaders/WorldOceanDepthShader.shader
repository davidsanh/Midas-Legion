Shader "Midas/WorldOceanDepthShader"
{
    Properties
    {
        [Header(Textures)]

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


        [Header(Depth Colors)]

        _ShallowColor
        (
            "Shallow Color",
            Color
        ) = (0.08, 0.3, 0.4, 1)

        _MidColor
        (
            "Mid Color",
            Color
        ) = (0.03, 0.16, 0.28, 1)

        _DeepColor
        (
            "Deep Color",
            Color
        ) = (0.01, 0.04, 0.12, 1)


        [Header(Depth Height)]

        _ShallowHeight
        (
            "Shallow Height",
            Float
        ) = -1

        _MidHeight
        (
            "Mid Height",
            Float
        ) = -5

        _DeepHeight
        (
            "Deep Height",
            Float
        ) = -10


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
    }


    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"

            // Depth surface renders before the transparent ocean.
            "Queue" = "Geometry"
        }


        Pass
        {
            Name "ForwardLit"

            Tags
            {
                "LightMode" = "UniversalForward"
            }


            // Opaque depth surface.
            Blend One Zero

            // Write this surface into the depth buffer.
            ZWrite On

            ZTest LEqual

            Cull Back


            HLSLPROGRAM

            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"


            TEXTURE2D(_CoastDistance);
            SAMPLER(sampler_CoastDistance);

            TEXTURE2D(_NormalMap);
            SAMPLER(sampler_NormalMap);


            CBUFFER_START(UnityPerMaterial)

                float4 _ShallowColor;
                float4 _MidColor;
                float4 _DeepColor;

                float _ShallowHeight;
                float _MidHeight;
                float _DeepHeight;

                float4 _CoastColor;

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

            CBUFFER_END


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
                    )
                    *
                    input.tangentOS.w;


                output.shadowCoord =
                    TransformWorldToShadowCoord(
                        output.positionWS
                    );


                return output;
            }


            float3 GetDepthColor(
                float height
            )
            {
                float3 color;


                float shallowHeight =
                    _ShallowHeight;

                float midHeight =
                    _MidHeight;

                float deepHeight =
                    _DeepHeight;


                // Make sure the height values are ordered
                // correctly even if entered backwards.
                if (shallowHeight < midHeight)
                {
                    float temp =
                        shallowHeight;

                    shallowHeight =
                        midHeight;

                    midHeight =
                        temp;
                }


                if (midHeight < deepHeight)
                {
                    float temp =
                        midHeight;

                    midHeight =
                        deepHeight;

                    deepHeight =
                        temp;
                }


                if (shallowHeight <= midHeight)
                {
                    return _DeepColor.rgb;
                }


                if (midHeight <= deepHeight)
                {
                    return _DeepColor.rgb;
                }


                float shallowAmount =
                    smoothstep(
                        midHeight,
                        shallowHeight,
                        height
                    );


                float midAmount =
                    smoothstep(
                        deepHeight,
                        midHeight,
                        height
                    );


                float3 midToShallow =
                    lerp(
                        _DeepColor.rgb,
                        _MidColor.rgb,
                        midAmount
                    );


                color =
                    lerp(
                        midToShallow,
                        _ShallowColor.rgb,
                        shallowAmount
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


            half4 frag(
                Varyings input
            ) : SV_Target
            {
                // Use world-space Y as the bathymetry height.
                float height =
                    input.positionWS.y;


                float3 depthColor =
                    GetDepthColor(
                        height
                    );


                float coastAmount =
                    GetCoastEffect(
                        input.uv
                    );


                depthColor =
                    ApplyCoastColor(
                        depthColor,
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


                float3 diffuse =
                    depthColor *
                    mainLight.color *
                    NdotL;


                float3 ambient =
                    depthColor *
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


                return half4(
                    finalColor,
                    1.0
                );
            }


            ENDHLSL
        }
    }
}
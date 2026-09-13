Shader "Midas/CelestialShader"
{
    Properties
    {
        [MainTexture]
        _BaseMap("Albedo", 2D) = "white" {}

        [MainColor]
        _BaseColor("Albedo Color", Color) = (1,1,1,1)

        _BumpMap("Normal Map", 2D) = "bump" {}
        _BumpScale("Normal Strength", Range(0,2)) = 1


        [Header(Flame)]

        _FlameNoise("Flame Noise", 2D) = "white" {}

        _FlameColor("Flame Color", Color) = (1,0.3,0.05,1)

        _FlameScale("Flame Scale", Float) = 3

        _FlameSpeedX("Flame Speed X", Float) = 0.15

        _FlameSpeedY("Flame Speed Y", Float) = 0.35

        _FlameThreshold("Flame Threshold", Range(0,1)) = 0.5

        _FlameSoftness("Flame Softness", Range(0.001,1)) = 0.25

        _FlameOpacity("Flame Opacity", Range(0,1)) = 0.75

        _FlameStrength("Flame Emission", Range(0,10)) = 2


        [Header(Rim)]

        _RimNoise("Rim Noise", 2D) = "white" {}

        _RimColor("Rim Color", Color) = (1,0.5,0.1,1)

        _RimPower("Rim Power", Range(0.1,10)) = 3

        _RimStrength("Rim Strength", Range(0,10)) = 3

        _RimNoiseScale("Rim Noise Scale", Float) = 4

        _RimSpeedX("Rim Speed X", Float) = 0.1

        _RimSpeedY("Rim Speed Y", Float) = 0.2

        _RimNoiseInfluence("Rim Noise Influence", Range(0,1)) = 0.5

        _RimSoftness("Rim Softness", Range(0.001,1)) = 0.25


        [Header(Overall Glow)]

        _GlowColor("Glow Color", Color) = (1,0.5,0.1,1)

        _GlowStrength("Glow Strength", Range(0,10)) = 1


        [Header(Rendering)]

        _Cutoff("Alpha Cutoff", Range(0,1)) = 0.5
    }


    SubShader
    {
        Tags
        {
            "RenderType"="Opaque"
            "Queue"="Geometry"
            "RenderPipeline"="UniversalPipeline"
        }


        Pass
        {
            Name "ForwardLit"

            Tags
            {
                "LightMode"="UniversalForward"
            }


            HLSLPROGRAM

            #pragma vertex Vert

            #pragma fragment Frag

            #pragma multi_compile_fog

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _SHADOWS_SOFT


            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"


            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
            };


            struct Varyings
            {
                float4 positionCS : SV_POSITION;

                float3 positionWS : TEXCOORD0;

                float3 normalWS : TEXCOORD1;

                float4 tangentWS : TEXCOORD2;

                float2 uv : TEXCOORD3;

                float3 viewDirectionWS : TEXCOORD4;
            };


            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            TEXTURE2D(_BumpMap);
            SAMPLER(sampler_BumpMap);

            TEXTURE2D(_FlameNoise);
            SAMPLER(sampler_FlameNoise);

            TEXTURE2D(_RimNoise);
            SAMPLER(sampler_RimNoise);


            CBUFFER_START(UnityPerMaterial)

            float4 _BaseColor;

            float4 _FlameColor;

            float4 _RimColor;

            float4 _GlowColor;


            float _BumpScale;


            float _FlameScale;
            float _FlameSpeedX;
            float _FlameSpeedY;
            float _FlameThreshold;
            float _FlameSoftness;
            float _FlameOpacity;
            float _FlameStrength;


            float _RimPower;
            float _RimStrength;
            float _RimNoiseScale;
            float _RimSpeedX;
            float _RimSpeedY;
            float _RimNoiseInfluence;
            float _RimSoftness;


            float _GlowStrength;

            float _Cutoff;

            CBUFFER_END


            Varyings Vert(Attributes input)
            {
                Varyings output;


                VertexPositionInputs positionInputs =
                    GetVertexPositionInputs(
                        input.positionOS.xyz
                    );


                VertexNormalInputs normalInputs =
                    GetVertexNormalInputs(
                        input.normalOS,
                        input.tangentOS
                    );


                output.positionCS =
                    positionInputs.positionCS;


                output.positionWS =
                    positionInputs.positionWS;


                output.normalWS =
                    normalInputs.normalWS;


                output.tangentWS =
                    float4(
                        normalInputs.tangentWS.xyz,
                        input.tangentOS.w
                    );


                output.uv =
                    input.uv;


                output.viewDirectionWS =
                    GetWorldSpaceNormalizeViewDir(
                        positionInputs.positionWS
                    );


                return output;
            }


            float SampleFlameNoise(float2 uv)
            {
                float2 flameUV =
                    uv *
                    _FlameScale;


                flameUV.x +=
                    _Time.y *
                    _FlameSpeedX;


                flameUV.y +=
                    _Time.y *
                    _FlameSpeedY;


                float noise =
                    SAMPLE_TEXTURE2D(
                        _FlameNoise,
                        sampler_FlameNoise,
                        flameUV
                    ).r;


                return noise;
            }


            float SampleRimNoise(float2 uv)
            {
                float2 rimUV =
                    uv *
                    _RimNoiseScale;


                rimUV.x +=
                    _Time.y *
                    _RimSpeedX;


                rimUV.y +=
                    _Time.y *
                    _RimSpeedY;


                float noise =
                    SAMPLE_TEXTURE2D(
                        _RimNoise,
                        sampler_RimNoise,
                        rimUV
                    ).r;


                return noise;
            }


            float3 GetNormal(
                Varyings input
            )
            {
                float3 normalTS =
                    UnpackNormalScale(
                        SAMPLE_TEXTURE2D(
                            _BumpMap,
                            sampler_BumpMap,
                            input.uv
                        ),
                        _BumpScale
                    );


                float3 normalWS =
                    TransformTangentToWorld(
                        normalTS,
                        float3x3(
                            input.tangentWS.xyz,
                            cross(
                                input.normalWS,
                                input.tangentWS.xyz
                            ) *
                            input.tangentWS.w,
                            input.normalWS
                        )
                    );


                return normalize(normalWS);
            }


            half4 Frag(Varyings input)
                : SV_Target
            {
                float3 normalWS =
                    GetNormal(input);


                float3 viewDirectionWS =
                    normalize(
                        input.viewDirectionWS
                    );


                float3 albedo =
                    SAMPLE_TEXTURE2D(
                        _BaseMap,
                        sampler_BaseMap,
                        input.uv
                    ).rgb;


                albedo *=
                    _BaseColor.rgb;


                float3 finalColor =
                    albedo;


                float3 mainLightDirection =
                    normalize(
                        GetMainLight().direction
                    );


                Light mainLight =
                    GetMainLight();


                float NdotL =
                    saturate(
                        dot(
                            normalWS,
                            mainLightDirection
                        )
                    );


                float3 lighting =
                    mainLight.color *
                    NdotL;


                finalColor *=
                    lighting +
                    0.15;


                float flameNoise =
                    SampleFlameNoise(
                        input.uv
                    );


                float flameMask =
                    smoothstep(
                        _FlameThreshold -
                        _FlameSoftness,

                        _FlameThreshold +
                        _FlameSoftness,

                        flameNoise
                    );


                flameMask *=
                    _FlameOpacity;


                finalColor =
                    lerp(
                        finalColor,
                        finalColor +
                        _FlameColor.rgb *
                        _FlameStrength,
                        flameMask
                    );


                float fresnel =
                    1.0 -
                    saturate(
                        dot(
                            normalWS,
                            viewDirectionWS
                        )
                    );


                float rim =
                    pow(
                        fresnel,
                        _RimPower
                    );


                float rimNoise =
                    SampleRimNoise(
                        input.uv
                    );


                float noisyRim =
                    lerp(
                        1.0,
                        rimNoise,
                        _RimNoiseInfluence
                    );


                float rimMask =
                    rim *
                    noisyRim;


                rimMask =
                    smoothstep(
                        1.0 -
                        _RimSoftness,

                        1.0,

                        rimMask
                    );


                finalColor +=
                    _RimColor.rgb *
                    rimMask *
                    _RimStrength;


                float glow =
                    fresnel *
                    _GlowStrength;


                finalColor +=
                    _GlowColor.rgb *
                    glow;


                return half4(
                    finalColor,
                    1.0
                );
            }

            ENDHLSL
        }


        Pass
        {
            Name "ShadowCaster"

            Tags
            {
                "LightMode"="ShadowCaster"
            }


            HLSLPROGRAM

            #pragma vertex ShadowVert

            #pragma fragment ShadowFrag


            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"


            struct Attributes
            {
                float4 positionOS : POSITION;
            };


            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };


            Varyings ShadowVert(
                Attributes input
            )
            {
                Varyings output;

                output.positionCS =
                    TransformObjectToHClip(
                        input.positionOS.xyz
                    );

                return output;
            }


            half4 ShadowFrag(
                Varyings input
            ) : SV_Target
            {
                return 0;
            }

            ENDHLSL
        }
    }
}
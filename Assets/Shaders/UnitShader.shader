Shader "Midas/Unit Shader"
{
    Properties
    {
        [Header(Texture 1)]

        _Texture01("Texture 1", 2D) = "white" {}

        [Normal]
        _Normal01("Normal 1", 2D) = "bump" {}


        [Header(Texture 2)]

        _Texture02("Texture 2", 2D) = "white" {}

        [Normal]
        _Normal02("Normal 2", 2D) = "bump" {}


        [Header(Color)]

        _BaseColor("Color Tint", Color) = (1, 1, 1, 1)


        [Header(Texture Style)]

        _Brightness("Brightness", Range(0, 2)) = 1
        _Contrast("Contrast", Range(0, 2)) = 1
        _Saturation("Saturation", Range(0, 2)) = 1
        _HueShift("Hue Shift", Range(-1, 1)) = 0


        [Header(Color Balance)]

        _RedBalance("Red Balance", Range(0, 2)) = 1
        _GreenBalance("Green Balance", Range(0, 2)) = 1
        _BlueBalance("Blue Balance", Range(0, 2)) = 1


        [Header(Normal)]

        _NormalStrength("Normal Strength", Range(0, 2)) = 1


        [Header(Material)]

        _Metallic("Metallic", Range(0, 1)) = 0
        _Smoothness("Smoothness", Range(0, 1)) = 0.35
    }


    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        LOD 300


        Pass
        {
            Name "ForwardLit"

            Tags
            {
                "LightMode" = "UniversalForward"
            }

            HLSLPROGRAM

            #pragma vertex Vert
            #pragma fragment Frag

            #pragma target 3.5

            #pragma multi_compile_fog

            #pragma multi_compile_fragment _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN

            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS

            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH


            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"


            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;

                float4 color : COLOR;
            };


            struct Varyings
            {
                float4 positionHCS : SV_POSITION;

                float2 uv : TEXCOORD0;

                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;

                float4 tangentWS : TEXCOORD3;

                float4 color : COLOR;
            };


            TEXTURE2D(_Texture01);
            SAMPLER(sampler_Texture01);

            TEXTURE2D(_Texture02);
            SAMPLER(sampler_Texture02);

            TEXTURE2D(_Normal01);
            SAMPLER(sampler_Normal01);

            TEXTURE2D(_Normal02);
            SAMPLER(sampler_Normal02);


            CBUFFER_START(UnityPerMaterial)

                float4 _Texture01_ST;

                float4 _BaseColor;

                float _Brightness;
                float _Contrast;
                float _Saturation;
                float _HueShift;

                float _RedBalance;
                float _GreenBalance;
                float _BlueBalance;

                float _NormalStrength;

                float _Metallic;
                float _Smoothness;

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


                output.positionHCS =
                    positionInputs.positionCS;


                output.positionWS =
                    positionInputs.positionWS;


                output.normalWS =
                    normalInputs.normalWS;


                output.tangentWS =
                    float4(
                        normalInputs.tangentWS,
                        input.tangentOS.w * GetOddNegativeScale()
                    );


                output.uv =
                    TRANSFORM_TEX(
                        input.uv,
                        _Texture01
                    );


                output.color =
                    input.color;


                return output;
            }


            float3 RGBToHSV(float3 color)
            {
                float4 K =
                    float4(
                        0.0,
                        -1.0 / 3.0,
                        2.0 / 3.0,
                        -1.0
                    );


                float4 P =
                    lerp(
                        float4(color.bg, K.wz),
                        float4(color.gb, K.xy),
                        step(color.b, color.g)
                    );


                float4 Q =
                    lerp(
                        float4(P.xyw, color.r),
                        float4(color.r, P.yzx),
                        step(P.x, color.r)
                    );


                float D =
                    Q.x -
                    min(Q.w, Q.y);


                float E =
                    1e-10;


                return float3(
                    abs(
                        Q.z +
                        (Q.w - Q.y) /
                        (6.0 * D + E)
                    ),

                    D /
                    (Q.x + E),

                    Q.x
                );
            }


            float3 HSVToRGB(float3 color)
            {
                float3 P =
                    abs(
                        frac(
                            color.xxx +
                            float3(
                                0.0,
                                2.0 / 3.0,
                                1.0 / 3.0
                            )
                        )
                        * 6.0
                        - 3.0
                    );


                return color.z *
                    lerp(
                        float3(
                            1.0,
                            1.0,
                            1.0
                        ),

                        saturate(P - 1.0),

                        color.y
                    );
            }


            float3 ApplyStyle(float3 color)
            {
                color *=
                    _BaseColor.rgb;


                color *=
                    float3(
                        _RedBalance,
                        _GreenBalance,
                        _BlueBalance
                    );


                color *=
                    _Brightness;


                color =
                    (color - 0.5) *
                    _Contrast +
                    0.5;


                float3 hsv =
                    RGBToHSV(
                        saturate(color)
                    );


                hsv.x =
                    frac(
                        hsv.x +
                        _HueShift
                    );


                hsv.y *=
                    _Saturation;


                color =
                    HSVToRGB(hsv);


                return saturate(color);
            }


            float3 BuildWorldNormal(
                float3 normalTS,
                float3 normalWS,
                float4 tangentWS
            )
            {
                float3 tangent =
                    normalize(
                        tangentWS.xyz
                    );


                float3 bitangent =
                    normalize(
                        cross(
                            normalWS,
                            tangent
                        )
                        * tangentWS.w
                    );


                float3x3 tangentToWorld =
                    float3x3(
                        tangent,
                        bitangent,
                        normalize(normalWS)
                    );


                return normalize(
                    TransformTangentToWorld(
                        normalTS,
                        tangentToWorld
                    )
                );
            }


            half4 Frag(Varyings input) : SV_Target
            {
                // The unit mesh paints Texture 1 red and Texture 2 green.
                float texture1Weight =
                    saturate(
                        input.color.r
                    );


                float texture2Weight =
                    saturate(
                        input.color.g
                    );


                float totalWeight =
                    texture1Weight +
                    texture2Weight;


                if (totalWeight < 0.001)
                {
                    texture1Weight = 1.0;
                    texture2Weight = 0.0;
                }
                else
                {
                    texture1Weight /=
                        totalWeight;

                    texture2Weight /=
                        totalWeight;
                }


                float4 texture01 =
                    SAMPLE_TEXTURE2D(
                        _Texture01,
                        sampler_Texture01,
                        input.uv
                    );


                float4 texture02 =
                    SAMPLE_TEXTURE2D(
                        _Texture02,
                        sampler_Texture02,
                        input.uv
                    );


                float3 albedo =
                    texture01.rgb *
                    texture1Weight;


                albedo +=
                    texture02.rgb *
                    texture2Weight;


                albedo =
                    ApplyStyle(albedo);


                float3 normal01 =
                    UnpackNormalScale(
                        SAMPLE_TEXTURE2D(
                            _Normal01,
                            sampler_Normal01,
                            input.uv
                        ),
                        _NormalStrength
                    );


                float3 normal02 =
                    UnpackNormalScale(
                        SAMPLE_TEXTURE2D(
                            _Normal02,
                            sampler_Normal02,
                            input.uv
                        ),
                        _NormalStrength
                    );


                float3 normalTS =
                    normal01 *
                    texture1Weight;


                normalTS +=
                    normal02 *
                    texture2Weight;


                float normalLength =
                    length(normalTS);


                if (normalLength < 0.001)
                {
                    normalTS =
                        float3(
                            0.0,
                            0.0,
                            1.0
                        );
                }
                else
                {
                    normalTS =
                        normalize(normalTS);
                }


                float3 normalWS =
                    BuildWorldNormal(
                        normalTS,
                        input.normalWS,
                        input.tangentWS
                    );


                InputData inputData =
                    (InputData)0;


                inputData.positionWS =
                    input.positionWS;


                inputData.normalWS =
                    normalWS;


                inputData.viewDirectionWS =
                    normalize(
                        GetWorldSpaceViewDir(
                            input.positionWS
                        )
                    );


                inputData.normalizedScreenSpaceUV =
                    GetNormalizedScreenSpaceUV(
                        input.positionHCS
                    );


                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    inputData.shadowCoord = ComputeScreenPos(TransformWorldToHClip(input.positionWS));
                #else
                    inputData.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                #endif
                // Dynamic units receive ambient/probe lighting rather than lightmaps.
                inputData.bakedGI = SampleSH(normalWS);
                inputData.shadowMask = half4(1, 1, 1, 1);
                inputData.fogCoord = ComputeFogFactor(TransformWorldToHClip(input.positionWS).z);


                SurfaceData surfaceData =
                    (SurfaceData)0;


                surfaceData.albedo =
                    albedo;


                surfaceData.metallic =
                    _Metallic;


                surfaceData.smoothness =
                    _Smoothness;


                surfaceData.normalTS =
                    normalTS;


                surfaceData.occlusion =
                    1.0;


                surfaceData.emission =
                    float3(
                        0.0,
                        0.0,
                        0.0
                    );


                surfaceData.alpha =
                    1.0;


                half4 color =
                    UniversalFragmentPBR(
                        inputData,
                        surfaceData
                    );


                color.rgb =
                    MixFog(
                        color.rgb,
                        inputData.fogCoord
                    );


                return color;
            }

            ENDHLSL
        }


        // The unit-only marker occlusion buffer needs positions, not the full
        // lighting shader. Skinned mesh deformation is supplied by the renderer.
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            HLSLPROGRAM
            #pragma vertex UnitDepthVert
            #pragma fragment UnitDepthFrag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct UnitDepthAttributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct UnitDepthVaryings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            UnitDepthVaryings UnitDepthVert(UnitDepthAttributes input)
            {
                UnitDepthVaryings output = (UnitDepthVaryings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }
            half4 UnitDepthFrag(UnitDepthVaryings input) : SV_Target { return 0; }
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
            ColorMask 0

            HLSLPROGRAM

            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment

            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW


            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"


            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };


            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };


            float3 _LightDirection;


            Varyings ShadowPassVertex(
                Attributes input
            )
            {
                Varyings output;


                float3 positionWS =
                    TransformObjectToWorld(
                        input.positionOS.xyz
                    );


                float3 normalWS =
                    TransformObjectToWorldNormal(
                        input.normalOS
                    );


                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)

                    float3 lightDirectionWS =
                        normalize(
                            _LightPosition.xyz -
                            positionWS
                        );

                #else

                    float3 lightDirectionWS =
                        _LightDirection;

                #endif


                float4 positionCS =
                    TransformWorldToHClip(
                        ApplyShadowBias(
                            positionWS,
                            normalWS,
                            lightDirectionWS
                        )
                    );


                #if UNITY_REVERSED_Z

                    positionCS.z =
                        min(
                            positionCS.z,
                            positionCS.w *
                            UNITY_NEAR_CLIP_VALUE
                        );

                #else

                    positionCS.z =
                        max(
                            positionCS.z,
                            positionCS.w *
                            UNITY_NEAR_CLIP_VALUE
                        );

                #endif


                output.positionCS =
                    positionCS;


                return output;
            }


            half4 ShadowPassFragment(
                Varyings input
            ) : SV_TARGET
            {
                return 0;
            }

            ENDHLSL
        }
    }


    FallBack "Universal Render Pipeline/Lit"
}

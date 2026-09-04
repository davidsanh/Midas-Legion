Shader "Custom/World Reveal Mask"
{
    Properties
    {
        // ========================================================
        // MAIN HIDDEN COLOR
        // ========================================================

        _MainColor
        (
            "Main Color",
            Color
        ) = (0.03, 0.05, 0.08, 1)
    }


    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
        }


        // ========================================================
        // PASS 0
        // REVEAL MASK
        // ========================================================

        Pass
        {
            Name "Reveal Mask"

            ZWrite Off
            ZTest Always
            Cull Off

            Blend One Zero


            HLSLPROGRAM

            #pragma vertex RevealMaskVertex
            #pragma fragment RevealMaskFragment


            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"


            // ====================================================
            // PROPERTIES
            // ====================================================

            float _Reveal;


            // ====================================================
            // INPUT
            // ====================================================

            struct RevealMaskAttributes
            {
                float3 positionOS : POSITION;

                float4 color : COLOR;
            };


            struct RevealMaskVaryings
            {
                float4 positionCS : SV_POSITION;

                float4 color : COLOR;

                float3 worldPosition : TEXCOORD0;
            };


            // ====================================================
            // VERTEX
            // ====================================================

            RevealMaskVaryings RevealMaskVertex(
                RevealMaskAttributes input
            )
            {
                RevealMaskVaryings output;


                float3 worldPosition =
                    TransformObjectToWorld(
                        input.positionOS
                    );


                output.positionCS =
                    TransformWorldToHClip(
                        worldPosition
                    );


                output.worldPosition =
                    worldPosition;


                output.color =
                    input.color;


                return output;
            }


            // ====================================================
            // FRAGMENT
            // ====================================================

            half4 RevealMaskFragment(
                RevealMaskVaryings input
            ) : SV_Target
            {
                float border =
                    input.color.a;


                float visibility =
                    border *
                    _Reveal;


                return half4(
                    visibility,
                    visibility,
                    visibility,
                    1.0
                );
            }


            ENDHLSL
        }


        // ========================================================
        // PASS 1
        // WORLD REVEAL COMPOSITE
        // ========================================================

        Pass
        {
            Name "World Reveal Composite"

            ZWrite Off
            ZTest Always
            Cull Off

            Blend One Zero


            HLSLPROGRAM

            #pragma vertex RevealCompositeVertex
            #pragma fragment RevealCompositeFragment


            // ====================================================
            // URP
            // ====================================================

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"


            // ====================================================
            // FOG
            // ====================================================

            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"


            // ====================================================
            // MASK
            // ====================================================

            TEXTURE2D_X(_RevealMaskTexture);


            // ====================================================
            // CAMERA DEPTH
            // ====================================================

            TEXTURE2D_X(_CameraDepthTexture);


            // ====================================================
            // MAIN COLOR
            // ====================================================

            float4 _MainColor;


            // ====================================================
            // VERTEX
            // ====================================================

            struct RevealCompositeAttributes
            {
                uint vertexID : SV_VertexID;
            };


            struct RevealCompositeVaryings
            {
                float4 positionCS : SV_POSITION;

                float2 uv : TEXCOORD0;
            };


            RevealCompositeVaryings RevealCompositeVertex(
                RevealCompositeAttributes input
            )
            {
                RevealCompositeVaryings output;


                output.positionCS =
                    GetFullScreenTriangleVertexPosition(
                        input.vertexID
                    );


                output.uv =
                    GetFullScreenTriangleTexCoord(
                        input.vertexID
                    );


                return output;
            }


            // ====================================================
            // DEPTH
            // ====================================================

            float SampleSceneDepth(
                float2 uv
            )
            {
                return SAMPLE_TEXTURE2D_X(
                    _CameraDepthTexture,
                    sampler_PointClamp,
                    uv
                ).r;
            }


            // ====================================================
            // WORLD POSITION
            // ====================================================

            float3 ReconstructWorldPosition(
                float2 uv,
                float depth
            )
            {
                #if UNITY_REVERSED_Z

                    float rawDepth =
                        depth;

                #else

                    float rawDepth =
                        lerp(
                            UNITY_NEAR_CLIP_VALUE,
                            1.0,
                            depth
                        );

                #endif


                return ComputeWorldSpacePosition(
                    uv,
                    rawDepth,
                    UNITY_MATRIX_I_VP
                );
            }


            // ====================================================
            // FRAGMENT
            // ====================================================

            half4 RevealCompositeFragment(
                RevealCompositeVaryings input
            ) : SV_Target
            {
                // =================================================
                // ORIGINAL CAMERA
                // =================================================

                float4 sceneColor =
                    SAMPLE_TEXTURE2D_X(
                        _BlitTexture,
                        sampler_PointClamp,
                        input.uv
                    );


                // =================================================
                // REVEAL MASK
                // =================================================

                float reveal =
                    SAMPLE_TEXTURE2D_X(
                        _RevealMaskTexture,
                        sampler_PointClamp,
                        input.uv
                    ).r;


                reveal =
                    saturate(
                        reveal
                    );


                // =================================================
                // DEPTH
                // =================================================

                float depth =
                    SampleSceneDepth(
                        input.uv
                    );


                // =================================================
                // SKYBOX DETECTION
                // =================================================

                bool isSky;


                #if UNITY_REVERSED_Z

                    isSky =
                        depth <
                        0.0001;

                #else

                    isSky =
                        depth >
                        0.9999;

                #endif


                // =================================================
                // SKYBOX
                // =================================================
                //
                // The World Reveal effect does not modify the
                // skybox.
                //
                // =================================================

                if (isSky)
                {
                    return sceneColor;
                }


                // =================================================
                // WORLD POSITION
                // =================================================

                float3 worldPosition =
                    ReconstructWorldPosition(
                        input.uv,
                        depth
                    );


                // =================================================
                // MAIN COLOR
                // =================================================

                float3 hiddenColor =
                    _MainColor.rgb;


                // =================================================
                // FOG
                // =================================================

                float4 fogPositionCS =
                    TransformWorldToHClip(
                        worldPosition
                    );


                float fogFactor =
                    ComputeFogFactor(
                        fogPositionCS.z
                    );


                hiddenColor =
                    MixFog(
                        hiddenColor,
                        fogFactor
                    );


                // =================================================
                // FINAL REVEAL
                // =================================================

                float3 finalColor =
                    lerp(
                        hiddenColor,
                        sceneColor.rgb,
                        reveal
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
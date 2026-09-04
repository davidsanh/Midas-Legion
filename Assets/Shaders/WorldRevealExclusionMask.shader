Shader "Hidden/World Reveal Exclusion Mask"
{
    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
        }


        Pass
        {
            Name "World Reveal Exclusion Mask"

            ZWrite Off

            // Respect the already-rendered camera depth.
            ZTest LEqual

            Cull Back

            Blend One Zero


            HLSLPROGRAM

            #pragma vertex ExclusionVertex
            #pragma fragment ExclusionFragment


            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"


            // ====================================================
            // VERTEX
            // ====================================================

            struct Attributes
            {
                float3 positionOS : POSITION;
            };


            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };


            Varyings ExclusionVertex(
                Attributes input
            )
            {
                Varyings output;


                float3 worldPosition =
                    TransformObjectToWorld(
                        input.positionOS
                    );


                output.positionCS =
                    TransformWorldToHClip(
                        worldPosition
                    );


                return output;
            }


            // ====================================================
            // FRAGMENT
            // ====================================================

            half4 ExclusionFragment(
                Varyings input
            ) : SV_Target
            {
                // White = excluded.
                return half4(
                    1,
                    1,
                    1,
                    1
                );
            }


            ENDHLSL
        }
    }
}
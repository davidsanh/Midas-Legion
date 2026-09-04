Shader "Midas/Always On Top Unlit"
{
    Properties
    {
        _BaseMap ("Texture", 2D) = "white" {}

        _BaseColor ("Color", Color) = (1,1,1,1)

        _Transparency ("Transparency", Range(0,1)) = 1
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
        }

        // ========================================================
        // ALWAYS RENDER IN FRONT
        // ========================================================

        ZWrite Off
        ZTest Always
        Cull Off

        // ========================================================
        // TRANSPARENCY
        // ========================================================

        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Name "AlwaysOnTopUnlit"

            Tags
            {
                "LightMode" = "UniversalForward"
            }

            HLSLPROGRAM

            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            // ====================================================
            // MATERIAL
            // ====================================================

            CBUFFER_START(UnityPerMaterial)

                float4 _BaseColor;
                float _Transparency;

            CBUFFER_END


            // ====================================================
            // TEXTURE
            // ====================================================

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);


            // ====================================================
            // VERTEX
            // ====================================================

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                float4 color      : COLOR;
            };


            // ====================================================
            // FRAGMENT INPUT
            // ====================================================

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv          : TEXCOORD0;
                float4 color       : COLOR;
            };


            // ====================================================
            // VERTEX
            // ====================================================

            Varyings vert(
                Attributes input
            )
            {
                Varyings output;


                output.positionHCS =
                    TransformObjectToHClip(
                        input.positionOS.xyz
                    );


                output.uv =
                    input.uv;


                output.color =
                    input.color;


                return output;
            }


            // ====================================================
            // FRAGMENT
            // ====================================================

            half4 frag(
                Varyings input
            ) : SV_Target
            {
                // ------------------------------------------------
                // SAMPLE TEXTURE
                // ------------------------------------------------

                half4 textureColor =
                    SAMPLE_TEXTURE2D(
                        _BaseMap,
                        sampler_BaseMap,
                        input.uv
                    );


                // ------------------------------------------------
                // COLOR
                // ------------------------------------------------

                half4 finalColor =
                    textureColor *
                    _BaseColor;


                // ------------------------------------------------
                // PARTICLE SYSTEM COLOR
                // ------------------------------------------------

                finalColor *=
                    input.color;


                // ------------------------------------------------
                // GLOBAL TRANSPARENCY
                // ------------------------------------------------

                finalColor.a *=
                    _Transparency;


                return finalColor;
            }

            ENDHLSL
        }
    }
}
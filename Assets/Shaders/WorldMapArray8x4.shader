Shader "Midas/World Map Array 8x4"
{
    Properties
    {
        [NoScaleOffset] _Atlas("World map (north-west first)", 2DArray) = "" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma require 2darray
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D_ARRAY(_Atlas);
            SAMPLER(sampler_Atlas);

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(float3 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(positionOS);
                output.uv = uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 grid = saturate(input.uv) * float2(8, 4);
                // Derivatives before wrapping keep mip selection continuous across tile edges.
                float2 dx = ddx(grid);
                float2 dy = ddy(grid);
                float2 cell = min(floor(grid), float2(7, 3));
                float slice = (3 - cell.y) * 8 + cell.x;
                return SAMPLE_TEXTURE2D_ARRAY_GRAD(_Atlas, sampler_Atlas, grid - cell, slice, dx, dy);
            }
            ENDHLSL
        }
    }
}

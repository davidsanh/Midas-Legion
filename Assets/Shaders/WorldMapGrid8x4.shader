Shader "Midas/World Map Grid 8x4"
{
    Properties
    {
        [Header(Top Row)]
        [NoScaleOffset] _TileR1C1 ("Column 1", 2D) = "white" {}
        [NoScaleOffset] _TileR1C2 ("Column 2", 2D) = "white" {}
        [NoScaleOffset] _TileR1C3 ("Column 3", 2D) = "white" {}
        [NoScaleOffset] _TileR1C4 ("Column 4", 2D) = "white" {}
        [NoScaleOffset] _TileR1C5 ("Column 5", 2D) = "white" {}
        [NoScaleOffset] _TileR1C6 ("Column 6", 2D) = "white" {}
        [NoScaleOffset] _TileR1C7 ("Column 7", 2D) = "white" {}
        [NoScaleOffset] _TileR1C8 ("Column 8", 2D) = "white" {}
        [Header(Row 2)]
        [NoScaleOffset] _TileR2C1 ("Column 1", 2D) = "white" {}
        [NoScaleOffset] _TileR2C2 ("Column 2", 2D) = "white" {}
        [NoScaleOffset] _TileR2C3 ("Column 3", 2D) = "white" {}
        [NoScaleOffset] _TileR2C4 ("Column 4", 2D) = "white" {}
        [NoScaleOffset] _TileR2C5 ("Column 5", 2D) = "white" {}
        [NoScaleOffset] _TileR2C6 ("Column 6", 2D) = "white" {}
        [NoScaleOffset] _TileR2C7 ("Column 7", 2D) = "white" {}
        [NoScaleOffset] _TileR2C8 ("Column 8", 2D) = "white" {}
        [Header(Row 3)]
        [NoScaleOffset] _TileR3C1 ("Column 1", 2D) = "white" {}
        [NoScaleOffset] _TileR3C2 ("Column 2", 2D) = "white" {}
        [NoScaleOffset] _TileR3C3 ("Column 3", 2D) = "white" {}
        [NoScaleOffset] _TileR3C4 ("Column 4", 2D) = "white" {}
        [NoScaleOffset] _TileR3C5 ("Column 5", 2D) = "white" {}
        [NoScaleOffset] _TileR3C6 ("Column 6", 2D) = "white" {}
        [NoScaleOffset] _TileR3C7 ("Column 7", 2D) = "white" {}
        [NoScaleOffset] _TileR3C8 ("Column 8", 2D) = "white" {}
        [Header(Bottom Row)]
        [NoScaleOffset] _TileR4C1 ("Column 1", 2D) = "white" {}
        [NoScaleOffset] _TileR4C2 ("Column 2", 2D) = "white" {}
        [NoScaleOffset] _TileR4C3 ("Column 3", 2D) = "white" {}
        [NoScaleOffset] _TileR4C4 ("Column 4", 2D) = "white" {}
        [NoScaleOffset] _TileR4C5 ("Column 5", 2D) = "white" {}
        [NoScaleOffset] _TileR4C6 ("Column 6", 2D) = "white" {}
        [NoScaleOffset] _TileR4C7 ("Column 7", 2D) = "white" {}
        [NoScaleOffset] _TileR4C8 ("Column 8", 2D) = "white" {}
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            // All tiles share URP's clamp sampler to avoid the hardware sampler limit.
            TEXTURE2D(_TileR1C1);
            TEXTURE2D(_TileR1C2);
            TEXTURE2D(_TileR1C3);
            TEXTURE2D(_TileR1C4);
            TEXTURE2D(_TileR1C5);
            TEXTURE2D(_TileR1C6);
            TEXTURE2D(_TileR1C7);
            TEXTURE2D(_TileR1C8);
            TEXTURE2D(_TileR2C1);
            TEXTURE2D(_TileR2C2);
            TEXTURE2D(_TileR2C3);
            TEXTURE2D(_TileR2C4);
            TEXTURE2D(_TileR2C5);
            TEXTURE2D(_TileR2C6);
            TEXTURE2D(_TileR2C7);
            TEXTURE2D(_TileR2C8);
            TEXTURE2D(_TileR3C1);
            TEXTURE2D(_TileR3C2);
            TEXTURE2D(_TileR3C3);
            TEXTURE2D(_TileR3C4);
            TEXTURE2D(_TileR3C5);
            TEXTURE2D(_TileR3C6);
            TEXTURE2D(_TileR3C7);
            TEXTURE2D(_TileR3C8);
            TEXTURE2D(_TileR4C1);
            TEXTURE2D(_TileR4C2);
            TEXTURE2D(_TileR4C3);
            TEXTURE2D(_TileR4C4);
            TEXTURE2D(_TileR4C5);
            TEXTURE2D(_TileR4C6);
            TEXTURE2D(_TileR4C7);
            TEXTURE2D(_TileR4C8);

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

            #define READ_TILE(tex) SAMPLE_TEXTURE2D_GRAD(tex, sampler_LinearClamp, localUV, dx, dy)

            half4 Frag(Varyings input) : SV_Target
            {
                float2 grid = saturate(input.uv) * float2(8, 4);
                // Keep UV 1 on the last tile's outer edge.
                int2 cell = min(int2(grid), int2(7, 3));
                float2 localUV = grid - cell;
                // Continuous gradients keep mip selection stable across tile boundaries.
                float2 dx = ddx(grid);
                float2 dy = ddy(grid);
                int index = (3 - cell.y) * 8 + cell.x;
                switch (index)
                {
                    case 0: return READ_TILE(_TileR1C1);
                    case 1: return READ_TILE(_TileR1C2);
                    case 2: return READ_TILE(_TileR1C3);
                    case 3: return READ_TILE(_TileR1C4);
                    case 4: return READ_TILE(_TileR1C5);
                    case 5: return READ_TILE(_TileR1C6);
                    case 6: return READ_TILE(_TileR1C7);
                    case 7: return READ_TILE(_TileR1C8);
                    case 8: return READ_TILE(_TileR2C1);
                    case 9: return READ_TILE(_TileR2C2);
                    case 10: return READ_TILE(_TileR2C3);
                    case 11: return READ_TILE(_TileR2C4);
                    case 12: return READ_TILE(_TileR2C5);
                    case 13: return READ_TILE(_TileR2C6);
                    case 14: return READ_TILE(_TileR2C7);
                    case 15: return READ_TILE(_TileR2C8);
                    case 16: return READ_TILE(_TileR3C1);
                    case 17: return READ_TILE(_TileR3C2);
                    case 18: return READ_TILE(_TileR3C3);
                    case 19: return READ_TILE(_TileR3C4);
                    case 20: return READ_TILE(_TileR3C5);
                    case 21: return READ_TILE(_TileR3C6);
                    case 22: return READ_TILE(_TileR3C7);
                    case 23: return READ_TILE(_TileR3C8);
                    case 24: return READ_TILE(_TileR4C1);
                    case 25: return READ_TILE(_TileR4C2);
                    case 26: return READ_TILE(_TileR4C3);
                    case 27: return READ_TILE(_TileR4C4);
                    case 28: return READ_TILE(_TileR4C5);
                    case 29: return READ_TILE(_TileR4C6);
                    case 30: return READ_TILE(_TileR4C7);
                    case 31: return READ_TILE(_TileR4C8);
                    default: return half4(1, 1, 1, 1);
                }
            }
            ENDHLSL
        }
    }
}

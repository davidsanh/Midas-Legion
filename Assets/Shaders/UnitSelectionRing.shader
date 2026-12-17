Shader "Midas/Unit Selection Ring"
{
    Properties
    {
        [MainTexture] _BaseMap ("Ring Texture", 2D) = "white" {}
        [MainColor] _BaseColor ("Ring Color", Color) = (1, 1, 1, 1)
        _OutlinePixels ("Black Outline Width (Texels)", Range(0, 5)) = 2
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Name "Selection Ring"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _BaseMap_TexelSize;
                half4 _BaseColor;
                float _OutlinePixels;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half opacity : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.opacity = input.color.a * _BaseColor.a;
                return output;
            }

            half RingAlpha(float2 uv)
            {
                return SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).a;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                float2 step = _BaseMap_TexelSize.xy * _OutlinePixels;
                float2 x = float2(step.x, 0);
                float2 y = float2(0, step.y);
                float2 diagonal = step * 0.7071;
                float2 otherDiagonal = float2(diagonal.x, -diagonal.y);

                half source = RingAlpha(uv);
                half dilated = max(source, max(RingAlpha(uv + x), RingAlpha(uv - x)));
                dilated = max(dilated, max(RingAlpha(uv + y), RingAlpha(uv - y)));
                dilated = max(dilated, max(RingAlpha(uv + diagonal), RingAlpha(uv - diagonal)));
                dilated = max(dilated, max(RingAlpha(uv + otherDiagonal), RingAlpha(uv - otherDiagonal)));
                half fill = smoothstep(0.1h, 0.7h, source) * input.opacity;
                half coverage = smoothstep(0.1h, 0.7h, dilated) * input.opacity;
                return half4(_BaseColor.rgb * fill, coverage);
            }
            ENDHLSL
        }
    }
}

Shader "Midas/Chapter Border"
{
    Properties
    {
        [HDR] _Color ("Border gold", Color) = (1.6,0.86,0.23,0.95)
        _Core ("Solid center", Range(0,0.95)) = 0.14
        _Opacity ("Opacity", Range(0,1)) = 1
        [HideInInspector] _Crack ("Crack reveal", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent+20" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _Core, _Opacity;
                float4 _Crack;
            CBUFFER_END
            struct Varyings { float4 positionCS : SV_POSITION; float3 uv : TEXCOORD0; };
            Varyings vert(float3 positionOS : POSITION, float3 uv : TEXCOORD0)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(positionOS);
                o.uv = uv;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                float edge = abs(i.uv.x * 2 - 1);
                if (_Crack.x > 0)
                {
                    // Each branch starts at its junction and grows away from the trunk.
                    float age = _Crack.y - i.uv.y - i.uv.z;
                    float reveal = smoothstep(0, 0.035, age);
                    float heat = 1 - smoothstep(0, 0.16, age);
                    float core = 1 - smoothstep(0.06, 0.38, edge);
                    half3 gold = lerp(half3(0.9,0.22,0.015), half3(2.4,1.25,0.32), core);
                    return half4(gold * (1 + heat), reveal * _Opacity * (1 - smoothstep(0.22,1,edge)));
                }
                float feather = 1 - smoothstep(_Core, 1, edge);
                return half4(_Color.rgb, _Color.a * _Opacity * feather);
            }
            ENDHLSL
        }
    }
}

Shader "Midas/Chapter Gold Rays"
{
    SubShader
    {
        Tags { "Queue"="Transparent+21" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "DisableBatching"="True" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend One One
            ColorMask RGB
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float _GoldProgress;

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float brightness : TEXCOORD1;
            };

            Varyings vert(float3 direction : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                float seed = frac(direction.y * 73.73);
                float variation = frac(direction.y * 31.41);
                float t = saturate((_GoldProgress - seed * 0.075) / (0.68 + variation * 0.24));
                float head = (0.78 + 0.54 * seed) * (1 - pow(1 - t, 5));
                float tail = head * (0.03 + 0.9 * t * t);

                // Face each ribbon toward the viewer while keeping its axis fixed in the world.
                float3 origin = TransformObjectToWorld(float3(0, 0, 0));
                float3 view = GetWorldSpaceNormalizeViewDir(origin);
                float3 side = cross(direction, view);
                float projected = length(side);
                side /= max(projected, 0.0001);
                float width = (0.008 + 0.019 * variation) * (1 - 0.72 * uv.y);
                float3 offset = direction * lerp(tail, head, uv.y) + side * (uv.x * 2 - 1) * width;
                o.positionCS = TransformObjectToHClip(offset);
                o.uv = uv;
                o.brightness = smoothstep(0, 0.08, t) * (1 - smoothstep(0.18, 1, t))
                             * smoothstep(0.05, 0.38, projected) * (0.55 + 0.45 * variation);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float across = abs(i.uv.x * 2 - 1);
                float core = 1 - smoothstep(0, 0.32, across);
                float glow = 1 - smoothstep(0, 1, across);
                float taper = smoothstep(0, 0.17, i.uv.y) * (1 - smoothstep(0.32, 1, i.uv.y));
                float3 gold = core * float3(1.1, 0.79, 0.26) + glow * float3(0.44, 0.18, 0.022);
                return half4(gold * taper * i.brightness, 0);
            }
            ENDHLSL
        }
    }
}

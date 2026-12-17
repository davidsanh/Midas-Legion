Shader "Midas/UI/Chapter Pin"
{
    Properties
    {
        [PerRendererData] _MainTex ("UI Texture", 2D) = "white" {}
        _PulseHz ("Pin cycles per second", Range(0, 2)) = 0.65
        _PinAmount ("Pin pulse", Range(0, 0.09)) = 0.055
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            float _PulseHz, _PinAmount;

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 coords : TEXCOORD0;
                half4 color : COLOR;
            };

            Varyings vert(appdata_full v)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                // Match the Icon and Glow RectTransform pivots in UI Map Object.
                // UIMapObject sends red for static pins, white for playable pins.
                // The black hover outline follows the playable animation.
                float animated = max(v.color.g, 1 - v.color.r);
                float phase = _Time.y * 6.2831853 * _PulseHz * animated;
                float2 p = (v.texcoord.xy - float2(0.5, 0.16)) * float2(3, 3.667);
                o.coords = p / (1 + _PinAmount * sin(phase));
                return o;
            }

            // Signed distance to a rounded tip joined tangentially to the circular head.
            float pinDistance(float2 p)
            {
                p.x = abs(p.x);
                const float slope = 0.95 / 1.7;
                const float side = sqrt(1 - slope * slope);
                float t = dot(p, float2(slope, side));
                if (t < 0) return length(p) - 0.05;
                if (t > 1.7 * side) return length(p - float2(0, 1.7)) - 1;
                return dot(p, float2(side, -slope)) - 0.05;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 p = i.coords.xy;
                float2 head = p - float2(0, 1.7);
                float rim = -pinDistance(p);
                float hole = length(head) - 0.26;
                float edge = min(rim, hole);
                float aa = max(fwidth(p.x), 0.0001);
                float alpha = saturate(0.5 + edge / aa);

                // The non-interactive hover image uses black as its outline flag.
                if (i.color.r < 0.5)
                {
                    float halo = saturate(1.5 + edge / aa);
                    return half4(1, 0.93, 0.69, (halo - alpha) * i.color.a);
                }

                half3 ink = half3(0.15, 0.065, 0.015);
                half3 gold = half3(0.88, 0.62, 0.2);
                float light = saturate(0.5 + 0.44 * (head.y - head.x));
                half3 face = lerp(half3(0.19,0.1,0.07), half3(0.32,0.19,0.13), light);
                float band = min(rim, hole * 1.15);
                float shine = saturate(1 - abs(band - 0.07) / aa) * smoothstep(0.29, 0.42, head.y - head.x);
                half3 trim = gold * (0.84 + 0.34 * light) + shine * half3(0.24,0.24,0.32);
                half3 pin = lerp(ink, trim, saturate(0.5 + min(band - 0.035, 0.165 - band) / aa));
                pin = lerp(pin, face, saturate(0.5 + (band - 0.205) / aa));
                #ifndef UNITY_COLORSPACE_GAMMA
                    pin = GammaToLinearSpace(pin);
                #endif
                return half4(pin, alpha * i.color.a);
            }
            ENDCG
        }
    }
}

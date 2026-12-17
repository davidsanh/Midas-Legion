Shader "Midas/UI/Chapter Map Ocean Flow"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _OverlayColor ("Ocean Color Overlay (A = Strength)", Color) = (0.32,0.57,0.78,0.1)
        [NoScaleOffset] _OceanMask ("Ocean Mask (Red)", 2D) = "black" {}
        _FlowSpeed ("Flow Speed", Range(0,2)) = 0.18
        _NoiseScale ("Noise Scale", Range(1,40)) = 12
        _FlowStrength ("Flow Strength", Range(0,0.03)) = 0.006
        [HideInInspector] _StencilComp ("Stencil Comparison", Float) = 8
        [HideInInspector] _Stencil ("Stencil ID", Float) = 0
        [HideInInspector] _StencilOp ("Stencil Operation", Float) = 0
        [HideInInspector] _StencilWriteMask ("Stencil Write Mask", Float) = 255
        [HideInInspector] _StencilReadMask ("Stencil Read Mask", Float) = 255
        [HideInInspector] _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "CanUseSpriteAtlas"="False" }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            sampler2D _OceanMask;
            fixed4 _Color;
            fixed4 _OverlayColor;
            fixed4 _TextureSampleAdd;
            float4 _OceanMask_TexelSize;
            float4 _ClipRect;
            float _UIMaskSoftnessX;
            float _UIMaskSoftnessY;
            float _FlowSpeed;
            float _NoiseScale;
            float _FlowStrength;

            struct Attributes
            {
                float4 vertex : POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
                half4 clipMask : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.vertex = UnityObjectToClipPos(input.vertex);
                output.color = input.color * _Color;
                output.uv = input.uv;
                float4 rect = clamp(_ClipRect, -2e10, 2e10);
                float2 pixelSize = output.vertex.w / abs(mul((float2x2)UNITY_MATRIX_P, _ScreenParams.xy));
                output.clipMask = half4(input.vertex.xy * 2.0 - rect.xy - rect.zw,
                    0.25 / (0.25 * float2(_UIMaskSoftnessX, _UIMaskSoftnessY) + abs(pixelSize)));
                return output;
            }

            float Hash(float2 cell)
            {
                float3 p = frac(cell.xyx * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float Noise(float2 noiseUV)
            {
                float2 cell = floor(noiseUV);
                float2 weight = frac(noiseUV);
                weight = weight * weight * (3.0 - 2.0 * weight);
                return lerp(lerp(Hash(cell), Hash(cell + float2(1, 0)), weight.x),
                    lerp(Hash(cell + float2(0, 1)), Hash(cell + 1.0), weight.x), weight.y);
            }

            float OceanPathCoverage(float2 uv, float2 offset)
            {
                float2 span = abs(offset) * _OceanMask_TexelSize.zw;
                int steps = max(1, (int)ceil(max(span.x, span.y)));
                float coverage = 1.0;
                // Check the intermediate texels so a displacement cannot jump across a shoreline.
                [loop]
                for (int i = 1; i <= steps; i++)
                {
                    float2 pathUV = uv + offset * ((float)i / steps);
                    if (any(pathUV < 0.0) || any(pathUV > 1.0))
                        return 0.0;

                    coverage = min(coverage, tex2Dlod(_OceanMask, float4(pathUV, 0.0, 0.0)).r);
                    if (coverage <= 0.98)
                        return 0.0;
                }
                return smoothstep(0.98, 1.0, coverage);
            }

            fixed4 Frag(Varyings input) : SV_Target
            {
                fixed4 color = tex2D(_MainTex, input.uv);
                float2 uvDx = ddx(input.uv);
                float2 uvDy = ddy(input.uv);
                float mask = tex2Dlod(_OceanMask, float4(input.uv, 0.0, 0.0)).r;
                float ocean = smoothstep(0.98, 1.0, mask);
                if (ocean > 0.0 && _FlowStrength > 0.0)
                {
                    float time = _Time.y * _FlowSpeed;
                    float2 noiseUV = input.uv * _NoiseScale;
                    float2 flow = float2(Noise(noiseUV + time * float2(-1.0, 0.35)),
                        Noise(noiseUV * 1.7 + float2(14.2, 6.1) + time * float2(-0.4, -0.8)));
                    float2 offset = (flow * 2.0 - 1.0) * _FlowStrength * ocean;
                    float pathCoverage = OceanPathCoverage(input.uv, offset);
                    if (pathCoverage > 0.0)
                        color = lerp(color, tex2Dgrad(_MainTex, input.uv + offset, uvDx, uvDy), ocean * pathCoverage);
                }

                color += _TextureSampleAdd;
                color.rgb = lerp(color.rgb, _OverlayColor.rgb, _OverlayColor.a * mask);
                color *= input.color;
                #ifdef UNITY_UI_CLIP_RECT
                    half2 coverage = saturate((_ClipRect.zw - _ClipRect.xy - abs(input.clipMask.xy)) * input.clipMask.zw);
                    color.a *= coverage.x * coverage.y;
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                    clip(color.a - 0.001);
                #endif
                color.rgb *= color.a;
                return color;
            }
            ENDCG
        }
    }
}

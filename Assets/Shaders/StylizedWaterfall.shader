Shader "Midas/Stylized Waterfall"
{
    Properties
    {
        _DeepColor ("Deep Water", Color) = (0.025, 0.19, 0.29, 1)
        _WaterColor ("Flowing Water", Color) = (0.025, 0.49, 0.60, 1)
        _HighlightColor ("Streak Highlights", Color) = (0.30, 0.83, 0.89, 1)
        _SeaColor ("Sea Connection Tint", Color) = (0.084, 0.337, 0.591, 1)
        _FoamColor ("Impact Tint", Color) = (0.69, 0.91, 0.94, 1)
        _FlowSpeed ("Flow Speed", Range(0, 3)) = 0.7
        _RibbonCount ("Ribbon Count", Range(3, 22)) = 10
        _FoamDepth ("Impact Tint Height", Range(0.02, 0.4)) = 0.16
        [Header(Sea Opacity Fade)]
        _SeaFadeStart ("Sea Fade Start Distance", Float) = 3.5
        _SeaFadeLength ("Sea Fade Length", Float) = 3.5
        [Header(Bottom Opacity Fade)]
        _BottomFadeStart ("Bottom Fade Start Distance", Float) = 5.0
        _BottomFadeLength ("Bottom Fade Length", Float) = 5.0
        [Header(Left Opacity Fade)]
        _LeftFadeStart ("Left Fade Start Distance", Float) = 0.35
        _LeftFadeLength ("Left Fade Length", Float) = 0.35
        [Header(Right Opacity Fade)]
        _RightFadeStart ("Right Fade Start Distance", Float) = 0.35
        _RightFadeLength ("Right Fade Length", Float) = 0.35
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-10" }
        Pass
        {
            Name "Waterfall"
            Tags { "LightMode"="UniversalForwardOnly" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WaterfallDayNight.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _DeepColor;
                half4 _WaterColor;
                half4 _HighlightColor;
                half4 _SeaColor;
                half4 _FoamColor;
                float _FlowSpeed;
                float _RibbonCount;
                float _FoamDepth;
                float _SeaFadeStart;
                float _SeaFadeLength;
                float _BottomFadeStart;
                float _BottomFadeLength;
                float _LeftFadeStart;
                float _LeftFadeLength;
                float _RightFadeStart;
                float _RightFadeLength;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float4 surfaceData : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 surfaceData : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.uv = input.uv;
                output.surfaceData = input.surfaceData;
                return output;
            }

            float Hash(float value)
            {
                return frac(sin(value * 127.1 + 73.7) * 43758.5453);
            }

            float Ribbon(float lane, float travel)
            {
                float id = floor(lane);
                float phase = Hash(id + 2.0);
                float pulse = saturate(0.52 + 0.34 * sin(travel * 2.7 + phase * 6.28)
                    + 0.26 * sin(travel * 5.1 + phase * 11.4));
                float width = lerp(0.10, 0.31, pulse) * lerp(0.55, 1.0, phase);
                return (1.0 - smoothstep(0.02, width, abs(frac(lane) - 0.5))) * pulse;
            }

            float EndFade(float distanceFromEnd, float startDistance, float fadeLength)
            {
                float length = min(startDistance, fadeLength);
                if (length <= 0.0)
                    return 0.0;

                float endDistance = startDistance - length;
                return 1.0 - smoothstep(endDistance, startDistance, distanceFromEnd);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float u = input.uv.x;
                float v = input.uv.y;
                float travel = v * 8.0 - _Time.y * _FlowSpeed * 5.0;
                float drift = 0.24 * sin(v * 9.0 + u * 11.0) + 0.10 * sin(travel + u * 17.0);
                float lane = u * _RibbonCount + drift;
                float broad = 0.5 + 0.5 * sin(lane * 3.4 + 0.45 * sin(travel * 0.65));
                float edge = smoothstep(0.0, 0.13, min(u, 1.0 - u));
                float water = (0.28 + broad * 0.6) * lerp(0.43, 1.0, edge);
                half3 color = lerp(_DeepColor.rgb, _WaterColor.rgb, water);

                float streaks = Ribbon(lane, travel) * 0.83;
                streaks += Ribbon(lane * 1.77 + 0.75, travel * 1.34) * 0.29;
                float crestSheen = input.surfaceData.x * (0.1 + broad * 0.24);
                color = lerp(color, _HighlightColor.rgb, saturate(streaks + crestSheen) * edge);

                float seaFade = EndFade(input.surfaceData.y, _SeaFadeStart, _SeaFadeLength);
                color = lerp(color, _SeaColor.rgb, seaFade);

                float impactTint = smoothstep(1.0 - _FoamDepth, 1.0, v);
                float foamRipple = 0.022 * sin(lane * 2.7 + travel * 0.43) - 0.026 * broad;
                float foam = smoothstep(1.0 - _FoamDepth, 1.0, v + foamRipple * (1.0 - impactTint));
                color = lerp(color, _FoamColor.rgb, foam);
                float bottomFade = EndFade(input.surfaceData.z, _BottomFadeStart, _BottomFadeLength);
                float opacity = (1.0 - seaFade) * (1.0 - bottomFade);
                float width = input.surfaceData.w;
                float leftFade = EndFade(u * width, _LeftFadeStart, _LeftFadeLength);
                float rightFade = EndFade((1.0 - u) * width, _RightFadeStart, _RightFadeLength);
                opacity *= (1.0 - leftFade) * (1.0 - rightFade);
                return half4(ApplyWaterfallDayNight(color, input.positionWS), opacity);
            }
            ENDHLSL
        }
    }
}

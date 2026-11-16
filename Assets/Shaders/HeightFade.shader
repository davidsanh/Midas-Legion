Shader "Custom/Height Fade"
{
    Properties
    {
        _FadeColor ("Fog Color", Color) = (0.25, 0.35, 0.45, 1)
        _FadeStartY ("Fade Start Y", Float) = -5
        _FadeEndY ("Fade End Y", Float) = -20
        _FadeCurve ("Fade Curve", Range(0.1, 5.0)) = 1
        _FadeStrength ("Fade Strength", Range(0, 1)) = 1
        _FogOpacity ("Fog Opacity", Range(0, 1)) = 0.8
        [Enum(Painted Surface XZ,0,Triplanar,1)] _ProjectionMode ("Noise Projection", Float) = 0
        _SurfaceNoiseMotion ("Noise Motion (0 = Surface Locked)", Range(0,1)) = 1
        _FlowDirection ("Smoke Flow Direction (World XZ)", Vector) = (1,0.35,0,0)
        _FlowSpeed ("Smoke Flow Speed (World Units Per Second)", Float) = 0.5
        _SmokeDistortion ("Smoke Billowing", Range(0,1)) = 0.3
        _NoiseTexture ("Large Smoke Noise", 2D) = "white" {}
        _NoiseScale ("Large Noise Scale", Float) = 0.04
        _NoiseStrength ("Noise Strength", Range(0, 1)) = 0.5
        _NoiseContrast ("Noise Contrast", Range(0.1, 5.0)) = 1
        _DetailTexture ("Detail Smoke Noise", 2D) = "white" {}
        _DetailScale ("Detail Noise Scale", Float) = 0.12
        _DetailStrength ("Detail Strength", Range(0, 1)) = 0.25
        _TriplanarSharpness ("Triplanar Sharpness", Range(1, 16)) = 4
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Height Fade"
            ZWrite Off
            ZTest Always
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            TEXTURE2D(_NoiseTexture); SAMPLER(sampler_NoiseTexture);
            TEXTURE2D(_DetailTexture); SAMPLER(sampler_DetailTexture);
            CBUFFER_START(UnityPerMaterial)
                float4 _FadeColor;
                float _FadeStartY, _FadeEndY, _FadeCurve, _FadeStrength, _FogOpacity;
                float _ProjectionMode, _SurfaceNoiseMotion, _TriplanarSharpness;
                float4 _FlowDirection;
                float _FlowSpeed, _SmokeDistortion;
                float _NoiseScale, _NoiseStrength, _NoiseContrast;
                float _DetailScale, _DetailStrength;
            CBUFFER_END

            float DeviceDepth(float rawDepth)
            {
                #if UNITY_REVERSED_Z
                    return rawDepth;
                #else
                    return lerp(UNITY_NEAR_CLIP_VALUE, 1.0, rawDepth);
                #endif
            }

            float3 SurfacePosition(float2 uv, float rawDepth)
            {
                return ComputeWorldSpacePosition(uv, DeviceDepth(rawDepth), UNITY_MATRIX_I_VP);
            }

            float3 SurfaceNormal(float2 uv, float depth, float3 positionWS)
            {
                // Scaled viewport texels, choosing neighbours on the same surface.
                float2 texel = rcp(GetScaledScreenParams().xy);
                float2 leftUV = saturate(uv - float2(texel.x, 0));
                float2 rightUV = saturate(uv + float2(texel.x, 0));
                float2 downUV = saturate(uv - float2(0, texel.y));
                float2 upUV = saturate(uv + float2(0, texel.y));
                float left = SampleSceneDepth(leftUV), right = SampleSceneDepth(rightUV);
                float down = SampleSceneDepth(downUV), up = SampleSceneDepth(upUV);
                float3 dx = abs(left - depth) < abs(right - depth)
                    ? positionWS - SurfacePosition(leftUV, left)
                    : SurfacePosition(rightUV, right) - positionWS;
                float3 dy = abs(down - depth) < abs(up - depth)
                    ? positionWS - SurfacePosition(downUV, down)
                    : SurfacePosition(upUV, up) - positionWS;
                return SafeNormalize(cross(dy, dx));
            }

            float SampleProjectedNoise(TEXTURE2D_PARAM(noiseTexture, noiseSampler),
                float3 positionWS, float3 weights, float scale, float2 movement)
            {
                if (_ProjectionMode < 0.5)
                    return SAMPLE_TEXTURE2D(noiseTexture, noiseSampler, positionWS.xz * scale + movement).r;
                return SAMPLE_TEXTURE2D(noiseTexture, noiseSampler, positionWS.zy * scale + movement).r * weights.x
                    + SAMPLE_TEXTURE2D(noiseTexture, noiseSampler, positionWS.xz * scale + movement).r * weights.y
                    + SAMPLE_TEXTURE2D(noiseTexture, noiseSampler, positionWS.xy * scale + movement).r * weights.z;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half4 sceneColor = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, input.texcoord);
                if (_FadeStrength <= 0 || _FogOpacity <= 0) return sceneColor;

                // The color blit's UV may include RTHandle scaling. Depth and
                // inverse projection require normalized viewport UVs instead.
                float2 uv = GetNormalizedScreenSpaceUV(input.positionCS);
                float depth = SampleSceneDepth(uv);
                #if UNITY_REVERSED_Z
                    if (depth <= 0.000001) return sceneColor;
                #else
                    if (depth >= 0.999999) return sceneColor;
                #endif

                float3 positionWS = SurfacePosition(uv, depth);
                float fade = saturate((_FadeStartY - positionWS.y) / max(_FadeStartY - _FadeEndY, 0.0001));
                // A continuous threshold replaces the old hard Y=0 cutoff.
                fade = pow(smoothstep(0, 1, fade), max(_FadeCurve, 0.001));
                if (fade <= 0) return sceneColor;

                float3 weights = float3(0, 1, 0);
                if (_ProjectionMode > 0.5)
                {
                    weights = pow(abs(SurfaceNormal(uv, depth, positionWS)), max(_TriplanarSharpness, 1));
                    weights /= max(weights.x + weights.y + weights.z, 0.0001);
                }

                float time = _Time.y * saturate(_SurfaceNoiseMotion);
                float2 flow = _FlowDirection.xy / max(length(_FlowDirection.xy), 0.0001);
                // Advect both layers in world units BEFORE applying their scales.
                // Independent UV speeds make differently sized layers slide apart.
                float3 smokePosition = positionWS - float3(flow.x, 0, flow.y) * max(_FlowSpeed, 0) * time;
                float variation = 0;
                float largeNoise = 0.5;
                if (_NoiseStrength > 0 || (_DetailStrength > 0 && _SmokeDistortion > 0))
                {
                    largeNoise = SampleProjectedNoise(TEXTURE2D_ARGS(_NoiseTexture, sampler_NoiseTexture),
                        smokePosition, weights, _NoiseScale, float2(0, 0));
                    float noise = saturate((largeNoise - 0.5) * _NoiseContrast + 0.5);
                    variation += (noise - 0.5) * 2 * _NoiseStrength;
                }
                if (_DetailStrength > 0)
                {
                    // Warp the finer layer with the broad smoke shapes. Reuse the
                    // large sample so billowing adds no extra texture fetches.
                    float2 distortion = (largeNoise - 0.5) * _SmokeDistortion * float2(0.8, -0.6);
                    float detail = SampleProjectedNoise(TEXTURE2D_ARGS(_DetailTexture, sampler_DetailTexture),
                        smokePosition, weights, _DetailScale, float2(0.37, 0.61) + distortion);
                    variation += (detail - 0.5) * 2 * _DetailStrength;
                }
                // Negative variation must thin the smoke too; clamping it away
                // previously flattened high-opacity areas into a solid tint.
                float density = saturate(fade * max(1 + variation, 0) * _FadeStrength * _FogOpacity);
                return half4(lerp(sceneColor.rgb, _FadeColor.rgb, density), sceneColor.a);
            }
            ENDHLSL
        }
    }
}

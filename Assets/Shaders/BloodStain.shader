Shader "Midas/Blood Stain"
{
    Properties
    {
        _BloodTint ("Blood Color", Color) = (0.35,0.005,0.01,0.85)
        [HideInInspector] _StainData ("Fade and Seed", Vector) = (1,0,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+25" }
        Pass
        {
            Name "Projected Blood"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Front
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma instancing_options maxcount:256
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BloodTint;
            CBUFFER_END
            UNITY_INSTANCING_BUFFER_START(BloodStains)
                UNITY_DEFINE_INSTANCED_PROP(float4, _StainData)
            UNITY_INSTANCING_BUFFER_END(BloodStains)
            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO };
            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }
            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1,311.7))) * 43758.5453); }
            float Noise(float2 p)
            {
                float2 cell = floor(p), f = frac(p); f = f*f*(3-2*f);
                return lerp(lerp(Hash(cell),Hash(cell+float2(1,0)),f.x),
                    lerp(Hash(cell+float2(0,1)),Hash(cell+float2(1,1)),f.x),f.y);
            }
            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = GetNormalizedScreenSpaceUV(input.positionCS);
                float depth = SampleSceneDepth(uv);
                #if UNITY_REVERSED_Z
                    clip(depth - 0.000001);
                #else
                    clip(0.999999 - depth);
                    depth = lerp(UNITY_NEAR_CLIP_VALUE, 1, depth);
                #endif
                float3 positionWS = ComputeWorldSpacePosition(uv, depth, UNITY_MATRIX_I_VP);
                // Project into the real visible surface, rather than laying a
                // flat quad across terrain triangles or through a wall.
                float3 positionOS = TransformWorldToObject(positionWS);
                float3 d = abs(positionOS);
                clip(0.5 - max(d.x, max(d.y, d.z)));
                float3 normalWS = SafeNormalize(cross(ddx(positionWS), ddy(positionWS)));
                if (dot(normalWS, GetWorldSpaceNormalizeViewDir(positionWS)) < 0) normalWS = -normalWS;
                float facing = dot(normalWS, normalize(TransformObjectToWorldDir(float3(0,0,1))));
                clip(facing - 0.1);
                float4 data = UNITY_ACCESS_INSTANCED_PROP(BloodStains, _StainData);
                float2 p = positionOS.xy * 2;
                float noise = Noise(p * 6 + data.y);
                float radius = length(p) + (noise - 0.5) * 0.38;
                float blob = 1 - smoothstep(0.5, 0.95, radius);
                float speckles = smoothstep(0.62, 0.8, Noise(p * 15 + data.y)) * (1 - smoothstep(0.7, 1, length(p)));
                half alpha = saturate(max(blob, speckles) * data.x * _BloodTint.a * smoothstep(0.1, 0.35, facing));
                clip(alpha - 0.003);
                half3 color = _BloodTint.rgb * lerp(0.7, 1.1, noise);
                color = MixFog(color, ComputeFogFactor(TransformWorldToHClip(positionWS).z));
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}

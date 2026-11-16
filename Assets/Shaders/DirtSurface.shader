Shader "Midas/Dirt Surface"
{
    Properties
    {
        [MainTexture] _BaseMap("Texture", 2D) = "white" {}
        [MainColor] _BaseColor("Surface Tint", Color) = (0.4,0.23,0.1,1)
        [Normal] _BumpMap("Normal Map", 2D) = "bump" {}
        _BumpScale("Normal Strength", Range(0,2)) = 1
        _Smoothness("Smoothness", Range(0,1)) = 0.05
        _Opacity("Opacity", Range(0,1)) = 1
        [HideInInspector] _SurfaceOpacity("Patch Opacity", Range(0,1)) = 1
        _FadeWidth("Border Fade Width (local units)", Float) = 0.3
        _EdgeNoiseStrength("Border Irregularity", Range(0,1)) = 0.2
        _EdgeNoiseScale("Border Noise Scale", Float) = 6
        [HideInInspector] _EdgeNoiseOffset("Border Variation", Vector) = (0,0,0,0)
        [HideInInspector] _BottomBorder("Bottom Border Settings", Vector) = (0,0.8,0.1,0)
        [HideInInspector] [PerRendererData] _DirtDistanceTex("Boundary Distance", 2D) = "black" {}
        [HideInInspector] _DirtDistanceBounds("Distance Bounds", Vector) = (-2,-2,4,4)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Back
        Pass
        {
            Name "DirtForward"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #define _SURFACE_TYPE_TRANSPARENT 1
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            TEXTURE2D(_DirtDistanceTex); SAMPLER(sampler_DirtDistanceTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST, _BaseColor, _DirtDistanceBounds, _EdgeNoiseOffset, _BottomBorder;
                float _BumpScale, _Smoothness, _Opacity, _SurfaceOpacity, _FadeWidth, _EdgeNoiseStrength, _EdgeNoiseScale;
            CBUFFER_END
            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float4 tangentWS : TEXCOORD2;
                float2 uv : TEXCOORD3;
                float2 localXZ : TEXCOORD4;
                float fog : TEXCOORD5;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Varyings Vert(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                VertexPositionInputs p = GetVertexPositionInputs(input.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.tangentWS = float4(TransformObjectToWorldDir(input.tangentOS.xyz),input.tangentOS.w*GetOddNegativeScale());
                o.uv = TRANSFORM_TEX(input.uv,_BaseMap);
                o.localXZ = input.positionOS.xz;
                o.fog = ComputeFogFactor(p.positionCS.z);
                return o;
            }
            float Hash(float2 p) { return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453); }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f*f*(3-2*f);
                return lerp(lerp(Hash(i),Hash(i+float2(1,0)),f.x),
                    lerp(Hash(i+float2(0,1)),Hash(i+float2(1,1)),f.x),f.y);
            }
            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 distanceUV = (input.localXZ-_DirtDistanceBounds.xy)/max(_DirtDistanceBounds.zw,float2(0.0001,0.0001));
                float distance = SAMPLE_TEXTURE2D(_DirtDistanceTex,sampler_DirtDistanceTex,distanceUV).r;
                float innerAlpha = 1;
                if (_BottomBorder.x > 0.5)
                {
                    innerAlpha = 1 - smoothstep(0, max(_BottomBorder.z, 0.0001), distance);
                    distance += _BottomBorder.y;
                }
                float width = max(_FadeWidth,0.0001);
                // Discard the bottom apron interior before sampling color or normals.
                clip(innerAlpha * saturate(_Opacity) * saturate(_SurfaceOpacity) - 0.001);
                // Noise only erodes inward, keeping the outer edge transparent.
                if (_EdgeNoiseStrength > 0 && distance < width * (1 + saturate(_EdgeNoiseStrength)))
                    distance -= Noise(input.localXZ*max(_EdgeNoiseScale,0.001)+_EdgeNoiseOffset.xy)*saturate(_EdgeNoiseStrength)*width;
                clip(distance - 0.00001);
                half4 texel = SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,input.uv)*_BaseColor;
                half alpha = smoothstep(0,width,distance)*innerAlpha*saturate(_Opacity)*saturate(_SurfaceOpacity)*texel.a;
                clip(alpha-0.001);
                half3 n = normalize(input.normalWS), t = normalize(input.tangentWS.xyz);
                half3 b = cross(n,t)*input.tangentWS.w;
                half3 normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap,sampler_BumpMap,input.uv),_BumpScale);
                InputData data = (InputData)0;
                data.positionWS = input.positionWS;
                data.normalWS = normalize(TransformTangentToWorld(normalTS,half3x3(t,b,n)));
                data.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                // Transparent surfaces receive the shadow at their own position.
                data.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                data.bakedGI = SampleSH(data.normalWS);
                data.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                data.shadowMask = half4(1,1,1,1);
                SurfaceData surface = (SurfaceData)0;
                surface.albedo = texel.rgb;
                surface.smoothness = _Smoothness;
                surface.occlusion = 1;
                surface.alpha = alpha;
                surface.normalTS = half3(0,0,1);
                half4 result = UniversalFragmentPBR(data,surface);
                result.rgb = MixFog(result.rgb,input.fog);
                result.a = alpha;
                return result;
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}

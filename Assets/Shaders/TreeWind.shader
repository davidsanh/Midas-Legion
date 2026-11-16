Shader "Midas/Tree Wind"
{
    Properties
    {
        [MainTexture] _BaseMap("Foliage Texture (RGBA)", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1,1,1,1)
        [Toggle(_WIND_NORMALMAP)] _UseNormalMap("Use Normal Map", Float) = 0
        [Normal] _BumpMap("Normal Map", 2D) = "bump" {}
        _BumpScale("Normal Strength", Range(0,2)) = 1
        _Cutoff("Alpha Cutoff", Range(0,1)) = 0.5
        [Header(Wind)]
        _WindDirection("World Wind Direction (XZ)", Vector) = (1,0,0.4,0)
        _WindStrength("Trunk Sway (world units)", Range(0,1)) = 0.15
        _WindSpeed("Wind Speed", Range(0,5)) = 1
        _BendPower("Height Bend Power", Range(1,5)) = 2
        [Enum(Model Height,0,UV Vertical,1)] _BendSource("Bend Weight Source", Float) = 0
        _UVRoot("UV V Anchored Below", Range(0,1)) = 0
        _UVTop("UV V Full Bend At", Range(0,1)) = 1
        _LeafStrength("Leaf Flutter (world units)", Range(0,0.5)) = 0.045
        _LeafSpeed("Leaf Flutter Speed", Range(0,15)) = 4
        [Enum(Height Approximation,0,Vertex Color Red,1,Trunk Material,2,Leaves Material,3)] _LeafMaskSource("Tree Part", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull Mode", Float) = 0
        _CanopyStart("Canopy Start (normalized height)", Range(0,0.99)) = 0.45
        [Header(Fallback For Models Without Wind Import Data)]
        _TreeBaseY("Local Base Y", Float) = 0
        _TreeHeight("Local Tree Height", Float) = 5
        [Toggle] _ShowLeafMask("Preview Leaf Mask", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest" "DisableBatching"="True" }
        Cull [_Cull]
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        #if defined(_WIND_NORMALMAP)
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
        #endif
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST, _BaseColor, _WindDirection;
            float _Cutoff, _WindStrength, _WindSpeed, _BendPower;
            float _LeafStrength, _LeafSpeed, _LeafMaskSource, _CanopyStart;
            float _TreeBaseY, _TreeHeight, _ShowLeafMask, _Cull;
            float _BendSource, _UVRoot, _UVTop;
            float _UseNormalMap, _BumpScale;
        CBUFFER_END
        // Global scene controls. These must not be material properties.
        // x = strength including gusts, y = leaf multiplier, z = integrated time, w = enabled.
        float4 _MidasTreeWind;
        float4 _MidasTreeWindDirection;
        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            #if defined(_WIND_NORMALMAP)
                float4 tangentOS : TANGENT;
            #endif
            float2 uv : TEXCOORD0;
            float2 windData : TEXCOORD2;
            float4 color : COLOR;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };
        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float2 uv : TEXCOORD0;
            float3 positionWS : TEXCOORD1;
            float3 normalWS : TEXCOORD2;
            float fog : TEXCOORD3;
            float leafMask : TEXCOORD4;
            #if defined(_WIND_NORMALMAP)
                float4 tangentWS : TEXCOORD5;
            #endif
            UNITY_VERTEX_OUTPUT_STEREO
        };
        float LeafMask(Attributes input, out float height)
        {
            height = input.windData.y > 0.5 ? input.windData.x :
                saturate((input.positionOS.y - _TreeBaseY) / max(_TreeHeight, 0.0001));
            // Use authored UV0, independently of material texture tiling/offset.
            // Both sway and flutter use this weight so roots remain stationary.
            if (_BendSource > 0.5)
                height = saturate((input.uv.y - _UVRoot) / max(_UVTop - _UVRoot, 0.0001));
            if (_LeafMaskSource > 2.5) return 1;
            if (_LeafMaskSource > 1.5) return 0;
            return _LeafMaskSource > 0.5 ? saturate(input.color.r) : smoothstep(_CanopyStart, 1, height);
        }
        float3 WindPosition(Attributes input, out float leaf)
        {
            float height;
            leaf = LeafMask(input, height);
            float3 p = TransformObjectToWorld(input.positionOS.xyz);
            float3 origin = TransformObjectToWorld(float3(0,0,0));
            bool managed = _MidasTreeWind.w > 0.5;
            // The scene manager normalizes its global direction once on the CPU.
            float2 direction = managed ? _MidasTreeWindDirection.xz :
                _WindDirection.xz / max(length(_WindDirection.xz), 0.0001);
            float strength = managed ? _MidasTreeWind.x : 1;
            if (strength <= 0 || height <= 0) return p;
            float leafStrength = _LeafStrength * strength * (managed ? _MidasTreeWind.y : 1);
            float phase = dot(origin.xz, float2(0.73, 1.17));
            float t = (managed ? _MidasTreeWind.z : _Time.y) * _WindSpeed;
            float sway = sin(t + phase) * 0.7 + sin(t * 1.73 + phase * 0.63) * 0.3;
            float bend = pow(saturate(height), _BendPower);
            float flutterOffset = 0;
            if (leafStrength > 0 && leaf > 0)
            {
                float flutterPhase = dot(p, float3(2.3, 3.7, 1.9));
                flutterOffset = leafStrength * sin(t * _LeafSpeed + flutterPhase) * leaf * height;
                p.y += leafStrength * 0.25 * sin(t * _LeafSpeed * 1.37 + flutterPhase) * leaf * height;
            }
            p.xz += direction * (_WindStrength * strength * sway * bend + flutterOffset);
            return p;
        }
        Varyings Vert(Attributes input)
        {
            Varyings o = (Varyings)0;
            UNITY_SETUP_INSTANCE_ID(input);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
            o.positionWS = WindPosition(input, o.leafMask);
            o.positionCS = TransformWorldToHClip(o.positionWS);
            o.normalWS = TransformObjectToWorldNormal(input.normalOS);
            #if defined(_WIND_NORMALMAP)
                o.tangentWS = float4(TransformObjectToWorldDir(input.tangentOS.xyz), input.tangentOS.w * GetOddNegativeScale());
            #endif
            o.uv = TRANSFORM_TEX(input.uv, _BaseMap);
            o.fog = ComputeFogFactor(o.positionCS.z);
            return o;
        }
        half4 SampleTree(float2 uv)
        {
            half4 color = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv) * _BaseColor;
            clip(color.a - _Cutoff);
            return color;
        }
        half4 DepthFrag(Varyings input) : SV_Target { SampleTree(input.uv); return 0; }
        ENDHLSL
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local _WIND_NORMALMAP
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            half4 Frag(Varyings input, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half4 albedo = SampleTree(input.uv);
                half3 n = normalize(input.normalWS) * IS_FRONT_VFACE(face, 1, -1);
                #if defined(_WIND_NORMALMAP)
                    half3 t = normalize(input.tangentWS.xyz);
                    half3 b = cross(n, t) * input.tangentWS.w;
                    half3 normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, input.uv), _BumpScale);
                    n = normalize(TransformTangentToWorld(normalTS, half3x3(t, b, n)));
                #endif
                InputData data = (InputData)0;
                data.positionWS = input.positionWS;
                data.normalWS = n;
                data.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                data.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                data.bakedGI = SampleSH(n);
                data.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                data.shadowMask = half4(1,1,1,1);
                SurfaceData surface = (SurfaceData)0;
                surface.albedo = albedo.rgb;
                surface.alpha = 1;
                surface.occlusion = 1;
                surface.normalTS = half3(0,0,1);
                half4 result = UniversalFragmentPBR(data, surface);
                result.rgb = MixFog(result.rgb, input.fog);
                result.rgb = lerp(result.rgb, input.leafMask.xxx, _ShowLeafMask);
                return result;
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ShadowVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            float3 _LightDirection, _LightPosition;
            Varyings ShadowVert(Attributes input)
            {
                Varyings o = Vert(input);
                float3 lightDir = _LightDirection;
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    lightDir = normalize(_LightPosition - o.positionWS);
                #endif
                o.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(o.positionWS, o.normalWS, lightDir)));
                return o;
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormalsOnly" }
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment NormalFrag
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            half4 NormalFrag(Varyings input, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                SampleTree(input.uv);
                float3 n = normalize(input.normalWS) * IS_FRONT_VFACE(face, 1, -1);
                #if defined(_GBUFFER_NORMALS_OCT)
                    float2 oct = PackNormalOctQuadEncode(n);
                    return half4(PackFloat2To888(saturate(oct * 0.5 + 0.5)), 0);
                #else
                    return half4(n, 0);
                #endif
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}

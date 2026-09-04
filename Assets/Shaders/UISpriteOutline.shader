Shader "Midas/UI Sprite Outline"
{
    Properties
    {
        [PerRendererData]
        _MainTex
        (
            "Sprite Texture",
            2D
        ) = "white" {}

        _Color
        (
            "Tint",
            Color
        ) = (1,1,1,1)

        _OutlineColor
        (
            "Outline Color",
            Color
        ) = (1,1,1,1)

        _OutlineWidth
        (
            "Outline Width",
            Range(0,20)
        ) = 2

        _OutlineAlpha
        (
            "Outline Alpha",
            Range(0,1)
        ) = 1
    }


    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "CanUseSpriteAtlas"="True"
        }


        Cull Off
        Lighting Off
        ZWrite Off

        Blend SrcAlpha OneMinusSrcAlpha


        Pass
        {
            CGPROGRAM

            #pragma vertex vert
            #pragma fragment frag

            #include "UnityCG.cginc"


            sampler2D _MainTex;
            float4 _MainTex_TexelSize;

            fixed4 _Color;
            fixed4 _OutlineColor;

            float _OutlineWidth;
            float _OutlineAlpha;


            struct appdata
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };


            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
            };


            v2f vert(appdata v)
            {
                v2f o;

                o.vertex =
                    UnityObjectToClipPos(
                        v.vertex
                    );

                o.uv = v.uv;

                o.color =
                    v.color *
                    _Color;

                return o;
            }


            fixed4 frag(v2f i) : SV_Target
            {
                float centerAlpha =
                    tex2D(
                        _MainTex,
                        i.uv
                    ).a;


                float outlineAlpha = 0.0;

                float2 texel =
                    _MainTex_TexelSize.xy;


                int width =
                    (int)ceil(
                        _OutlineWidth
                    );


                for (int x = -20; x <= 20; x++)
                {
                    for (int y = -20; y <= 20; y++)
                    {
                        if (x == 0 && y == 0)
                            continue;


                        float distance =
                            sqrt(
                                x * x +
                                y * y
                            );


                        if (distance >
                            _OutlineWidth)
                        {
                            continue;
                        }


                        float2 offset =
                            float2(x, y) *
                            texel;


                        float sampleAlpha =
                            tex2D(
                                _MainTex,
                                i.uv + offset
                            ).a;


                        outlineAlpha =
                            max(
                                outlineAlpha,
                                sampleAlpha
                            );
                    }
                }


                float outline =
                    saturate(
                        outlineAlpha -
                        centerAlpha
                    );


                float finalAlpha =
                    outline *
                    _OutlineAlpha *
                    _OutlineColor.a *
                    i.color.a;


                return fixed4(
                    _OutlineColor.rgb,
                    finalAlpha
                );
            }

            ENDCG
        }
    }
}
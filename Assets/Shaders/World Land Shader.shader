Shader "Midas/WorldLandShader"
{
    Properties
    {
        [Header(Flat World Map)]
        [ToggleUI] _FlatMap ("Draw Land and Ocean on Plane", Float) = 0
        _LandMask ("Land Mask", 2D) = "white" {}
        _Elevation ("Elevation", 2D) = "black" {}
        _OceanDepth ("Ocean Depth", 2D) = "black" {}
        _ShelfColor ("Shallow Water", Color) = (0.11, 0.55, 0.59, 1)
        _DeepColor ("Deep Water", Color) = (0.025, 0.105, 0.22, 1)

        [Header(Textures)]

        _TerrainTexture
        (
            "Terrain Texture",
            2D
        ) = "white" {}

        _NormalMap
        (
            "Normal Map",
            2D
        ) = "bump" {}

        _CoastDistance
        (
            "Coast Distance",
            2D
        ) = "black" {}

        _NightTexture
        (
            "Night Texture",
            2D
        ) = "black" {}


        [Header(Terrain Texture)]

        _TerrainTextureStrength
        (
            "Texture Strength",
            Range(0, 1)
        ) = 1

        _TerrainTextureBrightness
        (
            "Brightness",
            Range(0, 2)
        ) = 1

        _TerrainTextureContrast
        (
            "Contrast",
            Range(0, 2)
        ) = 1

        _TerrainTextureSaturation
        (
            "Saturation",
            Range(0, 2)
        ) = 1

        _TerrainTextureBlur
        (
            "Blur",
            Range(0, 5)
        ) = 0


        [Header(Terrain Height)]
        _GoldRelief ("Gold Terrain Relief", Range(0, 1.5)) = 1
        [Header(Gold Shimmer)]
        _GoldShimmer ("Emission Strength", Range(0, 0.5)) = 0.22
        _GoldShimmerSpeed ("Drift Speed", Range(0, 1)) = 0.14
        _GoldShimmerScale ("Noise Scale", Range(1, 24)) = 6
        [Header(Height Range)]

        _TerrainHeightMin
        (
            "Terrain Height Min",
            Float
        ) = 0

        _TerrainHeightMax
        (
            "Terrain Height Max",
            Float
        ) = 1


        [Header(Mountains)]

        _MountainColor
        (
            "Mountain Color",
            Color
        ) = (0.35, 0.30, 0.25, 1)

        _MountainStart
        (
            "Mountain Start",
            Range(0, 1)
        ) = 0.45

        _MountainBlend
        (
            "Mountain Blend",
            Range(0.001, 1)
        ) = 0.1

        _MountainStrength
        (
            "Mountain Strength",
            Range(0, 1)
        ) = 1


        [Header(Snow)]

        _SnowColor
        (
            "Snow Color",
            Color
        ) = (0.9, 0.9, 0.9, 1)

        _SnowStart
        (
            "Snow Start",
            Range(0, 1)
        ) = 0.8

        _SnowBlend
        (
            "Snow Blend",
            Range(0.001, 1)
        ) = 0.1

        _SnowStrength
        (
            "Snow Strength",
            Range(0, 1)
        ) = 1


        [Header(Inner Coast)]

        _CoastInnerWidth
        (
            "Inner Coast Width",
            Range(0.001, 0.1)
        ) = 0.01

        _CoastInnerSoftness
        (
            "Inner Coast Softness",
            Range(0.001, 0.1)
        ) = 0.01

        _CoastLandBlend
        (
            "Land Coast Blend",
            Range(0, 1)
        ) = 0.65

        _CoastColor
        (
            "Coast Color",
            Color
        ) = (0.35, 0.65, 0.75, 1)


        [Header(Lighting)]

        _NormalStrength
        (
            "Normal Strength",
            Range(0, 2)
        ) = 1

        _LightingStrength
        (
            "Lighting Strength",
            Range(0, 2)
        ) = 1


        [Header(Day Night)]

        _DayNightTransition
        (
            "Day Night Feather",
            Float
        ) = 5

        _DawnGlowColor ("Dawn Glow Color", Color) = (1, 0.38, 0.08, 1)
        _DawnGlowStrength ("Dawn Glow Strength", Range(0, 1)) = 0.16

        _NightTextureStrength
        (
            "Night Texture Strength",
            Range(0, 1)
        ) = 1
    }


    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }


        Pass
        {
            Name "ForwardLit"

            Tags
            {
                "LightMode" = "UniversalForward"
            }


            HLSLPROGRAM

            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN


            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "ChapterSelection.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"


            TEXTURE2D(_TerrainTexture);
            TEXTURE2D(_LandMask);
            TEXTURE2D(_Elevation);
            TEXTURE2D(_OceanDepth);
            SAMPLER(sampler_TerrainTexture);

            TEXTURE2D(_NormalMap);
            SAMPLER(sampler_NormalMap);

            TEXTURE2D(_CoastDistance);
            SAMPLER(sampler_CoastDistance);

            TEXTURE2D(_NightTexture);
            SAMPLER(sampler_NightTexture);


            float4 _TerrainTexture_TexelSize;


            CBUFFER_START(UnityPerMaterial)
                float _FlatMap;
                float4 _ShelfColor;
                float4 _DeepColor;

                float4 _MountainColor;
                float4 _SnowColor;
                float4 _CoastColor;

                float _TerrainTextureStrength;
                float _TerrainTextureBrightness;
                float _TerrainTextureContrast;
                float _TerrainTextureSaturation;
                float _TerrainTextureBlur;

                float _TerrainHeightMin;
                float _TerrainHeightMax;
                float _GoldRelief;
                float _GoldShimmer, _GoldShimmerSpeed, _GoldShimmerScale;

                float _MountainStart;
                float _MountainBlend;
                float _MountainStrength;

                float _SnowStart;
                float _SnowBlend;
                float _SnowStrength;

                float _CoastInnerWidth;
                float _CoastInnerSoftness;
                float _CoastLandBlend;

                float _NormalStrength;
                float _LightingStrength;

                float _DayNightTransition;
                float4 _DawnGlowColor;
                float _DawnGlowStrength;
                float _NightTextureStrength;

            CBUFFER_END


            float4 _DayNightPositionWS;
            float4 _DayNightDirectionWS;
            float _ChapterNightMode;

            TEXTURE2D_ARRAY(_GoldMasks);
            SAMPLER(sampler_GoldMasks);
            float4 _GoldRegions[64];
            float _GoldCount, _GoldActive, _GoldProgress;
            float4 _GoldBurstOrigin;

            float3 GoldBurst(float2 worldXZ)
            {
                float t = _GoldProgress;
                float2 p = (worldXZ - _GoldBurstOrigin.xy) / _GoldRegions[(int)_GoldActive - 1].z;
                float r = length(p);
                if (r > 1.15 || t >= 0.8) return 0;

                float ignition = smoothstep(0, 0.035, t);
                float flash = ignition * (1 - smoothstep(0.035, 0.18, t)) * exp2(-65 * r * r);
                float wave = saturate(t / 0.48);
                float edge = abs(r - 1.08 * wave * (2 - wave));
                float ring = ignition * (1 - smoothstep(0.1, 0.48, t))
                           * (1 - smoothstep(0, 0.024, edge) + 0.32 * (1 - smoothstep(0, 0.09, edge)));

                // Vary the lengths and widths of the spokes as they travel outward.
                float angle = atan2(p.y, p.x + 0.00001);
                float spokes = saturate(cos(24 * angle + 0.75 * sin(7 * angle)));
                float reach = (0.78 + 0.24 * sin(5 * angle)) * smoothstep(0.04, 0.45, t);
                float rays = pow(spokes, 6) * (1 - smoothstep(reach - 0.32, reach, r))
                           * smoothstep(0.04, 0.16, t) * (1 - smoothstep(0.22, 0.8, t))
                           * smoothstep(0, 0.08 + 0.42 * t, r);
                return flash * float3(1.4, 1.05, 0.48)
                     + (0.65 * ring + 0.48 * rays) * float3(1, 0.58, 0.09);
            }
            float4 _ChapterGoldTint;

            float _ChapterGoldMetallic, _ChapterGoldSmoothness;

            float GoldHash(float2 cell)
            {
                float3 p = frac(cell.xyx * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float GoldNoise(float2 uv)
            {
                float2 cell = floor(uv);
                float2 f = frac(uv);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(GoldHash(cell), GoldHash(cell + float2(1, 0)), f.x),
                            lerp(GoldHash(cell + float2(0, 1)), GoldHash(cell + float2(1, 1)), f.x), f.y);
            }

            float GoldHeight(float2 uv, int slice)
            {
                return SAMPLE_TEXTURE2D_ARRAY_LOD(_GoldMasks, sampler_GoldMasks, uv, slice, 2).r;
            }

            float3 PaintCompletedLand(float3 color, float3 positionWS, float3 normalWS, Light sun,
                                      float height, float3 landColor)
            {
                // Evaluate derivatives before the mask branches so adjacent pixels share a valid slope.
                float3 face = cross(ddy(positionWS), ddx(positionWS));
                face *= rsqrt(max(dot(face, face), 1e-20));
                face *= face.y < 0 ? -1 : 1;
                float coverage = 0;
                float heat = 0;
                float crest = 0;
                float2 slope = 0;
                [loop]
                for (int i = 0; i < (int)_GoldCount; i++)
                {
                    float4 region = _GoldRegions[i];
                    float2 delta = positionWS.xz - region.xy;
                    if (any(abs(delta) > region.zz)) continue;
                    float2 uv = delta * region.w + 0.5;
                    float mask = SAMPLE_TEXTURE2D_ARRAY_LOD(_GoldMasks, sampler_GoldMasks, uv, i, 0).r;
                    if (mask <= coverage) continue;
                    float2 flowSlope = 0;
                    float hot = 0;
                    float ridge = 0;
                    if (i + 1 == (int)_GoldActive)
                    {
                        // Distort the advancing radius, never the saved polygon.
                        float2 p = delta / region.z;
                        float radius = length(p);
                        float2 radial = p / max(radius, 0.0001);
                        float t = _GoldProgress;
                        float folds = sin(dot(p, float2(11, 7)) + t * 10)
                                    * cos(dot(p, float2(-6, 13)) - t * 8);
                        float swirl = sin(dot(p, float2(23, -17)) + 2 * folds - t * 13);
                        // Ease the radius to rest while the surface keeps flowing and cooling.
                        float spread = t * (1.5 - 0.5 * t * t);
                        float settling = 1 - smoothstep(0.65, 1, t);
                        float front = 1.04 * spread - 0.025 - radius
                                    + settling * smoothstep(0, 0.22, radius) * (0.055 * folds + 0.019 * swirl);
                        mask *= smoothstep(-0.02, 0.02, front);
                        float cooling = 1 - smoothstep(0.79, 1, t);
                        hot = (1 - smoothstep(0.015, 0.34, front)) * cooling;
                        ridge = (1 - smoothstep(0, 0.065, abs(front - 0.018))) * cooling;
                        float ripple = sin(front * 56 - t * 12 + folds * 1.8);
                        flowSlope = radial * (0.65 * ridge + 0.32 * ripple * hot);
                        flowSlope += float2(-radial.y, radial.x) * swirl * 0.16 * hot;
                        hot *= 0.85 + 0.15 * ripple;
                    }
                    if (mask <= coverage) continue;
                    // A rounded inward bevel follows straight edges and concave corners.
                    float2 dx = float2(3.0 / 256.0, 0);
                    float2 bevel = float2(GoldHeight(uv - dx, i) - GoldHeight(uv + dx, i),
                                         GoldHeight(uv - dx.yx, i) - GoldHeight(uv + dx.yx, i));
                    slope = 0.38 * bevel + flowSlope * 0.65;
                    coverage = mask;
                    heat = hot;
                    crest = ridge;
                }
                if (coverage <= 0) return color;

                // Keep the terrain normal map and emphasize the underlying mesh inclines.
                float3 reliefNormal = normalWS + float3(face.x, 0, face.z) * (0.55 * _GoldRelief);
                float3 n = SafeNormalize(reliefNormal + float3(slope.x, 0, slope.y));
                float3 viewDir = GetWorldSpaceNormalizeViewDir(positionWS);
                float3 halfDir = SafeNormalize(viewDir + sun.direction);
                float light = saturate(dot(n, sun.direction)) * saturate(sun.shadowAttenuation);
                float3 tint = saturate(_ChapterGoldTint.rgb);
                // The map's lowlands occupy the bottom few percent of the height range.
                // Compress the range to bring out small changes without clipping mountain peaks.
                float elevation = height / (height + 0.045);
                float detail = sqrt(saturate(dot(landColor, float3(0.2126, 0.7152, 0.0722))));
                float relief = lerp(0.60, 1.55, elevation) * lerp(0.72, 1.38, detail);
                // Height affects the body of the gold only. Keep specular and wave
                // brightness independent of relief, even when a whole slope faces the sun.
                float contrast = lerp(1.0, relief, clamp(_GoldRelief, 0.0, 1.5));
                float body = (0.28 + 0.47 * light) * contrast;
                float3 gold = tint * (body / (0.84 + 0.55 * body));
                float gloss = lerp(12.0, 96.0, saturate(_ChapterGoldSmoothness));
                float glint = pow(saturate(dot(n, halfDir)), gloss) * light;
                float3 specularTint = lerp(float3(1, 1, 1), tint, saturate(_ChapterGoldMetallic));
                gold += specularTint * glint * 0.18;
                // World-space drift keeps the glints anchored during camera movement.
                // Only the added light varies; the surface normals and mask stay fixed.
                if (_GoldShimmer > 0)
                {
                    float2 p = positionWS.xz * _GoldShimmerScale;
                    float drift = _Time.y * _GoldShimmerSpeed;
                    float broad = GoldNoise(p + float2(0.8, -0.45) * drift);
                    float fine = GoldNoise(p * 2.73 + float2(-0.55, 1.15) * drift);
                    float sparkle = smoothstep(0.55, 0.87, broad * 0.65 + fine * 0.35);
                    float3 warmLight = lerp(tint, float3(1.0, 0.85, 0.42), 0.48);
                    gold += warmLight * (_GoldShimmer * sparkle * (1.0 - heat));
                }
                gold += heat * tint * 0.16 + crest * float3(0.32, 0.22, 0.065);
                // Soft shoulder preserves the hue and limits peak intensity below 0.95.
                float peak = max(gold.r, max(gold.g, gold.b));
                float excess = max(peak - 0.65, 0.0);
                gold *= (0.65 + 0.30 * excess / (0.30 + excess)) / max(peak, 0.65);
                return lerp(color, gold, coverage);
            }


            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
            };


            struct Varyings
            {
                float4 positionHCS : SV_POSITION;

                float2 uv : TEXCOORD0;

                float3 positionWS : TEXCOORD1;

                float3 normalWS : TEXCOORD2;

                float3 tangentWS : TEXCOORD3;

                float3 bitangentWS : TEXCOORD4;

                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                    float4 shadowCoord : TEXCOORD5;
                #endif
            };


            Varyings vert(
                Attributes input
            )
            {
                Varyings output;


                VertexPositionInputs positionInputs =
                    GetVertexPositionInputs(
                        input.positionOS.xyz
                    );


                VertexNormalInputs normalInputs =
                    GetVertexNormalInputs(
                        input.normalOS
                    );


                output.positionHCS =
                    positionInputs.positionCS;


                output.positionWS =
                    positionInputs.positionWS;


                output.normalWS =
                    normalInputs.normalWS;


                output.uv =
                    input.uv;


                output.tangentWS =
                    TransformObjectToWorldDir(
                        input.tangentOS.xyz
                    );


                output.bitangentWS =
                    cross(
                        output.normalWS,
                        output.tangentWS
                    ) *
                    input.tangentOS.w;


                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                    output.shadowCoord = GetShadowCoord(positionInputs);
                #endif


                return output;
            }


            float SampleTerrainHeight(
                float3 positionWS
            )
            {
                float heightRange =
                    max(
                        _TerrainHeightMax -
                        _TerrainHeightMin,
                        0.0001
                    );


                float normalizedHeight =
                    (
                        positionWS.y -
                        _TerrainHeightMin
                    )
                    /
                    heightRange;


                return saturate(
                    normalizedHeight
                );
            }


            float3 SampleTerrainNormal(
                float2 uv
            )
            {
                float4 normalSample =
                    SAMPLE_TEXTURE2D(
                        _NormalMap,
                        sampler_NormalMap,
                        uv
                    );


                float3 normalTS =
                    UnpackNormal(
                        normalSample
                    );


                normalTS.xy *=
                    _NormalStrength;


                normalTS.z =
                    sqrt(
                        saturate(
                            1.0 -
                            dot(
                                normalTS.xy,
                                normalTS.xy
                            )
                        )
                    );


                return normalize(
                    normalTS
                );
            }


            float3 SampleTerrainTextureBlurred(
                float2 uv
            )
            {
                float blur =
                    _TerrainTextureBlur;


                if (blur <= 0.001)
                {
                    return SAMPLE_TEXTURE2D(
                        _TerrainTexture,
                        sampler_TerrainTexture,
                        uv
                    ).rgb;
                }


                float2 offset =
                    _TerrainTexture_TexelSize.xy *
                    blur *
                    4.0;


                float3 color =
                    float3(
                        0.0,
                        0.0,
                        0.0
                    );


                color +=
                    SAMPLE_TEXTURE2D(
                        _TerrainTexture,
                        sampler_TerrainTexture,
                        uv
                    ).rgb *
                    4.0;


                color +=
                    SAMPLE_TEXTURE2D(
                        _TerrainTexture,
                        sampler_TerrainTexture,
                        uv +
                        float2(
                            offset.x,
                            0.0
                        )
                    ).rgb *
                    2.0;


                color +=
                    SAMPLE_TEXTURE2D(
                        _TerrainTexture,
                        sampler_TerrainTexture,
                        uv -
                        float2(
                            offset.x,
                            0.0
                        )
                    ).rgb *
                    2.0;


                color +=
                    SAMPLE_TEXTURE2D(
                        _TerrainTexture,
                        sampler_TerrainTexture,
                        uv +
                        float2(
                            0.0,
                            offset.y
                        )
                    ).rgb *
                    2.0;


                color +=
                    SAMPLE_TEXTURE2D(
                        _TerrainTexture,
                        sampler_TerrainTexture,
                        uv -
                        float2(
                            0.0,
                            offset.y
                        )
                    ).rgb *
                    2.0;


                color +=
                    SAMPLE_TEXTURE2D(
                        _TerrainTexture,
                        sampler_TerrainTexture,
                        uv +
                        float2(
                            offset.x,
                            offset.y
                        )
                    ).rgb;


                color +=
                    SAMPLE_TEXTURE2D(
                        _TerrainTexture,
                        sampler_TerrainTexture,
                        uv +
                        float2(
                            offset.x,
                            -offset.y
                        )
                    ).rgb;


                color +=
                    SAMPLE_TEXTURE2D(
                        _TerrainTexture,
                        sampler_TerrainTexture,
                        uv +
                        float2(
                            -offset.x,
                            offset.y
                        )
                    ).rgb;


                color +=
                    SAMPLE_TEXTURE2D(
                        _TerrainTexture,
                        sampler_TerrainTexture,
                        uv -
                        float2(
                            offset.x,
                            offset.y
                        )
                    ).rgb;


                return color / 20.0;
            }


            float3 ProcessTerrainTexture(
                float2 uv
            )
            {
                float3 textureColor =
                    SampleTerrainTextureBlurred(
                        uv
                    );


                textureColor *=
                    _TerrainTextureBrightness;


                textureColor =
                    (
                        textureColor -
                        0.5
                    )
                    *
                    _TerrainTextureContrast
                    +
                    0.5;


                float luminance =
                    dot(
                        textureColor,
                        float3(
                            0.2126,
                            0.7152,
                            0.0722
                        )
                    );


                float3 grayscale =
                    float3(
                        luminance,
                        luminance,
                        luminance
                    );


                textureColor =
                    lerp(
                        grayscale,
                        textureColor,
                        _TerrainTextureSaturation
                    );


                return saturate(
                    textureColor
                );
            }


            float3 GetLandBiomeColor(
                float height
            )
            {
                float3 color =
                    float3(
                        1,
                        1,
                        1
                    );


                float mountain =
                    smoothstep(
                        _MountainStart -
                        _MountainBlend,

                        _MountainStart +
                        _MountainBlend,

                        height
                    );


                mountain *=
                    _MountainStrength;


                color =
                    lerp(
                        color,
                        color *
                        _MountainColor.rgb,
                        mountain
                    );


                float snow =
                    smoothstep(
                        _SnowStart -
                        _SnowBlend,

                        _SnowStart +
                        _SnowBlend,

                        height
                    );


                snow *=
                    _SnowStrength;


                color =
                    lerp(
                        color,
                        _SnowColor.rgb,
                        snow
                    );


                return color;
            }


            float GetInnerCoastEffect(
                float2 uv
            )
            {
                float2 uvDx =
                    ddx(uv);


                float2 uvDy =
                    ddy(uv);


                float2 stepX =
                    normalize(
                        uvDx
                    ) *
                    max(
                        length(uvDx),
                        0.000001
                    );


                float2 stepY =
                    normalize(
                        uvDy
                    ) *
                    max(
                        length(uvDy),
                        0.000001
                    );


                float width =
                    max(
                        _CoastInnerWidth,
                        0.0001
                    );


                float sampleStep =
                    max(
                        min(
                            length(stepX),
                            length(stepY)
                        ),
                        0.0001
                    );


                float sampleCount =
                    clamp(
                        ceil(
                            width /
                            sampleStep
                        ),
                        1.0,
                        8.0
                    );


                float coastFound =
                    0.0;


                for (
                    int i = 1;
                    i <= 8;
                    i++
                )
                {
                    if (
                        i >
                        (int)sampleCount
                    )
                    {
                        break;
                    }


                    float distance01 =
                        (float)i /
                        sampleCount;


                    float2 offsetX =
                        stepX *
                        (float)i;


                    float2 offsetY =
                        stepY *
                        (float)i;


                    float sampleLeft =
                        SAMPLE_TEXTURE2D(
                            _CoastDistance,
                            sampler_CoastDistance,
                            uv -
                            offsetX
                        ).r;


                    float sampleRight =
                        SAMPLE_TEXTURE2D(
                            _CoastDistance,
                            sampler_CoastDistance,
                            uv +
                            offsetX
                        ).r;


                    float sampleDown =
                        SAMPLE_TEXTURE2D(
                            _CoastDistance,
                            sampler_CoastDistance,
                            uv -
                            offsetY
                        ).r;


                    float sampleUp =
                        SAMPLE_TEXTURE2D(
                            _CoastDistance,
                            sampler_CoastDistance,
                            uv +
                            offsetY
                        ).r;


                    float leftCoast =
                        smoothstep(
                            0.75,
                            0.95,
                            sampleLeft
                        );


                    float rightCoast =
                        smoothstep(
                            0.75,
                            0.95,
                            sampleRight
                        );


                    float downCoast =
                        smoothstep(
                            0.75,
                            0.95,
                            sampleDown
                        );


                    float upCoast =
                        smoothstep(
                            0.75,
                            0.95,
                            sampleUp
                        );


                    float nearbyCoast =
                        max(
                            max(
                                leftCoast,
                                rightCoast
                            ),
                            max(
                                downCoast,
                                upCoast
                            )
                        );


                    float distanceFade =
                        1.0 -
                        smoothstep(
                            0.0,
                            1.0,
                            distance01
                        );


                    coastFound =
                        max(
                            coastFound,
                            nearbyCoast *
                            distanceFade
                        );
                }


                float softness =
                    max(
                        _CoastInnerSoftness,
                        0.0001
                    );


                coastFound =
                    smoothstep(
                        0.0,
                        softness,
                        coastFound
                    );


                return saturate(
                    coastFound
                );
            }


            float GetDayNightBlend(
                float3 positionWS,
                out float dawnGlow
            )
            {
                dawnGlow = 0.0;
                if (_ChapterNightMode != 0.0)
                    return step(0.0, _ChapterNightMode);

                if (dot(_DayNightDirectionWS.xyz, _DayNightDirectionWS.xyz) <= 0.0001)
                    return 0.0;

                float3 direction =
                    normalize(
                        _DayNightDirectionWS.xyz
                    );


                float signedPosition =
                    dot(
                        positionWS -
                        _DayNightPositionWS.xyz,
                        direction
                    );


                float feather =
                    max(
                        _DayNightTransition,
                        0.0001
                    );


                float nightBlend =
                    smoothstep(
                        -feather,
                        feather,
                        signedPosition
                    );

                dawnGlow = 1.0 - smoothstep(0.0, feather, abs(signedPosition));

                return saturate(
                    nightBlend
                );
            }


            half4 frag(
                Varyings input
            ) : SV_Target
            {
                float height = SampleTerrainHeight(input.positionWS);
                float land = 1.0;
                float depth = 0.0;
                if (_FlatMap > 0.5)
                {
                    // The source maps are imported as sRGB. Recover their grayscale data.
                    float3 data = float3(
                        SAMPLE_TEXTURE2D(_LandMask, sampler_TerrainTexture, input.uv).r,
                        SAMPLE_TEXTURE2D(_Elevation, sampler_TerrainTexture, input.uv).r,
                        SAMPLE_TEXTURE2D(_OceanDepth, sampler_TerrainTexture, input.uv).r);
                    #ifndef UNITY_COLORSPACE_GAMMA
                        data = LinearToSRGB(data);
                    #endif
                    land = smoothstep(0.35, 0.65, data.r);
                    height = data.g;
                    depth = data.b;
                }


                float innerCoast =
                    GetInnerCoastEffect(
                        input.uv
                    );


                float3 landBaseColor =
                    lerp(
                        float3(
                            1.0,
                            1.0,
                            1.0
                        ),

                        _CoastColor.rgb,

                        innerCoast
                    );


                float landBlend =
                    lerp(
                        1.0,
                        _CoastLandBlend,
                        innerCoast
                    );


                float3 biomeColor =
                    GetLandBiomeColor(
                        height
                    );


                landBaseColor =
                    lerp(
                        landBaseColor,
                        biomeColor,
                        landBlend
                    );


                float3 terrainTexture =
                    ProcessTerrainTexture(
                        input.uv
                    );


                float3 landColor =
                    lerp(
                        landBaseColor,
                        landBaseColor *
                        terrainTexture,
                        _TerrainTextureStrength
                    );


                float3 normalTS =
                    SampleTerrainNormal(
                        input.uv
                    );


                float3 normalWS =
                    normalize(
                        normalTS.x *
                        input.tangentWS

                        +

                        normalTS.y *
                        input.bitangentWS

                        +

                        normalTS.z *
                        input.normalWS
                    );


                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                    Light mainLight = GetMainLight(input.shadowCoord);
                #elif defined(MAIN_LIGHT_CALCULATE_SHADOWS)
                    // Select the cascade at the shaded pixel, where the shadows are sampled.
                    Light mainLight = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                #else
                    Light mainLight = GetMainLight();
                #endif


                float NdotL =
                    saturate(
                        dot(
                            normalWS,
                            mainLight.direction
                        )
                    );


                float shadowAttenuation =
                    mainLight.shadowAttenuation;


                float dawnGlow;
                float nightBlend =
                    GetDayNightBlend(
                        input.positionWS,
                        dawnGlow
                    );


                float3 diffuse =
                    landColor *
                    mainLight.color *
                    NdotL *
                    shadowAttenuation;


                float3 ambient =
                    landColor *
                    SampleSH(
                        normalWS
                    );


                float3 dayColor =
                    diffuse +
                    ambient;


                dayColor *=
                    _LightingStrength;

                float3 nightTexture =
                    SAMPLE_TEXTURE2D(
                        _NightTexture,
                        sampler_NightTexture,
                        input.uv
                    ).rgb;


                // Feather once so the day and night textures have equal weight at the boundary.
                float3 finalColor =
                    lerp(
                        dayColor,
                        nightTexture,
                        nightBlend * _NightTextureStrength
                    );

                finalColor += _DawnGlowColor.rgb * (_DawnGlowStrength * dawnGlow);
                if (_GoldCount > 0)
                    finalColor = PaintCompletedLand(finalColor, input.positionWS, normalWS, mainLight,
                                                    height, landColor);
                if (_FlatMap > 0.5)
                {
                    float3 water = lerp(_ShelfColor.rgb, _DeepColor.rgb, smoothstep(0, 0.55, depth));
                    float sun = saturate(mainLight.direction.y) * shadowAttenuation;
                    water *= 0.45 + 0.65 * mainLight.color * sun;
                    water *= lerp(1.0, 0.16, nightBlend);
                    water += _DawnGlowColor.rgb * (_DawnGlowStrength * dawnGlow);
                    finalColor = lerp(water, finalColor, land);
                }
                if (_GoldActive > 0)
                    finalColor += GoldBurst(input.positionWS.xz);

                return half4(
                    ApplyChapterSelection(finalColor, input.positionWS.xz),
                    1
                );
            }


            ENDHLSL
        }
    }
}

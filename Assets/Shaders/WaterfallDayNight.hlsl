#ifndef MIDAS_WATERFALL_DAY_NIGHT_INCLUDED
#define MIDAS_WATERFALL_DAY_NIGHT_INCLUDED

float4 _DayNightPositionWS;
float4 _DayNightDirectionWS;
float _WorldDayNightFeather;
float _ChapterNightMode;

half3 ApplyWaterfallDayNight(half3 color, float3 positionWS)
{
    float nightBlend = 0.0;
    if (_ChapterNightMode != 0.0)
    {
        nightBlend = step(0.0, _ChapterNightMode);
    }
    else
    {
        float2 direction = _DayNightDirectionWS.xz;
        if (dot(direction, direction) > 0.0001)
        {
            float distance = dot(positionWS.xz - _DayNightPositionWS.xz, normalize(direction));
            float feather = max(_WorldDayNightFeather, 0.0001);
            nightBlend = smoothstep(-feather, feather, distance);
        }
    }

    // Compress highlights around a dark midtone, then dim the resulting color.
    half3 nightColor = min(color, lerp(0.12h, color, 0.65h) * 0.45h);
    return lerp(color, nightColor, nightBlend);
}

#endif

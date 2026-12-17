#ifndef MIDAS_GOLD_BRIGHTNESS_INCLUDED
#define MIDAS_GOLD_BRIGHTNESS_INCLUDED

float GoldNoiseHash(float2 cell)
{
    float3 p = frac(float3(cell.xyx) * 0.1031);
    p += dot(p, p.yzx + 33.33);
    return frac((p.x + p.y) * p.z);
}

float GoldNoise(float2 uv)
{
    float2 cell = floor(uv);
    float2 blend = frac(uv);
    blend = blend * blend * (3.0 - 2.0 * blend);
    float bottom = lerp(GoldNoiseHash(cell), GoldNoiseHash(cell + float2(1, 0)), blend.x);
    float top = lerp(GoldNoiseHash(cell + float2(0, 1)), GoldNoiseHash(cell + 1.0), blend.x);
    return lerp(bottom, top, blend.y);
}

float GoldBrightness(float2 uv)
{
    float time = _Time.y;
    float2 drift = float2(0.8, -0.6) * (time * _GoldNoiseSpeed);
    float noise = GoldNoise(uv * _GoldNoiseScale + drift);
    float phase = time * _GoldPulseSpeed + noise * _GoldNoiseStrength;
    float pulse = 0.5 - 0.5 * cos(phase * TWO_PI);
    return lerp(_GoldBrightnessMin, _GoldBrightnessMax, pulse);
}

#endif

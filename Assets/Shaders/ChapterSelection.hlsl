TEXTURE2D(_ChapterSelectionMask);
SAMPLER(sampler_ChapterSelectionMask);
float4 _ChapterSelectionRegion;
float _ChapterSelectionOpacity;

float3 ApplyChapterSelection(float3 color, float2 worldXZ)
{
    UNITY_BRANCH
    if (_ChapterSelectionOpacity > 0)
    {
        float2 uv = (worldXZ - _ChapterSelectionRegion.xy) * _ChapterSelectionRegion.z + 0.5;
        UNITY_BRANCH
        if (all(abs(uv - 0.5) < 0.5))
        {
            float mask = SAMPLE_TEXTURE2D_LOD(_ChapterSelectionMask, sampler_ChapterSelectionMask, uv, 0).r;
            return lerp(color, float3(1.0, 0.55, 0.035), mask * _ChapterSelectionOpacity);
        }
    }
    return color;
}

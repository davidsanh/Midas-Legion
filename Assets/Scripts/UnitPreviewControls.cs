using System.Collections.Generic;
using UnityEngine;

public class UnitPreviewControls : MonoBehaviour
{
    [Header("Preview")]
    [SerializeField] private Transform previewModel;

    [Header("Gold Blend")]
    [SerializeField] private float goldBlendFadeSpeed = 3f;

    private readonly List<SkinnedMeshRenderer> skinnedMeshRenderers =
        new List<SkinnedMeshRenderer>();

    private readonly List<MaterialPropertyBlock> propertyBlocks =
        new List<MaterialPropertyBlock>();

    private static readonly int GoldBlendProperty =
        Shader.PropertyToID("_GoldBlend");

    private float currentGoldBlend = 0f;
    private float targetGoldBlend = 0f;

    private void Awake()
    {
        GatherRenderers();
        SetGoldBlendImmediate(0f);
    }

    private void Update()
    {
        if (skinnedMeshRenderers.Count == 0)
            return;

        currentGoldBlend = Mathf.MoveTowards(
            currentGoldBlend,
            targetGoldBlend,
            goldBlendFadeSpeed * Time.deltaTime
        );

        ApplyGoldBlend(currentGoldBlend);
    }

    // ============================================================
    // SETUP
    // ============================================================

    public void GatherRenderers()
    {
        skinnedMeshRenderers.Clear();
        propertyBlocks.Clear();

        if (previewModel == null)
            return;

        SkinnedMeshRenderer[] renderers =
            previewModel.GetComponentsInChildren<SkinnedMeshRenderer>(
                true
            );

        foreach (SkinnedMeshRenderer renderer in renderers)
        {
            skinnedMeshRenderers.Add(renderer);
            propertyBlocks.Add(new MaterialPropertyBlock());
        }
    }

    // ============================================================
    // GOLD BLEND
    // ============================================================

    public void SetGoldBlendTarget(float value)
    {
        targetGoldBlend = Mathf.Clamp01(value);
    }

    public void FadeGoldIn()
    {
        SetGoldBlendTarget(1f);
    }

    public void FadeGoldOut()
    {
        SetGoldBlendTarget(0f);
    }

    public void SetGoldBlendImmediate(float value)
    {
        value = Mathf.Clamp01(value);

        currentGoldBlend = value;
        targetGoldBlend = value;

        ApplyGoldBlend(value);
    }

    private void ApplyGoldBlend(float value)
    {
        for (int i = 0; i < skinnedMeshRenderers.Count; i++)
        {
            SkinnedMeshRenderer renderer = skinnedMeshRenderers[i];

            if (renderer == null)
                continue;

            MaterialPropertyBlock propertyBlock = propertyBlocks[i];

            renderer.GetPropertyBlock(propertyBlock);

            propertyBlock.SetFloat(
                GoldBlendProperty,
                value
            );

            renderer.SetPropertyBlock(propertyBlock);
        }
    }

    // ============================================================
    // ACCESS
    // ============================================================

    public Transform GetPreviewModel()
    {
        return previewModel;
    }

    public int GetRendererCount()
    {
        return skinnedMeshRenderers.Count;
    }
}
using UnityEngine;

public class GoldSeaFX : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SkinnedMeshRenderer meshRenderer;

    [Header("Blend Shape")]
    [SerializeField] private int blendShapeIndex = 0;

    [Header("Animation")]
    [SerializeField] private AnimationCurve curve = AnimationCurve.EaseInOut(0, 1, 1, 0);
    [SerializeField] private float speedMultiplier = 1f;

    private float progress;

    private void Start()
    {
        progress = 0f;
        meshRenderer.SetBlendShapeWeight(blendShapeIndex, 100f);
    }

    private void Update()
    {
        progress += Time.deltaTime * speedMultiplier;

        float value = curve.Evaluate(Mathf.Clamp01(progress));

        meshRenderer.SetBlendShapeWeight(blendShapeIndex, value * 100f);

        if (progress >= 1f)
            enabled = false;
    }
}
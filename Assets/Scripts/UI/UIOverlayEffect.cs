using UnityEngine;
using UnityEngine.UI;

public class UIOverlayEffect : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Image overlayImage;

    [Header("Blur")]
    [Range(0f, 10f)]
    [SerializeField] private float blurStrength = 3f;

    [Header("Transition")]
    [SerializeField] private float transitionDuration = 0.25f;

    private Material runtimeMaterial;

    private float currentAlpha;
    private float targetAlpha;

    private void Awake()
    {
        if (overlayImage == null)
        {
            overlayImage =
                GetComponent<Image>();
        }

        if (overlayImage == null)
        {
            Debug.LogError(
                "[UIOverlayEffect] No Image component found."
            );

            return;
        }

        if (overlayImage.material == null)
        {
            Debug.LogError(
                "[UIOverlayEffect] No material assigned to the overlay Image."
            );

            return;
        }

        runtimeMaterial =
            new Material(
                overlayImage.material
            );

        runtimeMaterial.name =
            "UI Overlay Effect Runtime";

        overlayImage.material =
            runtimeMaterial;

        currentAlpha = 0f;
        targetAlpha = 0f;

        overlayImage.enabled = false;

        UpdateAlpha();

        UIBlurRendererFeature.SetBlurActive(
            false
        );
    }

    private void Update()
    {
        if (runtimeMaterial == null)
            return;

        if (!Mathf.Approximately(
                currentAlpha,
                targetAlpha))
        {
            currentAlpha =
                Mathf.MoveTowards(
                    currentAlpha,
                    targetAlpha,
                    Time.unscaledDeltaTime /
                    Mathf.Max(
                        transitionDuration,
                        0.001f
                    )
                );

            UpdateAlpha();
        }

        if (
            Mathf.Approximately(
                currentAlpha,
                0f
            ) &&
            Mathf.Approximately(
                targetAlpha,
                0f
            ) &&
            overlayImage.enabled
        )
        {
            overlayImage.enabled = false;

            UIBlurRendererFeature.SetBlurActive(
                false
            );
        }
    }

    public void Show()
    {
        if (overlayImage == null)
            return;

        overlayImage.enabled = true;

        targetAlpha = 1f;

        UIBlurRendererFeature.SetBlurStrength(
            blurStrength
        );

        UIBlurRendererFeature.SetBlurActive(
            true
        );
    }

    public void Hide()
    {
        if (overlayImage == null)
            return;

        targetAlpha = 0f;
    }

    public void SetBlurStrength(float value)
    {
        blurStrength =
            Mathf.Clamp(
                value,
                0f,
                10f
            );

        UIBlurRendererFeature.SetBlurStrength(
            blurStrength
        );
    }

    public bool IsVisible()
    {
        return targetAlpha > 0f;
    }

    private void UpdateAlpha()
    {
        if (runtimeMaterial == null)
            return;

        runtimeMaterial.SetFloat(
            "_OverlayAlpha",
            currentAlpha
        );
    }

    private void OnDestroy()
    {
        UIBlurRendererFeature.SetBlurActive(
            false
        );

        if (runtimeMaterial != null)
        {
            Destroy(
                runtimeMaterial
            );
        }
    }
}
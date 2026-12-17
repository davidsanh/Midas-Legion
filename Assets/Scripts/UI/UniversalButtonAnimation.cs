using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent, RequireComponent(typeof(Button))]
[AddComponentMenu("UI/Universal Button Animation")]
public sealed class UniversalButtonAnimation : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Hover transform")]
    [Tooltip("Assign the label, artwork, or other visuals to animate. Leave empty for glow only.")]
    [SerializeField] private RectTransform[] scaleTargets = System.Array.Empty<RectTransform>();
    [Tooltip("Multiplier relative to each target's starting size. Use less than 1 to shrink.")]
    [SerializeField, Min(0f)] private float hoverScale = 1.1f;
    [Tooltip("Transition speed in inverse seconds. Zero changes instantly.")]
    [SerializeField, Min(0f)] private float scaleSpeed = 5f;
    [SerializeField] private Vector2 hoverOffset = Vector2.zero;

    [Header("Glow")]
    [Tooltip("Optional glow image or group. A CanvasGroup is added at runtime if needed.")]
    [SerializeField] private GameObject glowTarget = null;
    [SerializeField, Range(0f, 1f)] private float normalGlowAlpha = 0f;
    [SerializeField, Range(0f, 1f)] private float hoverGlowAlpha = 1f;
    [SerializeField, Min(0f)] private float glowSpeed = 10f;

    private Button button;
    private CanvasGroup glow;
    private bool activatedGlow;
    private bool hovered;
    private float scaleProgress, glowProgress;
    private (RectTransform target, Vector3 scale, Vector2 position)[] originals;

    private void OnEnable()
    {
        button = GetComponent<Button>();
        hovered = false;
        scaleProgress = glowProgress = 0f;
        if (originals == null || originals.Length != scaleTargets.Length)
            originals = new (RectTransform, Vector3, Vector2)[scaleTargets.Length];
        for (int i = 0; i < scaleTargets.Length; i++)
        {
            var target = scaleTargets[i];
            originals[i] = target ? (target, target.localScale, target.anchoredPosition) : default;
        }

        // Never make the button itself or one of its ancestors transparent.
        if (!glowTarget || transform.IsChildOf(glowTarget.transform)) return;
        if (!glowTarget.TryGetComponent(out glow))
            glow = glowTarget.AddComponent<CanvasGroup>();
        glow.blocksRaycasts = false;
        glow.alpha = normalGlowAlpha;
        activatedGlow = !glowTarget.activeSelf;
        if (activatedGlow) glowTarget.SetActive(true);
    }

    public void OnPointerEnter(PointerEventData eventData) => hovered = true;
    public void OnPointerExit(PointerEventData eventData) => hovered = false;

    private void Update()
    {
        float goal = hovered && button.isActiveAndEnabled && button.IsInteractable() ? 1f : 0f;
        if (scaleProgress != goal)
        {
            scaleProgress = Advance(scaleProgress, goal, scaleSpeed);
            ApplyTransform(Mathf.SmoothStep(0f, 1f, scaleProgress));
        }
        if (glow && glowProgress != goal)
        {
            glowProgress = Advance(glowProgress, goal, glowSpeed);
            glow.alpha = Mathf.SmoothStep(normalGlowAlpha, hoverGlowAlpha, glowProgress);
        }
    }

    private static float Advance(float current, float goal, float speed) =>
        speed <= 0f ? goal : Mathf.MoveTowards(current, goal, speed * Time.unscaledDeltaTime);

    private void ApplyTransform(float progress)
    {
        float multiplier = Mathf.Lerp(1f, hoverScale, progress);
        foreach (var (target, scale, position) in originals)
        {
            if (!target) continue;
            target.localScale = scale * multiplier;
            if (hoverOffset != Vector2.zero)
                target.anchoredPosition = position + hoverOffset * progress;
        }
    }

    private void OnDisable()
    {
        if (scaleProgress != 0f) ApplyTransform(0f);
        if (glow)
        {
            glow.alpha = normalGlowAlpha;
            if (activatedGlow) glow.gameObject.SetActive(false);
        }
        glow = null;
    }
}

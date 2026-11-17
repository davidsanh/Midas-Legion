using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UnitHealthBar : MonoBehaviour
{
    // ============================================================
    // HEALTH ANIMATION
    // ============================================================

    [Header("Health Animation")]

    [Tooltip("How quickly the displayed health catches up to actual health.")]
    [SerializeField]
    private float healthAnimationSpeed = 5f;

    [Header("Health Colors")]
    [SerializeField] private Color fullHealthColor = Color.green;
    [SerializeField] private Color halfHealthColor = Color.yellow;
    [SerializeField] private Color lowHealthColor = Color.red;
    [SerializeField] private Color emptyHealthColor = Color.black;
    [SerializeField] private Color enemyHealthColor = Color.red;

    [Header("Damage Pop")]
    [SerializeField, Min(1f)] private float healthPopScale = 1.15f;
    [SerializeField, Min(0.01f)] private float healthPopDuration = 0.2f;

    private Graphic healthFill;
    private GameObject voidStatusIcon;
    private float healthPopStartTime;
    private bool healthPopPlaying;


    // ============================================================
    // CAMERA / POSITION
    // ============================================================

    [Header("Camera & Position")]

    [Tooltip(
        "Camera distance where the health bar uses its original prefab scale."
    )]
    [SerializeField]
    private float referenceDistance = 15f;


    [Tooltip("Smallest allowed health bar scale.")]
    [SerializeField]
    private float minimumScale = 0.65f;


    [Tooltip("Largest allowed health bar scale.")]
    [SerializeField]
    private float maximumScale = 1.25f;


    [Tooltip("How quickly the health bar responds to camera zoom.")]
    [SerializeField]
    private float scaleSmoothSpeed = 10f;


    // ============================================================
    // DAMAGE TEXT
    // ============================================================

    [Header("Damage Text")]

    [Tooltip("Text used to display the damage amount.")]
    [SerializeField]
    private TMP_Text damageText;


    [Tooltip("CanvasGroup used to fade the damage text.")]
    [SerializeField]
    private CanvasGroup damageCanvasGroup;


    [Tooltip(
        "How large the damage text becomes immediately when damage is received."
    )]
    [SerializeField]
    private float damageStartScale = 1.35f;


    [Tooltip(
        "Final scale of the damage text after the animation finishes."
    )]
    [SerializeField]
    private float damageEndScale = 1f;


    [Tooltip("How long the damage text animation lasts.")]
    [SerializeField]
    private float damageAnimationDuration = 0.5f;


    [Tooltip(
        "Whether the damage text should automatically hide after the animation."
    )]
    [SerializeField]
    private bool hideDamageTextOnFinish = true;


    // ============================================================
    // REFERENCES
    // ============================================================

    private Slider slider;

    private UnitBehavior unit;

    private Camera mainCamera;

    private RectTransform healthBarRect;

    private Transform damageTextTransform;


    // ============================================================
    // HEALTH
    // ============================================================

    private float targetValue;

    private float displayedValue;

    private float lastKnownHealth;


    // ============================================================
    // SCALE
    // ============================================================

    private Vector3 baseScale;

    private float currentScaleMultiplier;


    // ============================================================
    // DAMAGE ANIMATION
    // ============================================================

    private float damageAnimationTimer;

    private bool damageAnimationPlaying;


    // ============================================================
    // UNITY
    // ============================================================

    private void Awake()
    {
        foreach (Graphic graphic in GetComponentsInChildren<Graphic>(true))
            graphic.raycastTarget = false;

        // --------------------------------------------------------
        // REFERENCES
        // --------------------------------------------------------

        slider =
            GetComponentInChildren<Slider>();

        if (slider != null && slider.fillRect != null)
            healthFill = slider.fillRect.GetComponent<Graphic>();


        healthBarRect =
            GetComponent<RectTransform>();

        CreateStatusIcon();


        mainCamera =
            Camera.main;


        // --------------------------------------------------------
        // BASE SCALE
        // --------------------------------------------------------

        baseScale =
            transform.localScale;


        currentScaleMultiplier = 1f;


        // --------------------------------------------------------
        // DAMAGE TEXT
        // --------------------------------------------------------

        if (damageText != null)
        {
            damageTextTransform =
                damageText.transform;

            damageTextTransform.localScale =
                Vector3.one * damageEndScale;
        }


        if (damageCanvasGroup == null &&
            damageText != null)
        {
            damageCanvasGroup =
                damageText.GetComponent<CanvasGroup>();
        }


        if (damageCanvasGroup != null)
        {
            damageCanvasGroup.alpha = 0f;
        }


        // --------------------------------------------------------
        // SLIDER
        // --------------------------------------------------------

        if (slider == null)
        {
            Debug.LogError(
                "UnitHealthBar: No Slider found in health bar prefab.");
        }
    }


    // The manager keeps checking culled bars so they can become visible again.
    public void Tick(Camera camera, RectTransform container, Camera uiCamera)
    {
        mainCamera = camera;
        bool visible = unit != null && unit.isActiveAndEnabled && camera != null;
        Vector3 viewport = Vector3.zero;
        if (visible)
        {
            Vector3 position = unit.transform.position + Vector3.up * unit.healthBarHeight;
            viewport = camera.WorldToViewportPoint(position);
            visible = viewport.z >= camera.nearClipPlane && viewport.z <= camera.farClipPlane
                && viewport.x >= 0f && viewport.x <= 1f
                && viewport.y >= 0f && viewport.y <= 1f;
        }
        if (gameObject.activeSelf != visible)
        {
            gameObject.SetActive(visible);
            if (visible)
                SetHealthImmediate();
        }
        if (!visible)
            return;

        UpdateStatusIcon();

        Vector3 screenPosition = camera.ViewportToScreenPoint(viewport);
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
            container, screenPosition, uiCamera, out Vector2 localPosition))
        {
            if ((healthBarRect.anchoredPosition - localPosition).sqrMagnitude > 0.0001f)
                healthBarRect.anchoredPosition = localPosition;
        }
        UpdateScale();
        UpdateHealthAnimation();
        UpdateDamageAnimation();
    }
    // ============================================================
    // INITIALIZE
    // ============================================================

    /// <summary>
    /// Assigns the Unit represented by this health bar.
    /// </summary>
    public void Initialize(UnitBehavior targetUnit)
    {
        unit = targetUnit;

        UpdateStatusIcon();


        if (unit == null)
            return;


        if (mainCamera == null)
        {
            mainCamera =
                Camera.main;
        }


        // --------------------------------------------------------
        // HEALTH
        // --------------------------------------------------------

        float healthValue =
            GetHealthPercentage();


        targetValue =
            healthValue;


        displayedValue =
            healthValue;


        lastKnownHealth =
            unit.currentHealth;


        if (slider != null)
        {
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = displayedValue;
        }


        // --------------------------------------------------------
        // DAMAGE TEXT
        // --------------------------------------------------------

        ResetDamageAnimation();

        healthPopPlaying = false;
        UpdateHealthColor();


        // --------------------------------------------------------
        // SCALE
        // --------------------------------------------------------

        currentScaleMultiplier = 1f;

        transform.localScale =
            baseScale;
    }


    // ============================================================
    // POSITION
    // ============================================================

    // ============================================================
    // SCALE
    // ============================================================

    private void CreateStatusIcon()
    {
        // A child of the bar inherits its position, zoom scale and Tab visibility.
        voidStatusIcon = new GameObject("Void Empowerment", typeof(RectTransform),
            typeof(CanvasRenderer), typeof(UnitStatusIcon));
        voidStatusIcon.layer = gameObject.layer;
        var rect = (RectTransform)voidStatusIcon.transform;
        rect.SetParent(healthBarRect, false);
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, 1f);
        rect.pivot = new Vector2(.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, 3f);
        rect.sizeDelta = new Vector2(16f, 16f);
        var icon = voidStatusIcon.GetComponent<UnitStatusIcon>();
        icon.color = new Color(.15f, .55f, 1f, 1f);
        icon.raycastTarget = false;
        voidStatusIcon.SetActive(false);
    }

    private void UpdateStatusIcon()
    {
        bool active = unit != null && unit.CurrentState != UnitState.Dead &&
            unit.Statuses != null && unit.Statuses.Has(UnitStatusController.VoidEmpowerment);
        if (voidStatusIcon != null && voidStatusIcon.activeSelf != active)
            voidStatusIcon.SetActive(active);
    }

    private void UpdateScale()
    {
        if (unit == null)
            return;


        if (mainCamera == null)
        {
            mainCamera =
                Camera.main;


            if (mainCamera == null)
                return;
        }


        // --------------------------------------------------------
        // CAMERA DISTANCE
        // --------------------------------------------------------

        float distance =
            Vector3.Distance(
                mainCamera.transform.position,
                unit.transform.position);


        // --------------------------------------------------------
        // PROTECT AGAINST ZERO
        // --------------------------------------------------------

        distance =
            Mathf.Max(
                distance,
                0.01f);


        float reference =
            Mathf.Max(
                referenceDistance,
                0.01f);


        // --------------------------------------------------------
        // CALCULATE SCALE
        //
        // Close camera:
        //      larger bar
        //
        // Far camera:
        //      smaller bar
        // --------------------------------------------------------

        float targetScaleMultiplier =
            reference / distance;


        // --------------------------------------------------------
        // CLAMP
        // --------------------------------------------------------

        targetScaleMultiplier =
            Mathf.Clamp(
                targetScaleMultiplier,
                minimumScale,
                maximumScale);


        // --------------------------------------------------------
        // SMOOTH
        // --------------------------------------------------------

        currentScaleMultiplier =
            Mathf.Lerp(
                currentScaleMultiplier,
                targetScaleMultiplier,
                scaleSmoothSpeed *
                Time.deltaTime);


        // --------------------------------------------------------
        // APPLY
        // --------------------------------------------------------

        ApplyHealthBarScale();
    }

    private void ApplyHealthBarScale()
    {
        float popMultiplier = 1f;
        if (healthPopPlaying)
        {
            float progress = Mathf.Clamp01((Time.time - healthPopStartTime) /
                Mathf.Max(healthPopDuration, 0.01f));
            // Start at full size immediately, then ease smoothly back to normal.
            popMultiplier = Mathf.Lerp(healthPopScale, 1f,
                1f - (1f - progress) * (1f - progress));
            if (progress >= 1f)
                healthPopPlaying = false;
        }

        Vector3 desiredScale = baseScale * currentScaleMultiplier * popMultiplier;
        if ((transform.localScale - desiredScale).sqrMagnitude > 0.000001f)
            transform.localScale = desiredScale;

        // Keep the flash updating even after the health value stops changing.
        UpdateHealthColor();
    }


    // ============================================================
    // REFRESH
    // ============================================================

    /// <summary>
    /// Tells this health bar that its Unit's health changed.
    ///
    /// The health bar determines whether the change was damage
    /// and handles the damage number animation itself.
    /// </summary>
    public void Refresh()
    {
        if (unit == null)
            return;


        float currentHealth =
            unit.currentHealth;


        // --------------------------------------------------------
        // DETECT DAMAGE
        // --------------------------------------------------------

        float damageTaken =
            lastKnownHealth -
            currentHealth;


        if (damageTaken > 0)
        {
            healthPopStartTime = Time.time;
            healthPopPlaying = true;
            ApplyHealthBarScale();

            PlayDamageAnimation(
                damageTaken);
        }


        // --------------------------------------------------------
        // UPDATE HEALTH
        // --------------------------------------------------------

        targetValue =
            GetHealthPercentage();


        // --------------------------------------------------------
        // REMEMBER HEALTH
        // --------------------------------------------------------

        lastKnownHealth =
            currentHealth;
    }


    // ============================================================
    // HEALTH ANIMATION
    // ============================================================

    private void UpdateHealthAnimation()
    {
        if (slider == null)
            return;


        if (Mathf.Approximately(
                displayedValue,
                targetValue))
        {
            return;
        }


        displayedValue =
            Mathf.MoveTowards(
                displayedValue,
                targetValue,
                healthAnimationSpeed *
                Time.deltaTime);


        slider.value =
            displayedValue;

        UpdateHealthColor();
    }

    private void UpdateHealthColor()
    {
        if (healthFill == null)
            return;

        float health = Mathf.Clamp01(displayedValue);
        // Enemies stay red as health drains; other units use the health gradient.
        Color color = unit != null && unit.Faction == Faction.Enemy
            ? enemyHealthColor
            : health <= 0.2f
            ? Color.Lerp(emptyHealthColor, lowHealthColor, health / 0.2f)
            : health <= 0.5f
                ? Color.Lerp(lowHealthColor, halfHealthColor, (health - 0.2f) / 0.3f)
                : Color.Lerp(halfHealthColor, fullHealthColor, (health - 0.5f) / 0.5f);

        if (healthPopPlaying)
        {
            float progress = Mathf.Clamp01((Time.time - healthPopStartTime) /
                Mathf.Max(healthPopDuration, 0.01f));
            float easedProgress = 1f - (1f - progress) * (1f - progress);
            Color flashColor = new Color(1f, 1f, 1f, color.a);
            color = Color.Lerp(flashColor, color, easedProgress);
        }

        if (healthFill.color != color)
            healthFill.color = color;
    }


    // ============================================================
    // HEALTH PERCENTAGE
    // ============================================================

    private float GetHealthPercentage()
    {
        if (unit == null)
            return 0f;


        if (unit.maximumHealth <= 0)
            return 0f;


        return Mathf.Clamp01(
            (float)unit.currentHealth /
            unit.maximumHealth);
    }


    // ============================================================
    // DAMAGE ANIMATION
    // ============================================================

    private void PlayDamageAnimation(
        float damage)
    {
        if (damageText == null)
            return;


        // --------------------------------------------------------
        // CANCEL PREVIOUS ANIMATION
        // --------------------------------------------------------

        damageAnimationPlaying = false;

        damageAnimationTimer = 0f;


        // --------------------------------------------------------
        // SET DAMAGE TEXT
        // --------------------------------------------------------

        damageText.text =
            damage.ToString();


        // --------------------------------------------------------
        // INSTANTLY RESET SCALE
        // --------------------------------------------------------

        if (damageTextTransform != null)
        {
            damageTextTransform.localScale =
                Vector3.one *
                damageStartScale;
        }


        // --------------------------------------------------------
        // INSTANTLY RESET ALPHA
        // --------------------------------------------------------

        if (damageCanvasGroup != null)
        {
            damageCanvasGroup.alpha =
                1f;
        }


        // --------------------------------------------------------
        // START
        // --------------------------------------------------------

        damageAnimationPlaying = true;
    }


    // ============================================================
    // UPDATE DAMAGE ANIMATION
    // ============================================================

    private void UpdateDamageAnimation()
    {
        if (!damageAnimationPlaying)
            return;


        damageAnimationTimer +=
            Time.deltaTime;


        float duration =
            Mathf.Max(
                damageAnimationDuration,
                0.001f);


        float normalizedTime =
            Mathf.Clamp01(
                damageAnimationTimer /
                duration);


        // --------------------------------------------------------
        // SCALE
        // --------------------------------------------------------

        if (damageTextTransform != null)
        {
            float scale =
                Mathf.Lerp(
                    damageStartScale,
                    damageEndScale,
                    normalizedTime);


            damageTextTransform.localScale =
                Vector3.one *
                scale;
        }


        // --------------------------------------------------------
        // FADE
        // --------------------------------------------------------

        if (damageCanvasGroup != null)
        {
            damageCanvasGroup.alpha =
                Mathf.Lerp(
                    1f,
                    0f,
                    normalizedTime);
        }


        // --------------------------------------------------------
        // FINISHED
        // --------------------------------------------------------

        if (normalizedTime >= 1f)
        {
            damageAnimationPlaying =
                false;


            if (hideDamageTextOnFinish &&
                damageCanvasGroup != null)
            {
                damageCanvasGroup.alpha =
                    0f;
            }
        }
    }


    // ============================================================
    // RESET DAMAGE ANIMATION
    // ============================================================

    private void ResetDamageAnimation()
    {
        damageAnimationPlaying =
            false;


        damageAnimationTimer =
            0f;


        if (damageTextTransform != null)
        {
            damageTextTransform.localScale =
                Vector3.one *
                damageEndScale;
        }


        if (damageCanvasGroup != null)
        {
            damageCanvasGroup.alpha =
                0f;
        }


        if (damageText != null)
        {
            damageText.text =
                "";
        }
    }


    // ============================================================
    // FORCE SET
    // ============================================================

    /// <summary>
    /// Immediately sets the displayed health without animation.
    /// Useful for initialization, respawning, etc.
    /// </summary>
    public void SetHealthImmediate()
    {
        if (unit == null)
            return;


        float healthValue =
            GetHealthPercentage();


        targetValue =
            healthValue;


        displayedValue =
            healthValue;


        lastKnownHealth =
            unit.currentHealth;


        if (slider != null)
        {
            slider.value =
                displayedValue;
        }


        ResetDamageAnimation();
        healthPopPlaying = false;
        ApplyHealthBarScale();
        UpdateHealthColor();
    }
}

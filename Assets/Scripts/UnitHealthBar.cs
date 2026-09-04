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
        // --------------------------------------------------------
        // REFERENCES
        // --------------------------------------------------------

        slider =
            GetComponentInChildren<Slider>();


        healthBarRect =
            GetComponent<RectTransform>();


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


    private void Update()
    {
        if (unit == null)
            return;


        UpdatePosition();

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

    private void UpdatePosition()
    {
        if (unit == null)
            return;


        if (healthBarRect == null)
            return;


        if (mainCamera == null)
        {
            mainCamera =
                Camera.main;


            if (mainCamera == null)
                return;
        }


        // --------------------------------------------------------
        // UNIT HEIGHT
        // --------------------------------------------------------

        Vector3 worldPosition =
            unit.transform.position;


        worldPosition.y +=
            unit.healthBarHeight;


        // --------------------------------------------------------
        // WORLD → SCREEN
        // --------------------------------------------------------

        Vector3 screenPosition =
            mainCamera.WorldToScreenPoint(
                worldPosition);


        // --------------------------------------------------------
        // SCREEN → UI
        // --------------------------------------------------------

        RectTransform parentRect =
            healthBarRect.parent as RectTransform;


        if (parentRect != null)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                parentRect,
                screenPosition,
                null,
                out Vector2 localPosition);


            healthBarRect.anchoredPosition =
                localPosition;
        }
        else
        {
            healthBarRect.position =
                screenPosition;
        }
    }


    // ============================================================
    // SCALE
    // ============================================================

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

        transform.localScale =
            baseScale *
            currentScaleMultiplier;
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
    }
}
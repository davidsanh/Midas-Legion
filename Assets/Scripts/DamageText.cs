using TMPro;
using UnityEngine;

public class DamageText : MonoBehaviour
{
    // ============================================================
    // REFERENCES
    // ============================================================

    [Header("References")]

    [Tooltip("TextMeshPro component displaying the damage.")]
    [SerializeField]
    private TMP_Text damageText;

    [Tooltip("CanvasGroup used for fading.")]
    [SerializeField]
    private CanvasGroup canvasGroup;


    // ============================================================
    // MOVEMENT
    // ============================================================

    [Header("Movement")]

    [Tooltip("How far the damage text moves during its lifetime.")]
    [SerializeField]
    private float movementDistance = 0.5f;

    [Tooltip(
        "Maximum angle away from the hit direction. " +
        "0 = exactly away from attacker."
    )]
    [Range(0f, 180f)]
    [SerializeField]
    private float movementConeAngle = 45f;

    [Tooltip(
        "How strongly the damage text moves upward. " +
        "Higher values create a more vertical arc."
    )]
    [SerializeField]
    private float upwardMovement = 0.5f;


    // ============================================================
    // SCALE
    // ============================================================

    [Header("Scale")]

    [Tooltip("Scale when the damage number appears.")]
    [SerializeField]
    private float startScale = 1.25f;

    [Tooltip("Normal scale after the initial pop.")]
    [SerializeField]
    private float normalScale = 1f;

    [Tooltip("How quickly the initial scale pop settles.")]
    [SerializeField]
    private float scaleAnimationTime = 0.1f;


    // ============================================================
    // FADE
    // ============================================================

    [Header("Fade")]

    [Tooltip("How long the damage number remains visible.")]
    [SerializeField]
    private float lifetime = 0.8f;

    [Tooltip("How long the damage number takes to fade out.")]
    [SerializeField]
    private float fadeDuration = 0.4f;


    // ============================================================
    // MANAGER
    // ============================================================

    private DamageTextManager manager;


    // ============================================================
    // UI
    // ============================================================

    private RectTransform rectTransform;


    // ============================================================
    // WORLD POSITION
    // ============================================================

    /// <summary>
    /// Current world-space position of the damage number.
    ///
    /// This belongs to the DamageText itself so each damage
    /// number owns its own world-space state.
    /// </summary>
    private Vector3 worldPosition;


    // ============================================================
    // MOVEMENT
    // ============================================================

    private Vector3 movementDirection;


    // ============================================================
    // ANIMATION
    // ============================================================

    private float animationTimer;

    private float currentScale;


    // ============================================================
    // UNITY
    // ============================================================

    private void Awake()
    {
        rectTransform =
            GetComponent<RectTransform>();


        if (damageText == null)
        {
            damageText =
                GetComponentInChildren<TMP_Text>();
        }


        if (canvasGroup == null)
        {
            canvasGroup =
                GetComponent<CanvasGroup>();
        }


        if (rectTransform == null)
        {
            Debug.LogError(
                "DamageText: No RectTransform found."
            );
        }


        if (damageText == null)
        {
            Debug.LogError(
                "DamageText: No TMP_Text found."
            );
        }


        if (canvasGroup == null)
        {
            Debug.LogError(
                "DamageText: No CanvasGroup found."
            );
        }
    }


    private void Update()
    {
        if (manager == null)
            return;


        UpdateAnimation();


        UpdateWorldPosition();
    }


    // ============================================================
    // INITIALIZE
    // ============================================================

    public void Initialize(
        DamageTextManager damageTextManager)
    {
        manager =
            damageTextManager;
    }


    // ============================================================
    // PLAY
    // ============================================================

    /// <summary>
    /// Starts a new damage number animation.
    /// </summary>
    ///
    /// <param name="damage">
    /// Damage amount to display.
    /// </param>
    ///
    /// <param name="hitWorldPosition">
    /// World-space location of the hit.
    /// </param>
    ///
    /// <param name="hitDirection">
    /// Direction from attacker toward the target.
    /// Damage text moves generally in this direction.
    /// </param>
    public void Play(
        int damage,
        Vector3 hitWorldPosition,
        Vector3 hitDirection)
    {
        // --------------------------------------------------------
        // STORE WORLD POSITION
        // --------------------------------------------------------

        worldPosition =
            hitWorldPosition;


        // --------------------------------------------------------
        // DAMAGE
        // --------------------------------------------------------

        if (damageText != null)
        {
            damageText.text =
                damage.ToString();
        }


        // --------------------------------------------------------
        // MOVEMENT DIRECTION
        // --------------------------------------------------------

        movementDirection =
            GetRandomDirectionInCone(
                hitDirection);


        // --------------------------------------------------------
        // RESET ANIMATION
        // --------------------------------------------------------

        animationTimer = 0f;


        currentScale =
            startScale;


        // --------------------------------------------------------
        // SCALE
        // --------------------------------------------------------

        if (rectTransform != null)
        {
            rectTransform.localScale =
                Vector3.one *
                startScale;
        }


        // --------------------------------------------------------
        // FADE
        // --------------------------------------------------------

        if (canvasGroup != null)
        {
            canvasGroup.alpha = 1f;
        }


        // --------------------------------------------------------
        // INITIAL POSITION
        // --------------------------------------------------------

        UpdateWorldPosition();
    }


    // ============================================================
    // RANDOM CONE DIRECTION
    // ============================================================

    /// <summary>
    /// Generates a random direction inside a cone centered
    /// around the supplied hit direction.
    ///
    /// The hit direction points:
    ///
    /// Attacker → Target
    ///
    /// Therefore the damage number naturally travels away
    /// from the attacker.
    /// </summary>
    private Vector3 GetRandomDirectionInCone(
        Vector3 hitDirection)
    {
        // --------------------------------------------------------
        // FALLBACK
        // --------------------------------------------------------

        if (hitDirection.sqrMagnitude < 0.0001f)
        {
            hitDirection =
                Vector3.up;
        }


        hitDirection.Normalize();


        // --------------------------------------------------------
        // RANDOM ROTATION
        // --------------------------------------------------------

        float angle =
            Random.Range(
                0f,
                360f);


        float coneAngle =
            Random.Range(
                0f,
                movementConeAngle);


        // --------------------------------------------------------
        // CREATE PERPENDICULAR BASIS
        // --------------------------------------------------------

        Vector3 perpendicular =
            Vector3.Cross(
                hitDirection,
                Vector3.up);


        // If hitDirection is nearly vertical,
        // use another axis.
        if (perpendicular.sqrMagnitude < 0.0001f)
        {
            perpendicular =
                Vector3.Cross(
                    hitDirection,
                    Vector3.right);
        }


        perpendicular.Normalize();


        Vector3 secondPerpendicular =
            Vector3.Cross(
                hitDirection,
                perpendicular);


        secondPerpendicular.Normalize();


        // --------------------------------------------------------
        // CONE OFFSET
        // --------------------------------------------------------

        float angleRadians =
            coneAngle *
            Mathf.Deg2Rad;


        float randomRadius =
            Mathf.Sin(angleRadians);


        float forwardAmount =
            Mathf.Cos(angleRadians);


        float randomAngleRadians =
            angle *
            Mathf.Deg2Rad;


        Vector3 offset =
            perpendicular *
            Mathf.Cos(randomAngleRadians) *
            randomRadius;


        offset +=
            secondPerpendicular *
            Mathf.Sin(randomAngleRadians) *
            randomRadius;


        Vector3 direction =
            hitDirection *
            forwardAmount;


        direction +=
            offset;


        // --------------------------------------------------------
        // UPWARD BIAS
        // --------------------------------------------------------

        direction +=
            Vector3.up *
            upwardMovement;


        direction.Normalize();


        return direction;
    }


    // ============================================================
    // ANIMATION
    // ============================================================

    private void UpdateAnimation()
    {
        animationTimer +=
            Time.deltaTime;


        // --------------------------------------------------------
        // WORLD MOVEMENT
        // --------------------------------------------------------

        if (lifetime > 0f)
        {
            float movementSpeed =
                movementDistance /
                lifetime;


            worldPosition +=
                movementDirection *
                movementSpeed *
                Time.deltaTime;
        }


        // --------------------------------------------------------
        // SCALE
        // --------------------------------------------------------

        if (rectTransform != null)
        {
            if (scaleAnimationTime > 0f &&
                animationTimer < scaleAnimationTime)
            {
                float scaleProgress =
                    animationTimer /
                    scaleAnimationTime;


                scaleProgress =
                    Mathf.SmoothStep(
                        0f,
                        1f,
                        scaleProgress);


                currentScale =
                    Mathf.Lerp(
                        startScale,
                        normalScale,
                        scaleProgress);
            }
            else
            {
                currentScale =
                    normalScale;
            }


            rectTransform.localScale =
                Vector3.one *
                currentScale;
        }


        // --------------------------------------------------------
        // FADE
        // --------------------------------------------------------

        UpdateFade();


        // --------------------------------------------------------
        // FINISHED
        // --------------------------------------------------------

        if (animationTimer >= lifetime)
        {
            manager.ReturnToPool(this);
        }
    }


    // ============================================================
    // FADE
    // ============================================================

    private void UpdateFade()
    {
        if (canvasGroup == null)
            return;


        float fadeStart =
            Mathf.Max(
                0f,
                lifetime - fadeDuration);


        if (animationTimer < fadeStart)
        {
            canvasGroup.alpha = 1f;

            return;
        }


        if (fadeDuration <= 0f)
        {
            canvasGroup.alpha = 0f;

            return;
        }


        float fadeProgress =
            (animationTimer - fadeStart) /
            fadeDuration;


        fadeProgress =
            Mathf.Clamp01(
                fadeProgress);


        canvasGroup.alpha =
            1f - fadeProgress;
    }


    // ============================================================
    // WORLD POSITION → UI
    // ============================================================

    private void UpdateWorldPosition()
    {
        if (manager == null)
            return;


        if (rectTransform == null)
            return;


        RectTransform container =
            manager.DamageTextContainerRect;


        if (container == null)
            return;


        Camera mainCamera =
            manager.MainCamera;


        if (mainCamera == null)
            return;


        // --------------------------------------------------------
        // WORLD → SCREEN
        // --------------------------------------------------------

        Vector3 screenPosition =
            mainCamera.WorldToScreenPoint(
                worldPosition);


        // --------------------------------------------------------
        // BEHIND CAMERA
        // --------------------------------------------------------

        if (screenPosition.z <= 0f)
            return;


        // --------------------------------------------------------
        // SCREEN → CANVAS LOCAL
        // --------------------------------------------------------

        RectTransformUtility
            .ScreenPointToLocalPointInRectangle(
                container,
                screenPosition,
                manager.CanvasCamera,
                out Vector2 localPosition);


        rectTransform.anchoredPosition =
            localPosition;
    }


    // ============================================================
    // RESET
    // ============================================================

    public void ResetForPool()
    {
        animationTimer = 0f;


        // --------------------------------------------------------
        // IMPORTANT:
        //
        // Do NOT reset worldPosition to Vector3.zero.
        //
        // The object is being pooled and will immediately be
        // disabled. Leaving its last valid position prevents
        // a visible jump to world origin if Unity processes
        // another frame before deactivation.
        // --------------------------------------------------------


        movementDirection =
            Vector3.zero;


        currentScale =
            normalScale;


        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
        }


        if (rectTransform != null)
        {
            rectTransform.localScale =
                Vector3.one *
                normalScale;
        }


        if (damageText != null)
        {
            damageText.text =
                string.Empty;
        }
    }
}
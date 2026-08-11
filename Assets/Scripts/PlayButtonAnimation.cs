using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class PlayButtonAnimation : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("References")]

    [Tooltip("First constellation group. Its pivot should be centered on the globe.")]
    [SerializeField] private RectTransform constellationRoot;

    [Tooltip("Second constellation group. Its pivot should be centered on the globe.")]
    [SerializeField] private RectTransform constellationRoot2;

    [Tooltip("The UI Image containing the constellation sprite.")]
    [SerializeField] private Image constellationImage;

    [Tooltip("The actual Play button RectTransform that scales when hovered.")]
    [SerializeField] private RectTransform playButton;

    [Tooltip("The UI Image containing the Play button sprite.")]
    [SerializeField] private Image playButtonImage;

    [Tooltip("CanvasGroup controlling the background glow.")]
    [SerializeField] private CanvasGroup backgroundGlow;


    [Header("Constellation Sprites")]

    [Tooltip("Normal constellation sprite.")]
    [SerializeField] private Sprite constellationNormalSprite;

    [Tooltip("Constellation sprite shown while hovering.")]
    [SerializeField] private Sprite constellationHoverSprite;


    [Header("Play Button Sprites")]

    [Tooltip("Normal Play button sprite.")]
    [SerializeField] private Sprite playNormalSprite;

    [Tooltip("Play button sprite shown while hovering.")]
    [SerializeField] private Sprite playHoverSprite;


    [Header("Constellation 1 Rotation")]

    [Tooltip("Normal rotation speed in degrees per second.")]
    [SerializeField] private float normalRotationSpeed = 5f;

    [Tooltip("Rotation speed while hovering.")]
    [SerializeField] private float hoverRotationSpeed = 20f;

    [Tooltip("How quickly constellation 1 accelerates and decelerates.")]
    [SerializeField] private float rotationAcceleration = 15f;

    [Tooltip("Reverse the direction of constellation 1.")]
    [SerializeField] private bool reverseRotation = false;


    [Header("Constellation 2 Rotation")]

    [Tooltip("Normal rotation speed in degrees per second.")]
    [SerializeField] private float normalRotationSpeed2 = -3f;

    [Tooltip("Rotation speed while hovering.")]
    [SerializeField] private float hoverRotationSpeed2 = -12f;

    [Tooltip("How quickly constellation 2 accelerates and decelerates.")]
    [SerializeField] private float rotationAcceleration2 = 10f;

    [Tooltip("Reverse the direction of constellation 2.")]
    [SerializeField] private bool reverseRotation2 = false;


    [Header("Constellation 1 Scale")]

    [Tooltip("Normal scale of constellation 1.")]
    [SerializeField] private float normalConstellationScale = 1f;

    [Tooltip("Scale of constellation 1 while hovered.")]
    [SerializeField] private float hoverConstellationScale = 1.08f;

    [Tooltip("How quickly constellation 1 reaches its target scale.")]
    [SerializeField] private float constellationScaleSmoothTime = 0.15f;


    [Header("Constellation 2 Scale")]

    [Tooltip("Normal scale of constellation 2.")]
    [SerializeField] private float normalConstellationScale2 = 1f;

    [Tooltip("Scale of constellation 2 while hovered.")]
    [SerializeField] private float hoverConstellationScale2 = 1.08f;

    [Tooltip("How quickly constellation 2 reaches its target scale.")]
    [SerializeField] private float constellationScaleSmoothTime2 = 0.15f;


    [Header("Play Button Hover Scale")]

    [Tooltip("Normal scale of the Play button.")]
    [SerializeField] private float normalScale = 1f;

    [Tooltip("Scale of the Play button while hovered.")]
    [SerializeField] private float hoverScale = 1.08f;

    [Tooltip("How quickly the Play button reaches its target scale.")]
    [SerializeField] private float scaleSmoothTime = 0.12f;


    [Header("Background Glow")]

    [Tooltip("Normal alpha of the background glow.")]
    [Range(0f, 1f)]
    [SerializeField] private float glowNormalAlpha = 0f;

    [Tooltip("Alpha of the background glow while hovered.")]
    [Range(0f, 1f)]
    [SerializeField] private float glowHoverAlpha = 0.35f;

    [Tooltip("How quickly the background glow fades in/out.")]
    [SerializeField] private float glowFadeSpeed = 2f;


    [Header("Animation Settings")]

    [Tooltip("Use unscaled time so the animation continues while the game is paused.")]
    [SerializeField] private bool useUnscaledTime = true;


    // Runtime values
    private float currentRotationSpeed;
    private float currentRotationSpeed2;

    private float currentConstellationScale;
    private float currentConstellationScale2;

    private float currentScale;
    private float currentGlowAlpha;

    // SmoothDamp velocity values.
    private float constellationScaleVelocity;
    private float constellationScaleVelocity2;
    private float scaleVelocity;

    private bool isHovered;


    private void Awake()
    {
        currentRotationSpeed = normalRotationSpeed;
        currentRotationSpeed2 = normalRotationSpeed2;

        currentConstellationScale = normalConstellationScale;
        currentConstellationScale2 = normalConstellationScale2;

        currentScale = normalScale;
        currentGlowAlpha = glowNormalAlpha;


        // Initialize constellation scales.
        if (constellationRoot != null)
        {
            constellationRoot.localScale =
                Vector3.one * normalConstellationScale;
        }

        if (constellationRoot2 != null)
        {
            constellationRoot2.localScale =
                Vector3.one * normalConstellationScale2;
        }


        // Initialize Play button scale.
        if (playButton != null)
        {
            playButton.localScale = Vector3.one * normalScale;
        }


        // Initialize glow.
        if (backgroundGlow != null)
        {
            backgroundGlow.alpha = glowNormalAlpha;
        }


        // Initialize sprites.
        SetNormalSprites();
    }


    private void Update()
    {
        float deltaTime = useUnscaledTime
            ? Time.unscaledDeltaTime
            : Time.deltaTime;


        // =========================================================
        // CONSTELLATION 1 ROTATION
        // =========================================================

        float targetRotationSpeed = isHovered
            ? hoverRotationSpeed
            : normalRotationSpeed;

        currentRotationSpeed = Mathf.MoveTowards(
            currentRotationSpeed,
            targetRotationSpeed,
            rotationAcceleration * deltaTime
        );


        if (constellationRoot != null)
        {
            float direction = reverseRotation ? -1f : 1f;

            constellationRoot.Rotate(
                Vector3.forward,
                currentRotationSpeed * direction * deltaTime,
                Space.Self
            );
        }


        // =========================================================
        // CONSTELLATION 2 ROTATION
        // =========================================================

        float targetRotationSpeed2 = isHovered
            ? hoverRotationSpeed2
            : normalRotationSpeed2;

        currentRotationSpeed2 = Mathf.MoveTowards(
            currentRotationSpeed2,
            targetRotationSpeed2,
            rotationAcceleration2 * deltaTime
        );


        if (constellationRoot2 != null)
        {
            float direction2 = reverseRotation2 ? -1f : 1f;

            constellationRoot2.Rotate(
                Vector3.forward,
                currentRotationSpeed2 * direction2 * deltaTime,
                Space.Self
            );
        }


        // =========================================================
        // CONSTELLATION 1 SCALE
        // =========================================================

        float targetConstellationScale = isHovered
            ? hoverConstellationScale
            : normalConstellationScale;

        currentConstellationScale = Mathf.SmoothDamp(
            currentConstellationScale,
            targetConstellationScale,
            ref constellationScaleVelocity,
            constellationScaleSmoothTime,
            Mathf.Infinity,
            deltaTime
        );


        if (constellationRoot != null)
        {
            constellationRoot.localScale =
                Vector3.one * currentConstellationScale;
        }


        // =========================================================
        // CONSTELLATION 2 SCALE
        // =========================================================

        float targetConstellationScale2 = isHovered
            ? hoverConstellationScale2
            : normalConstellationScale2;

        currentConstellationScale2 = Mathf.SmoothDamp(
            currentConstellationScale2,
            targetConstellationScale2,
            ref constellationScaleVelocity2,
            constellationScaleSmoothTime2,
            Mathf.Infinity,
            deltaTime
        );


        if (constellationRoot2 != null)
        {
            constellationRoot2.localScale =
                Vector3.one * currentConstellationScale2;
        }


        // =========================================================
        // PLAY BUTTON SCALE
        // =========================================================

        float targetScale = isHovered
            ? hoverScale
            : normalScale;

        currentScale = Mathf.SmoothDamp(
            currentScale,
            targetScale,
            ref scaleVelocity,
            scaleSmoothTime,
            Mathf.Infinity,
            deltaTime
        );


        if (playButton != null)
        {
            playButton.localScale =
                Vector3.one * currentScale;
        }


        // =========================================================
        // BACKGROUND GLOW
        // =========================================================

        float targetGlowAlpha = isHovered
            ? glowHoverAlpha
            : glowNormalAlpha;

        currentGlowAlpha = Mathf.MoveTowards(
            currentGlowAlpha,
            targetGlowAlpha,
            glowFadeSpeed * deltaTime
        );


        if (backgroundGlow != null)
        {
            backgroundGlow.alpha = currentGlowAlpha;
        }
    }


    // =============================================================
    // POINTER EVENTS
    // =============================================================

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;

        SetHoverSprites();
    }


    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;

        SetNormalSprites();
    }


    // =============================================================
    // SPRITE SWAPPING
    // =============================================================

    private void SetNormalSprites()
    {
        if (constellationImage != null &&
            constellationNormalSprite != null)
        {
            constellationImage.sprite = constellationNormalSprite;
        }

        if (playButtonImage != null &&
            playNormalSprite != null)
        {
            playButtonImage.sprite = playNormalSprite;
        }
    }


    private void SetHoverSprites()
    {
        if (constellationImage != null &&
            constellationHoverSprite != null)
        {
            constellationImage.sprite = constellationHoverSprite;
        }

        if (playButtonImage != null &&
            playHoverSprite != null)
        {
            playButtonImage.sprite = playHoverSprite;
        }
    }
}
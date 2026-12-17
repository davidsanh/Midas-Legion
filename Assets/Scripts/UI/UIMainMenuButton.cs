using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class UIMainMenuButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Animation Targets")]

    [Tooltip("The RectTransform of the button visual/icon.")]
    [SerializeField] private RectTransform visualTarget;

    [Tooltip("The RectTransform of the glow.")]
    [SerializeField] private RectTransform glowTarget;


    [Header("Hover GameObject")]

    [Tooltip("GameObject that is enabled while the button is hovered.")]
    [SerializeField] private GameObject hoverObject;


    [Header("Hover Sprite")]
    [SerializeField] private Image spriteTarget;
    [SerializeField] private Sprite hoverSprite;

    [Header("Scale")]

    [Tooltip("How much both the visual and glow scale while hovered.")]
    [SerializeField] private float hoverScale = 1.08f;

    [Tooltip("How quickly both the visual and glow scale.")]
    [SerializeField] private float scaleSpeed = 10f;


    [Header("Movement")]

    [Tooltip("How far both the visual and glow move while hovered.")]
    [SerializeField] private Vector2 hoverOffset = new Vector2(8f, 0f);

    [Tooltip("How quickly both the visual and glow move.")]
    [SerializeField] private float moveSpeed = 10f;


    [Header("Glow")]

    [Tooltip("CanvasGroup controlling the glow's alpha.")]
    [SerializeField] private CanvasGroup glow;

    [Tooltip("Glow alpha when the button is not hovered.")]
    [Range(0f, 1f)]
    [SerializeField] private float normalGlowAlpha = 0.1f;

    [Tooltip("Glow alpha while the button is hovered.")]
    [Range(0f, 1f)]
    [SerializeField] private float hoverGlowAlpha = 0.4f;

    [Tooltip("How quickly the glow fades in and out.")]
    [SerializeField] private float glowSpeed = 5f;


    // =============================================================
    // VISUAL TRANSFORM VALUES
    // =============================================================

    private Vector3 visualOriginalScale;
    private Vector2 visualOriginalPosition;

    private Vector3 visualTargetScale;
    private Vector2 visualTargetPosition;


    // =============================================================
    // GLOW TRANSFORM VALUES
    // =============================================================

    private Vector3 glowOriginalScale;
    private Vector2 glowOriginalPosition;

    private Vector3 glowTargetScale;
    private Vector2 glowTargetPosition;


    // =============================================================
    // GLOW
    // =============================================================

    private float currentGlowAlpha;

    private bool isHovered;


    private void Awake()
    {
        // =========================================================
        // STORE VISUAL TRANSFORM
        // =========================================================

        if (visualTarget != null)
        {
            visualOriginalScale = visualTarget.localScale;
            visualOriginalPosition = visualTarget.anchoredPosition;

            visualTargetScale = visualOriginalScale;
            visualTargetPosition = visualOriginalPosition;
        }


        // =========================================================
        // STORE GLOW TRANSFORM
        // =========================================================

        if (glowTarget != null)
        {
            glowOriginalScale = glowTarget.localScale;
            glowOriginalPosition = glowTarget.anchoredPosition;

            glowTargetScale = glowOriginalScale;
            glowTargetPosition = glowOriginalPosition;
        }


        // =========================================================
        // INITIALIZE GLOW ALPHA
        // =========================================================

        currentGlowAlpha = normalGlowAlpha;

        if (glow != null)
        {
            glow.alpha = normalGlowAlpha;
        }


        // =========================================================
        // INITIALIZE HOVER OBJECT
        // =========================================================

        if (hoverObject != null)
        {
            hoverObject.SetActive(false);
        }
    }


    private void Update()
    {
        // =========================================================
        // VISUAL SCALE
        // =========================================================

        if (visualTarget != null)
        {
            visualTarget.localScale = Vector3.Lerp(
                visualTarget.localScale,
                visualTargetScale,
                Time.deltaTime * scaleSpeed
            );


            // =====================================================
            // VISUAL MOVEMENT
            // =====================================================

            visualTarget.anchoredPosition = Vector2.Lerp(
                visualTarget.anchoredPosition,
                visualTargetPosition,
                Time.deltaTime * moveSpeed
            );
        }


        // =========================================================
        // GLOW SCALE
        // =========================================================

        if (glowTarget != null)
        {
            glowTarget.localScale = Vector3.Lerp(
                glowTarget.localScale,
                glowTargetScale,
                Time.deltaTime * scaleSpeed
            );


            // =====================================================
            // GLOW MOVEMENT
            // =====================================================

            glowTarget.anchoredPosition = Vector2.Lerp(
                glowTarget.anchoredPosition,
                glowTargetPosition,
                Time.deltaTime * moveSpeed
            );
        }


        // =========================================================
        // GLOW ALPHA
        // =========================================================

        float targetGlowAlpha = isHovered
            ? hoverGlowAlpha
            : normalGlowAlpha;

        currentGlowAlpha = Mathf.Lerp(
            currentGlowAlpha,
            targetGlowAlpha,
            Time.deltaTime * glowSpeed
        );


        if (glow != null)
        {
            glow.alpha = currentGlowAlpha;
        }
    }


    // =============================================================
    // POINTER ENTER
    // =============================================================

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;
        UpdateHoverSprite(true);


        // ---------------------------------------------------------
        // HOVER OBJECT
        // ---------------------------------------------------------

        if (hoverObject != null)
        {
            hoverObject.SetActive(true);
        }


        // ---------------------------------------------------------
        // VISUAL
        // ---------------------------------------------------------

        if (visualTarget != null)
        {
            visualTargetScale =
                visualOriginalScale * hoverScale;

            visualTargetPosition =
                visualOriginalPosition + hoverOffset;
        }


        // ---------------------------------------------------------
        // GLOW
        // ---------------------------------------------------------

        if (glowTarget != null)
        {
            glowTargetScale =
                glowOriginalScale * hoverScale;

            glowTargetPosition =
                glowOriginalPosition + hoverOffset;
        }
    }


    // =============================================================
    // POINTER EXIT
    // =============================================================

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
        UpdateHoverSprite(false);


        // ---------------------------------------------------------
        // HOVER OBJECT
        // ---------------------------------------------------------

        if (hoverObject != null)
        {
            hoverObject.SetActive(false);
        }


        // ---------------------------------------------------------
        // VISUAL
        // ---------------------------------------------------------

        if (visualTarget != null)
        {
            visualTargetScale =
                visualOriginalScale;

            visualTargetPosition =
                visualOriginalPosition;
        }


        // ---------------------------------------------------------
        // GLOW
        // ---------------------------------------------------------

        if (glowTarget != null)
        {
            glowTargetScale =
                glowOriginalScale;

            glowTargetPosition =
                glowOriginalPosition;
        }
    }


    private void UpdateHoverSprite(bool hovered)
    {
        if (spriteTarget != null && hoverSprite != null)
            spriteTarget.overrideSprite = hovered ? hoverSprite : null;
    }

    private void OnDisable()
    {
        // =========================================================
        // RESET HOVER STATE
        // =========================================================

        isHovered = false;
        UpdateHoverSprite(false);


        // =========================================================
        // RESET HOVER OBJECT
        // =========================================================

        if (hoverObject != null)
        {
            hoverObject.SetActive(false);
        }


        // =========================================================
        // RESET VISUAL
        // =========================================================

        if (visualTarget != null)
        {
            visualTarget.localScale = visualOriginalScale;
            visualTarget.anchoredPosition = visualOriginalPosition;

            visualTargetScale = visualOriginalScale;
            visualTargetPosition = visualOriginalPosition;
        }


        // =========================================================
        // RESET GLOW
        // =========================================================

        if (glowTarget != null)
        {
            glowTarget.localScale = glowOriginalScale;
            glowTarget.anchoredPosition = glowOriginalPosition;

            glowTargetScale = glowOriginalScale;
            glowTargetPosition = glowOriginalPosition;
        }


        // =========================================================
        // RESET GLOW ALPHA
        // =========================================================

        currentGlowAlpha = normalGlowAlpha;

        if (glow != null)
        {
            glow.alpha = normalGlowAlpha;
        }
    }
}
using System.Collections;
using UnityEngine;

public class GameUIManager : MonoBehaviour
{
    [Header("Animation")]
    [SerializeField] private RectTransform topPanel;
    [SerializeField] private CanvasGroup fadeImage;

    private float topStartY = 300f;
    private float topTargetY = 0;
    private float animationDuration = 3;
    private float animationDelay = 1;
    private float fadeSpeedMultiplier = 1f;

    private void Awake()
    {
        // Set starting positions.
        topPanel.anchoredPosition = new Vector2(
            topPanel.anchoredPosition.x,
            topStartY
        );

        // Start with the image fully visible.
        fadeImage.alpha = 1f;
    }

    private void Start()
    {
        StartCoroutine(InitializeMenu());
    }

    private IEnumerator InitializeMenu()
    {
        // Delay the entire animation.
        if (animationDelay > 0f)
            yield return new WaitForSeconds(animationDelay);

        float elapsed = 0f;

        // Capture the actual starting positions.
        Vector2 topStartPosition = topPanel.anchoredPosition;

        // Define the final positions.
        Vector2 topTargetPosition = new Vector2(
            topStartPosition.x,
            topTargetY
        );

        while (elapsed < animationDuration)
        {
            elapsed += Time.deltaTime;

            float t = elapsed / animationDuration;

            // Smooth ease-out.
            t = 1f - Mathf.Pow(1f - t, 3f);

            // TOP PANEL
            topPanel.anchoredPosition = Vector2.Lerp(
                topStartPosition,
                topTargetPosition,
                t
            );

            // FADE IMAGE
            float fadeT = Mathf.Clamp01(t * fadeSpeedMultiplier);

            fadeImage.alpha = Mathf.Lerp(
                1f,
                0f,
                fadeT
            );

            yield return null;
        }

        // Force final values.
        topPanel.anchoredPosition = topTargetPosition;
        fadeImage.alpha = 0f;
    }
}
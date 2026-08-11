using System.Collections;
using UnityEngine;

public class MainMenuUI : MonoBehaviour
{
    [Header("Camera")]
    [SerializeField] private MainMenuCamera cameraController;

    [Header("Intro Animation")]
    [SerializeField] private RectTransform topPanel;
    [SerializeField] private RectTransform bottomPanel;
    [SerializeField] private CanvasGroup fadeImage;

    [Header("Starting Positions")]
    [SerializeField] private float topStartY = 300f;
    [SerializeField] private float bottomStartY = -300f;

    [Header("Final Positions")]
    [SerializeField] private float topTargetY = 0f;
    [SerializeField] private float bottomTargetY = 0f;

    [Header("Animation Settings")]
    [SerializeField] private float animationDuration = 0.8f;

    [Tooltip("Delay before the intro animation begins.")]
    [SerializeField] private float animationDelay = 0.25f;

    [Tooltip("Controls how quickly the fade happens. 1 = same speed as panels.")]
    [SerializeField] private float fadeSpeedMultiplier = 1f;

    private void Awake()
    {
        // Set starting positions.
        topPanel.anchoredPosition = new Vector2(
            topPanel.anchoredPosition.x,
            topStartY
        );

        bottomPanel.anchoredPosition = new Vector2(
            bottomPanel.anchoredPosition.x,
            bottomStartY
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

        cameraController.StartInitialCameraAnimation();
        float elapsed = 0f;

        // Capture the actual starting positions.
        Vector2 topStartPosition = topPanel.anchoredPosition;
        Vector2 bottomStartPosition = bottomPanel.anchoredPosition;

        // Define the final positions.
        Vector2 topTargetPosition = new Vector2(
            topStartPosition.x,
            topTargetY
        );

        Vector2 bottomTargetPosition = new Vector2(
            bottomStartPosition.x,
            bottomTargetY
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

            // BOTTOM PANEL
            bottomPanel.anchoredPosition = Vector2.Lerp(
                bottomStartPosition,
                bottomTargetPosition,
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
        bottomPanel.anchoredPosition = bottomTargetPosition;
        fadeImage.alpha = 0f;
    }

    public void Play()
    {
        cameraController.SetCameraState(
            MainMenuCamera.CameraState.Play
        );
    }

    public void MyLegion()
    {
        cameraController.SetCameraState(
            MainMenuCamera.CameraState.MyLegion
        );
    }

    public void Codex()
    {
        cameraController.SetCameraState(
            MainMenuCamera.CameraState.Codex
        );
    }

    public void BackToMainMenu()
    {
        cameraController.SetCameraState(
            MainMenuCamera.CameraState.MainMenu
        );
    }
}
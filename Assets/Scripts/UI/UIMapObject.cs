using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

public class UIMapObject :
    MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler,
    IPointerClickHandler
{
    [Header("World Target")]
    [SerializeField] private Transform targetTransform;
    [SerializeField] private Vector3 worldPositionOffset;

    [Header("Level Preview")]
    [SerializeField] private GameObject levelPreviewPanel;
    [SerializeField] private Transform levelPreviewCameraTarget;
    [SerializeField] private float levelPreviewZoom = 20f;

    [Header("Scene")]
    [SerializeField] private string sceneName;

    [Header("Stage")]
    [SerializeField] private float stageSwitchHeight = 25f;

    [SerializeField] private CanvasGroup stage1CanvasGroup;
    [SerializeField] private float stage1Scale = 1f;

    [SerializeField] private GameObject stage1HoverGameObject;
    [SerializeField] private CanvasGroup stage1HoverCanvasGroup;

    [SerializeField] private CanvasGroup stage2CanvasGroup;
    [SerializeField] private float stage2Scale = 1f;

    [SerializeField] private GameObject stage2HoverGameObject;
    [SerializeField] private CanvasGroup stage2HoverCanvasGroup;

    [SerializeField] private float stageTransitionSpeed = 5f;

    [Header("Hover")]
    [SerializeField] private float hoverGlowFadeSpeed = 5f;
    [SerializeField] private float hoverScale = 1.15f;
    [SerializeField] private float hoverScaleSpeed = 10f;

    private Camera mainCamera;

    private bool isHovered;

    private Vector3 baseScale;

    private void Awake()
    {
        baseScale =
            transform.localScale;

        mainCamera =
            Camera.main;
    }

    private void LateUpdate()
    {
        if (mainCamera == null)
        {
            mainCamera =
                Camera.main;
        }

        if (mainCamera == null)
        {
            return;
        }

        UpdateWorldPosition();
        UpdateStage();
        UpdateHover();
    }

    private void UpdateWorldPosition()
    {
        if (targetTransform == null)
        {
            return;
        }

        Vector3 screenPosition =
            mainCamera.WorldToScreenPoint(
                targetTransform.position +
                worldPositionOffset
            );

        if (screenPosition.z < 0f)
        {
            return;
        }

        transform.position =
            screenPosition;
    }

    private void UpdateStage()
    {
        float cameraHeight =
            mainCamera.transform.position.y;

        bool useStage2 =
            cameraHeight >=
            stageSwitchHeight;

        float targetScale =
            useStage2
                ? stage2Scale
                : stage1Scale;

        if (stage1CanvasGroup != null)
        {
            float targetAlpha =
                useStage2 ? 0f : 1f;

            stage1CanvasGroup.alpha =
                Mathf.MoveTowards(
                    stage1CanvasGroup.alpha,
                    targetAlpha,
                    stageTransitionSpeed *
                    Time.deltaTime
                );
        }

        if (stage2CanvasGroup != null)
        {
            float targetAlpha =
                useStage2 ? 1f : 0f;

            stage2CanvasGroup.alpha =
                Mathf.MoveTowards(
                    stage2CanvasGroup.alpha,
                    targetAlpha,
                    stageTransitionSpeed *
                    Time.deltaTime
                );
        }

        Vector3 desiredScale =
            baseScale *
            targetScale;

        if (isHovered)
        {
            desiredScale *=
                hoverScale;
        }

        transform.localScale =
            Vector3.Lerp(
                transform.localScale,
                desiredScale,
                1f -
                Mathf.Exp(
                    -hoverScaleSpeed *
                    Time.deltaTime
                )
            );
    }

    private void UpdateHover()
    {
        bool useStage2 =
            mainCamera.transform.position.y >=
            stageSwitchHeight;

        float stage1TargetAlpha = 0f;
        float stage2TargetAlpha = 0f;

        if (isHovered)
        {
            if (useStage2)
            {
                stage2TargetAlpha = 1f;
            }
            else
            {
                stage1TargetAlpha = 1f;
            }
        }

        if (stage1HoverCanvasGroup != null)
        {
            stage1HoverCanvasGroup.alpha =
                Mathf.MoveTowards(
                    stage1HoverCanvasGroup.alpha,
                    stage1TargetAlpha,
                    hoverGlowFadeSpeed *
                    Time.deltaTime
                );
        }

        if (stage2HoverCanvasGroup != null)
        {
            stage2HoverCanvasGroup.alpha =
                Mathf.MoveTowards(
                    stage2HoverCanvasGroup.alpha,
                    stage2TargetAlpha,
                    hoverGlowFadeSpeed *
                    Time.deltaTime
                );
        }

        if (stage1HoverGameObject != null)
        {
            stage1HoverGameObject.SetActive(
                !useStage2 &&
                isHovered
            );
        }

        if (stage2HoverGameObject != null)
        {
            stage2HoverGameObject.SetActive(
                useStage2 &&
                isHovered
            );
        }
    }

    public void OnPointerEnter(
        PointerEventData eventData
    )
    {
        isHovered = true;
    }

    public void OnPointerExit(
        PointerEventData eventData
    )
    {
        isHovered = false;
    }

    public void OnPointerClick(
        PointerEventData eventData
    )
    {
        if (levelPreviewPanel == null)
        {
            Debug.LogWarning(
                name +
                ": Level Preview Panel is missing."
            );

            return;
        }

        if (levelPreviewCameraTarget == null)
        {
            Debug.LogWarning(
                name +
                ": Level Preview Camera Target is missing."
            );

            return;
        }

        if (UIManager.Instance == null)
        {
            Debug.LogWarning(
                "UIMapObject: UIManager instance is missing."
            );

            return;
        }

        UIManager.Instance.OpenLevelPreview(
            levelPreviewPanel,
            levelPreviewCameraTarget,
            levelPreviewZoom
        );
    }

    public void LoadScene()
    {
        if (string.IsNullOrWhiteSpace(sceneName))
        {
            Debug.LogWarning(
                name +
                ": Scene Name is missing."
            );

            return;
        }

        SceneManager.LoadScene(
            sceneName
        );
    }
}
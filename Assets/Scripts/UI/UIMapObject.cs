using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

public enum ChapterStatus
{
    Locked = 0,
    Unlocked = 1,
    Incomplete = 2,
    Completed = 3
}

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
    [SerializeField] private ChapterPanel chapterPanel;
    [Header("Chapter Status")]
    [SerializeField] private ChapterStatus chapterStatus;
    [Tooltip("Completing this level promotes an Unlocked chapter to Incomplete.")]
    [SerializeField] private ChapterBorder prerequisite;

    [Header("Scene")]
    [SerializeField] private string sceneName;

    [Header("Stage")]
    [SerializeField] private float stageSwitchHeight = 25f;

    [SerializeField] private CanvasGroup stage1CanvasGroup;
    [SerializeField] private float stage1Scale = 1f;

    [SerializeField] private GameObject stage1HoverGameObject;
    [SerializeField] private CanvasGroup stage1HoverCanvasGroup;

    [SerializeField] private CanvasGroup stage2CanvasGroup;
    [SerializeField] private UnityEngine.UI.Image pinIcon;
    [SerializeField] private float stage2Scale = 1f;

    [SerializeField] private GameObject stage2HoverGameObject;
    [SerializeField] private CanvasGroup stage2HoverCanvasGroup;

    [SerializeField] private float stageTransitionSpeed = 5f;

    [Header("Hover")]
    [SerializeField] private float hoverGlowFadeSpeed = 5f;
    [SerializeField] private float hoverScale = 1.15f;
    [SerializeField] private float hoverScaleSpeed = 10f;

    private Camera mainCamera;
    private CanvasGroup markerGroup;

    private ChapterBorder hoverBorder;
    internal ChapterBorder Border => hoverBorder;
    internal Transform Target => targetTransform;
    internal SphereCollider ModelCollider { get; private set; }
    internal bool ModelHovered { get; set; }
    private bool pointerInside;
    private bool isHovered;
    private bool completed => Status == ChapterStatus.Completed;
    public bool CanInteract => Status == ChapterStatus.Incomplete || completed;
    private Vector3 pinBaseScale;

    public ChapterStatus Status { get; private set; }
    private ChapterStatus appliedStatus;
    private bool ZoomedIn => mainCamera != null && mainCamera.transform.position.y <= stageSwitchHeight;
    private bool ShowName => ModelHovered || (CanInteract && (completed ? isHovered : ZoomedIn));
    private bool MapBlocked => UIManager.Instance != null && !UIManager.Instance.CanPickChapter;
    private bool IsMapInputBlocked => !CanInteract || MapBlocked;

    private Vector3 baseScale;

    private void OnEnable()
    {
        ChapterProgress.CompletionChanged += RefreshStatus;
        RefreshStatus();
    }

    private void OnDisable()
    {
        ChapterProgress.CompletionChanged -= RefreshStatus;
        pointerInside = isHovered = false;
    }

    internal ChapterStatus ResolveStatus()
    {
        var border = hoverBorder ? hoverBorder : targetTransform ? targetTransform.GetComponent<ChapterBorder>() : null;
        if (border && border.chapterNumber >= 0)
        {
            if (ChapterProgress.IsCompleted(border.chapterNumber, border.chapterPartNumber, out _))
                return ChapterStatus.Completed;
#if UNITY_EDITOR
            switch (ChapterProgress.GetTestState(border.chapterNumber, border.chapterPartNumber))
            {
                case ChapterProgress.TestState.Locked: return ChapterStatus.Locked;
                case ChapterProgress.TestState.Unlocked: return ChapterStatus.Unlocked;
                case ChapterProgress.TestState.Incomplete: return ChapterStatus.Incomplete;
            }
#endif
        }
        if (chapterStatus == ChapterStatus.Unlocked && prerequisite &&
            ChapterProgress.IsCompleted(prerequisite.chapterNumber, prerequisite.chapterPartNumber, out _))
            return ChapterStatus.Incomplete;
        return chapterStatus;
    }

    private void RefreshStatus()
    {
        appliedStatus = chapterStatus;
        Status = ResolveStatus();
        if (stage2CanvasGroup)
        {
            stage2CanvasGroup.alpha = completed ? 0.5f : 1f;
            stage2CanvasGroup.transform.localScale = pinBaseScale * (completed ? 0.6f : 1f);
        }

        if (chapterPanel && ChapterPanel.Active == chapterPanel)
            RefreshLaunchAction();

        // ChapterPin uses the green vertex channel to enable the pulse.
        if (pinIcon != null)
            pinIcon.color = Status == ChapterStatus.Unlocked ? Color.red : Color.white;

        if (targetTransform != null)
            targetTransform.gameObject.SetActive(Status != ChapterStatus.Locked);
        if (Status == ChapterStatus.Locked)
            markerGroup.alpha = 0f;
        if (stage1CanvasGroup != null)
            stage1CanvasGroup.alpha = ShowName ? 1f : 0f;
        if (stage1HoverCanvasGroup != null) stage1HoverCanvasGroup.alpha = 0f;
        if (stage2HoverCanvasGroup != null) stage2HoverCanvasGroup.alpha = 0f;
        if (!CanInteract)
        {
            ModelHovered = pointerInside = false;
            if (chapterPanel && ChapterPanel.Active == chapterPanel && UIManager.Instance)
                UIManager.Instance.CloseUI();
            markerGroup.interactable = false;
            markerGroup.blocksRaycasts = false;
            isHovered = false;
            if (stage1HoverGameObject != null) stage1HoverGameObject.SetActive(false);
            if (stage2HoverGameObject != null) stage2HoverGameObject.SetActive(false);
        }
    }

    private void Awake()
    {
        if (targetTransform) targetTransform.TryGetComponent(out hoverBorder);
        BindModel();
        if (!TryGetComponent(out markerGroup))
            markerGroup = gameObject.AddComponent<CanvasGroup>();

        markerGroup.alpha = 0f;
        markerGroup.blocksRaycasts = false;
        markerGroup.interactable = false;
        if (stage2CanvasGroup != null)
            pinBaseScale = stage2CanvasGroup.transform.localScale;

        baseScale = transform.localScale;
        mainCamera = Camera.main;
    }

    internal void BindModel()
    {
        if (hoverBorder && hoverBorder.worldModel)
        {
            var model = hoverBorder.worldModel;
            if (!model.TryGetComponent(out SphereCollider sphere))
                sphere = model.gameObject.AddComponent<SphereCollider>();
            sphere.isTrigger = true;
            sphere.center = model.localBounds.center;
            sphere.radius = Mathf.Max(0.12f, model.localBounds.extents.magnitude);
            ModelCollider = sphere;
        }
    }

    private void LateUpdate()
    {
        if (chapterStatus != appliedStatus) RefreshStatus();
        if (Status == ChapterStatus.Locked) return;
        if (mainCamera == null)
        {
            mainCamera =
                Camera.main;
        }

        if (!UpdateWorldPosition())
        {
            markerGroup.alpha = 0f;
            markerGroup.blocksRaycasts = false;
            markerGroup.interactable = false;
            pointerInside = isHovered = false;
            UpdateHover();
            return;
        }

        bool hidden = UIManager.Instance != null && UIManager.Instance.HideMapMarkers;
        if (stage2CanvasGroup)
            stage2CanvasGroup.alpha = hidden ? 0f : completed ? 0.5f : 1f;
        markerGroup.alpha = Mathf.MoveTowards(markerGroup.alpha, hidden && !ModelHovered ? 0f : 1f,
            stageTransitionSpeed * Time.unscaledDeltaTime);
        bool canPreview = !IsMapInputBlocked && !hidden && markerGroup.alpha > 0f;
        markerGroup.blocksRaycasts = canPreview;
        markerGroup.interactable = canPreview;
        if (!canPreview) pointerInside = false;
        isHovered = (pointerInside || ModelHovered) && CanInteract;
        if (pointerInside && !ModelHovered && hoverBorder && hoverBorder.isActiveAndEnabled)
            hoverBorder.Draw(markerGroup.alpha);

        UpdateStage();
        UpdateHover();
    }

    private bool UpdateWorldPosition()
    {
        if (!mainCamera || !targetTransform) return false;

        Vector3 point = mainCamera.WorldToScreenPoint(targetTransform.position + worldPositionOffset);
        if (point.z < mainCamera.nearClipPlane || point.z > mainCamera.farClipPlane ||
            !mainCamera.pixelRect.Contains((Vector2)point))
            return false;

        // This screen-space overlay uses the pin tip as its anchor. Camera
        // depth is only a visibility test and must not become the UI's Z offset.
        transform.position = new Vector3(point.x, point.y, 0f);
        return true;
    }

    private void UpdateStage()
    {
        // The nameplate fades independently of the marker icon.
        if (stage1CanvasGroup != null)
        {
            stage1CanvasGroup.alpha = Mathf.MoveTowards(stage1CanvasGroup.alpha, ShowName ? 1f : 0f,
                stageTransitionSpeed * Time.unscaledDeltaTime);
            stage1CanvasGroup.blocksRaycasts = false;
        }
        float targetScale = CanInteract && ZoomedIn ? stage1Scale : stage2Scale;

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
        float stage1TargetAlpha = 0f;
        float stage2TargetAlpha = 0f;
        if (isHovered && ShowName)
        {
            if (stage1CanvasGroup != null && stage1CanvasGroup.gameObject.activeSelf)
                stage1TargetAlpha = 1f;
            else
                stage2TargetAlpha = 1f;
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
                stage1TargetAlpha > 0f
            );
        }

        if (stage2HoverGameObject != null)
        {
            stage2HoverGameObject.SetActive(
                isHovered
            );
        }
    }

    public void OnPointerEnter(
        PointerEventData eventData
    )
    {
        pointerInside = true;
    }

    public void OnPointerExit(
        PointerEventData eventData
    )
    {
        pointerInside = false;
    }

    public void OnPointerClick(
        PointerEventData eventData
    )
    {
        if (eventData.button != PointerEventData.InputButton.Left || IsMapInputBlocked)
            return;

        SelectChapter();
    }

    private void RefreshLaunchAction()
    {
        bool canLaunch = CanInteract && !string.IsNullOrWhiteSpace(sceneName) &&
                         Application.CanStreamedLevelBeLoaded(sceneName);
        chapterPanel.SetLaunchAction(canLaunch ? LoadScene : null);
    }

    internal void SelectChapter()
    {
        if (IsMapInputBlocked) return;
        if (levelPreviewPanel == null && chapterPanel == null)
        {
            Debug.LogWarning(
                name +
                ": Level Preview Panel is missing."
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

        if (chapterPanel != null)
        {
            RefreshLaunchAction();
            if (UIManager.Instance.TryFocusChapter(targetTransform, chapterPanel))
                return;
        }

        UIManager.Instance.OpenLevelPreview(chapterPanel != null ? chapterPanel.gameObject : levelPreviewPanel);
    }

    public void LoadScene()
    {
        LoadScene(ChapterTimeOfDay.Day);
    }

    private void LoadScene(ChapterTimeOfDay timeOfDay)
    {
        if (!CanInteract) return;
        if (string.IsNullOrWhiteSpace(sceneName))
        {
            Debug.LogWarning(
                name +
                ": Scene Name is missing."
            );

            return;
        }

        string chapterScene = sceneName;
        if (!Application.CanStreamedLevelBeLoaded(chapterScene))
        {
            Debug.LogError($"Cannot load chapter '{chapterScene}'. Check the build scene list.", this);
            return;
        }
        if (UIManager.Instance)
            UIManager.Instance.LaunchChapter(() => LoadChapter(chapterScene, timeOfDay));
        else
            LoadChapter(chapterScene, timeOfDay);
    }

    private static void LoadChapter(string chapterScene, ChapterTimeOfDay timeOfDay)
    {
        SceneManager.sceneLoaded += ApplyChapterLighting;
        try
        {
            SceneManager.LoadScene(chapterScene);
        }
        catch
        {
            SceneManager.sceneLoaded -= ApplyChapterLighting;
            throw;
        }

        void ApplyChapterLighting(Scene scene, LoadSceneMode mode)
        {
            SceneManager.sceneLoaded -= ApplyChapterLighting;
            if (scene.name != chapterScene && scene.path != chapterScene)
                return;

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                var lighting = root.GetComponentInChildren<ChapterLighting>();
                if (lighting == null)
                    continue;

                lighting.Apply(timeOfDay);
                break;
            }
        }
    }
}

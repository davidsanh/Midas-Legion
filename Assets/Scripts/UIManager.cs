using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    public bool MenuReady => menuInitialized && currentState == UIState.Normal && !popupOpen;
    public bool InChapterSelect => currentState == UIState.ChapterFocus ||
        (currentState == UIState.LevelPreview && currentLevelPreviewPanel != null &&
         currentLevelPreviewPanel.TryGetComponent<ChapterPanel>(out _));
    public bool BlocksCameraInput => currentState != UIState.Normal || popupOpen || ShowingCompletion;
    private bool Launching => mainMenuCamera != null && mainMenuCamera.Launching;
    public bool CanPickChapter => !popupOpen && !ShowingCompletion && !Launching &&
        (currentState == UIState.ChapterFocus || (MenuReady && !HideMapMarkers));
    private bool ShowingCompletion => mainMenuCamera != null && mainMenuCamera.ShowingCompletion;
    public bool HideMapMarkers => ShowingCompletion || currentState == UIState.ChapterFocus ||
                                  (mainMenuCamera != null && mainMenuCamera.IsReturningToMap);

    public enum UIState
    {
        Normal,
        Archive,
        MyLegion,
        Achievements,
        Options,
        LevelPreview,
        ChapterFocus
    }

    [Header("Persistent Global UI")]
    [SerializeField] private RectTransform topPanel;
    [SerializeField] private GameObject gameTitle;
    [SerializeField] private TMPro.TMP_Text chapterTitle;
    private CanvasGroup mapTitleGroup;
    private CanvasGroup chapterTitleGroup;
    private bool followChapterCamera;
    [SerializeField] private GameObject inGameContainer;
    [SerializeField] private UnityEngine.UI.Button startGameButton;
    [SerializeField] private AudioClip startGameSound;
    [Tooltip("Gain for the quiet church bell recording, before VFX and Master volume.")]
    [SerializeField, Range(0f, 6f)] private float startGameSoundGain = 4f;
    private AudioSource startGameAudioSource;
    [SerializeField] private CanvasGroup fadeImage;

    [Header("UI Overlay Effect")]
    [SerializeField] private UIOverlayEffect uiOverlayEffect;

    [Header("Persistent UI Panels")]
    [SerializeField] private GameObject archivePanel;
    [SerializeField] private GameObject myLegionPanel;
    [SerializeField] private GameObject achievementsPanel;
    [UnityEngine.Serialization.FormerlySerializedAs("settingsPanel")]
    [SerializeField] private GameObject optionsPanel;
    [SerializeField] private GameObject levelPreviewContainer;
    [SerializeField] private GameObject popupPanel;

    [Header("Demo Mode")]
    [SerializeField] private bool demoMode;

    [Header("Popups")]
    [SerializeField] private GamePopup campaignDemoPopup;
    [SerializeField] private GamePopup achievementsDemoPopup;
    [SerializeField] private GamePopup mainMenuExitPopup;
    [SerializeField] private GamePopup inGameExitPopup;

    [Header("Main Menu Camera")]
    [SerializeField] private MainMenuCamera mainMenuCamera;

    [Header("State")]
    [SerializeField]
    private UIState currentState =
        UIState.Normal;

    private GameObject currentLevelPreviewPanel;
    private CanvasGroup focusedPanel;
    private Canvas levelPreviewCanvas;
    private int levelPreviewCanvasOrder;
    private bool popupOpen;
    private GamePopup activePopup;
    private Transform reparentedPopup;
    private Transform originalPopupParent;

    private float topStartY = 300f;
    private float topTargetY = 0f;

    private float animationDuration = 3f;
    private float animationDelay = 1f;

    private float fadeSpeedMultiplier = 1f;
    private RectTransform dayNightSlider;
    private bool menuInitialized;

    private void Awake()
    {
        if (
            Instance != null &&
            Instance != this
        )
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (gameTitle == null && topPanel != null)
            gameTitle = topPanel.Find("Game Title")?.gameObject;
        mapTitleGroup = PrepareTitle(gameTitle);
        chapterTitleGroup = PrepareTitle(chapterTitle != null ? chapterTitle.gameObject : null);
        if (inGameContainer == null && topPanel != null)
            inGameContainer = topPanel.Find("In-Game Container")?.gameObject;
        if (startGameButton == null && inGameContainer != null)
            startGameButton = inGameContainer.transform.Find("Start Game")?.GetComponent<UnityEngine.UI.Button>();
        UpdateGameTitleVisibility();

        GameOptions.Initialize();
        if (GetComponent<MusicManager>() == null)
            gameObject.AddComponent<MusicManager>();

        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += OnSceneLoaded;
        GameStateManager.OnGameStateChanged += OnGameStateChanged;

        if (topPanel != null)
        {
            topPanel.anchoredPosition =
                new Vector2(
                    topPanel.anchoredPosition.x,
                    topStartY
                );
        }

        if (fadeImage != null)
        {
            fadeImage.alpha = 1f;
        }

        CloseAllPanels();
        UpdateMainPanel();
        UpdateOverlayEffect();
        UpdateCameraInput();
    }

    private void Start()
    {
        PrepareDayNightSlider(SceneManager.GetActiveScene());
        StartCoroutine(
            InitializeMenu()
        );
    }

    private void Update()
    {
        if (Launching) return;
        if (
            Input.GetKeyDown(
                KeyCode.Escape
            )
        )
        {
            HandleEscape();
        }
    }

    private IEnumerator InitializeMenu()
    {
        if (animationDelay > 0f)
        {
            yield return new WaitForSeconds(
                animationDelay
            );
        }

        if (topPanel == null)
        {
            FinishMenuIntro();
            yield break;
        }

        float elapsed = 0f;

        Vector2 topStartPosition =
            topPanel.anchoredPosition;

        Vector2 topTargetPosition =
            new Vector2(
                topStartPosition.x,
                topTargetY
            );

        while (
            elapsed <
            animationDuration
        )
        {
            elapsed +=
                Time.deltaTime;

            float t =
                elapsed /
                animationDuration;

            t =
                1f -
                Mathf.Pow(
                    1f - t,
                    3f
                );

            topPanel.anchoredPosition =
                Vector2.Lerp(
                    topStartPosition,
                    topTargetPosition,
                    t
                );

            if (fadeImage != null)
            {
                float fadeT =
                    Mathf.Clamp01(
                        t *
                        fadeSpeedMultiplier
                    );

                fadeImage.alpha =
                    Mathf.Lerp(
                        1f,
                        0f,
                        fadeT
                    );
            }

            yield return null;
        }

        topPanel.anchoredPosition =
            topTargetPosition;

        if (fadeImage != null)
        {
            fadeImage.alpha = 0f;
        }

        FinishMenuIntro();
    }

    // Include the preset buttons below the bar in the offscreen entrance position.
    private const float SliderHiddenY = 220f;

    private void PrepareDayNightSlider(Scene scene)
    {
        dayNightSlider = null;
        if (scene.name != "MainMenu")
            return;

        DayNightSlider slider = FindFirstObjectByType<DayNightSlider>();
        if (slider == null || slider.gameObject.scene != scene)
            return;

        dayNightSlider = slider.transform as RectTransform;
        if (dayNightSlider != null)
            SetSliderY(dayNightSlider, SliderHiddenY);
    }

    private void FinishMenuIntro()
    {
        menuInitialized = true;
        if (dayNightSlider != null)
            StartCoroutine(AnimateDayNightSlider(dayNightSlider));
    }

    private static IEnumerator AnimateDayNightSlider(RectTransform slider)
    {
        yield return MoveSliderY(slider, SliderHiddenY, -150f, 1.2f);
        yield return MoveSliderY(slider, -150f, -135f, 0.19f);
        yield return MoveSliderY(slider, -135f, -140f, 0.15f);
    }

    private static IEnumerator MoveSliderY(RectTransform slider, float from, float to, float duration)
    {
        float elapsed = 0f;
        while (slider != null && elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            SetSliderY(slider, Mathf.SmoothStep(from, to, elapsed / duration));
            yield return null;
        }
    }

    private static void SetSliderY(RectTransform slider, float y)
    {
        Vector2 position = slider.anchoredPosition;
        position.y = y;
        slider.anchoredPosition = position;
    }

    private void HandleEscape()
    {
        if (popupOpen)
        {
            ClosePopup();
            return;
        }

        if (
            currentState !=
            UIState.Normal
        )
        {
            SetState(
                UIState.Normal
            );
        }
    }

    public void SetState(
        UIState newState
    )
    {
        if (
            newState != UIState.Normal &&
            newState == currentState
        )
        {
            CloseAllMenus();
            return;
        }

        if (popupOpen)
        {
            ClosePopup();
        }

        currentState =
            newState;

        UpdateMainPanel();
        UpdateOverlayEffect();
        UpdateCameraInput();
    }

    private void LateUpdate()
    {
        if (followChapterCamera)
        {
            // The camera updates its eased blend in Update, including mid-move reversals.
            if (mainMenuCamera == null ||
                (currentState != UIState.ChapterFocus && !mainMenuCamera.IsReturningToMap))
            {
                followChapterCamera = false;
                UpdateGameTitleVisibility();
            }
            else
                BlendTitles(mainMenuCamera.ChapterBlend);
        }

        if (focusedPanel == null)
            return;

        if (mainMenuCamera == null ||
            (currentState != UIState.ChapterFocus && !mainMenuCamera.IsReturningToMap))
        {
            HideFocusedPanel();
            return;
        }

        focusedPanel.alpha = mainMenuCamera.ChapterPanelBlend;
        bool interactive = !Launching && currentState == UIState.ChapterFocus && focusedPanel.alpha >= 0.5f;
        focusedPanel.interactable = interactive;
        focusedPanel.blocksRaycasts = interactive;
    }

    private void HideFocusedPanel()
    {
        focusedPanel.gameObject.SetActive(false);
        focusedPanel.alpha = 1f;
        focusedPanel.interactable = true;
        focusedPanel.blocksRaycasts = true;
        focusedPanel = null;
    }

    private void UpdateMainPanel()
    {
        UpdateGameTitleVisibility();
        if (currentState != UIState.ChapterFocus && mainMenuCamera != null)
            mainMenuCamera.ReturnToMap();

        if (focusedPanel != null && currentState != UIState.Normal && currentState != UIState.ChapterFocus)
            HideFocusedPanel();

        if (currentState != UIState.LevelPreview)
            RestoreLevelPreviewCanvas();

        if (currentState != UIState.LevelPreview && currentLevelPreviewPanel != null)
        {
            currentLevelPreviewPanel.SetActive(false);
            currentLevelPreviewPanel = null;
        }

        if (archivePanel != null)
            archivePanel.SetActive(false);

        if (myLegionPanel != null)
            myLegionPanel.SetActive(false);

        if (achievementsPanel != null)
            achievementsPanel.SetActive(false);

        if (optionsPanel != null)
            optionsPanel.SetActive(false);

        if (levelPreviewContainer != null)
            levelPreviewContainer.SetActive(false);

        switch (currentState)
        {
            case UIState.Normal:
                break;

            case UIState.Archive:

                if (archivePanel != null)
                    archivePanel.SetActive(true);

                break;

            case UIState.MyLegion:

                if (myLegionPanel != null)
                    myLegionPanel.SetActive(true);

                break;

            case UIState.Achievements:

                if (achievementsPanel != null)
                    achievementsPanel.SetActive(true);

                break;

            case UIState.Options:

                if (optionsPanel != null)
                    optionsPanel.SetActive(true);

                break;

            case UIState.LevelPreview:

                if (levelPreviewContainer != null)
                    levelPreviewContainer.SetActive(true);

                if (
                    currentLevelPreviewPanel != null
                )
                {
                    currentLevelPreviewPanel.SetActive(true);
                }

                break;
        }
    }

    private void UpdateOverlayEffect()
    {
        if (uiOverlayEffect == null)
        {
            return;
        }

        if (popupOpen || (currentState != UIState.Normal && currentState != UIState.ChapterFocus))
        {
            uiOverlayEffect.Show();
        }
        else
        {
            uiOverlayEffect.Hide();
        }
    }

    private void UpdateCameraInput()
    {
        if (mainMenuCamera == null)
        {
            return;
        }

        mainMenuCamera.SetInputEnabled(!BlocksCameraInput);
    }

    private void CloseAllMenus()
    {
        currentState =
            UIState.Normal;

        UpdateMainPanel();
        UpdateOverlayEffect();
        UpdateCameraInput();
    }

    public void OpenArchive()
    {
        SetState(
            UIState.Archive
        );
    }

    public void OpenMyLegion()
    {
        SetState(
            UIState.MyLegion
        );
    }

    public void OpenAchievements()
    {
        if (demoMode)
        {
            OpenModal(achievementsDemoPopup);
            return;
        }

        SetState(
            UIState.Achievements
        );
    }

    public void OpenCampaigns()
    {
        if (demoMode)
        {
            OpenModal(campaignDemoPopup);
            return;
        }

        OpenMyLegion();
    }

    public void OpenOptions()
    {
        SetState(
            UIState.Options
        );
    }

    public void LaunchChapter(Action load)
    {
        if (Launching || ShowingCompletion) return;
        if (currentState != UIState.ChapterFocus || !mainMenuCamera || !mainMenuCamera.isActiveAndEnabled)
        {
            load();
            return;
        }
        StartCoroutine(PlayLaunch(mainMenuCamera, load));
    }

    private IEnumerator PlayLaunch(MainMenuCamera rig, Action load)
    {
        rig.BeginLaunch();
        try
        {
            while (rig && rig.isActiveAndEnabled && rig.IsTransitioning)
            {
                if (fadeImage) fadeImage.alpha = rig.LaunchBlend;
                yield return null;
            }
            if (!rig || !rig.Launching) yield break;
            if (fadeImage) fadeImage.alpha = 1f;
            yield return null;
            load();
            // A successful single-scene load destroys the menu rig.
            yield return null;
        }
        finally
        {
            if (rig) rig.CancelLaunch();
            if (fadeImage) fadeImage.alpha = 0f;
        }
    }

    public bool TryFocusChapter(Transform target, ChapterPanel panel)
    {
        if (Launching || ShowingCompletion) return true;
        if (target == null || mainMenuCamera == null || panel == null)
            return false;

        if (focusedPanel != null && focusedPanel.gameObject != panel.gameObject)
            HideFocusedPanel();
        if (chapterTitle != null) chapterTitle.text = panel.CivilizationName;
        followChapterCamera = chapterTitle != null && !string.IsNullOrWhiteSpace(chapterTitle.text);
        // SetState toggles an already open menu closed. A chapter switch stays in focus.
        if (currentState != UIState.ChapterFocus)
            SetState(UIState.ChapterFocus);
        mainMenuCamera.FocusChapter(target);
        if (!panel.TryGetComponent(out focusedPanel))
            focusedPanel = panel.gameObject.AddComponent<CanvasGroup>();
        focusedPanel.alpha = 0f;
        focusedPanel.interactable = false;
        focusedPanel.blocksRaycasts = false;
        panel.gameObject.SetActive(true);
        return true;
    }

    public void OpenLevelPreview(GameObject previewPanel)
    {
        if (previewPanel == null)
        {
            return;
        }

        if (popupOpen)
        {
            ClosePopup();
        }

        if (
            currentLevelPreviewPanel != null &&
            currentLevelPreviewPanel != previewPanel
        )
        {
            currentLevelPreviewPanel.SetActive(false);
        }

        currentLevelPreviewPanel =
            previewPanel;

        RestoreLevelPreviewCanvas();
        if (previewPanel.TryGetComponent<ChapterPanel>(out var chapter) && chapterTitle != null)
            chapterTitle.text = chapter.CivilizationName;
        if (chapter != null && uiOverlayEffect != null)
        {
            Canvas panelCanvas = previewPanel.GetComponent<Canvas>();
            Canvas overlayCanvas = uiOverlayEffect.GetComponentInParent<Canvas>();
            if (panelCanvas != null && overlayCanvas != null &&
                panelCanvas != overlayCanvas && panelCanvas.sortingOrder <= overlayCanvas.sortingOrder)
            {
                levelPreviewCanvas = panelCanvas;
                levelPreviewCanvasOrder = panelCanvas.sortingOrder;
                panelCanvas.sortingOrder = overlayCanvas.sortingOrder + 1;
            }
        }

        currentState =
            UIState.LevelPreview;

        UpdateMainPanel();
        UpdateOverlayEffect();
        UpdateCameraInput();
    }

    private void RestoreLevelPreviewCanvas()
    {
        if (levelPreviewCanvas != null)
            levelPreviewCanvas.sortingOrder = levelPreviewCanvasOrder;

        levelPreviewCanvas = null;
    }

    public void CloseUI()
    {
        if (popupOpen)
        {
            ClosePopup();
            return;
        }

        CloseAllMenus();
    }

    public void OpenExit()
    {
        OpenModal(SceneManager.GetActiveScene().name == "MainMenu" ? mainMenuExitPopup : inGameExitPopup);
    }

    private void OpenModal(GamePopup popup)
    {
        if (popup == null)
            return;

        ClosePopup();
        activePopup = popup;
        popupOpen = true;
        MovePopupAboveChapter(popup.transform);
        popup.Show();
        UpdateOverlayEffect();
        UpdateCameraInput();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (menuInitialized && mode == LoadSceneMode.Single && fadeImage) fadeImage.alpha = 0f;
        followChapterCamera = false;
        if (scene == SceneManager.GetActiveScene())
        {
            PrepareDayNightSlider(scene);
            if (menuInitialized && dayNightSlider != null)
                StartCoroutine(AnimateDayNightSlider(dayNightSlider));
        }

        UpdateGameTitleVisibility();
        ClosePopup();
        mainMenuCamera = FindFirstObjectByType<MainMenuCamera>();
        CloseAllMenus();
    }

    private void MovePopupAboveChapter(Transform popup)
    {
        if (currentState != UIState.LevelPreview || currentLevelPreviewPanel == null ||
            !currentLevelPreviewPanel.TryGetComponent<ChapterPanel>(out _))
            return;

        Canvas chapterCanvas = currentLevelPreviewPanel.GetComponent<Canvas>();
        if (chapterCanvas == null || popup.parent == chapterCanvas.transform)
            return;

        reparentedPopup = popup;
        originalPopupParent = popup.parent;
        popup.SetParent(chapterCanvas.transform, false);
    }

    private static CanvasGroup PrepareTitle(GameObject title)
    {
        if (title == null) return null;
        if (!title.TryGetComponent(out CanvasGroup group))
            group = title.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        return group;
    }

    private static void SetTitleAlpha(CanvasGroup group, float alpha)
    {
        if (group == null) return;
        if (group.alpha != alpha) group.alpha = alpha;
        if (group.gameObject.activeSelf != (alpha > 0f))
            group.gameObject.SetActive(alpha > 0f);
    }

    private void BlendTitles(float blend)
    {
        SetTitleAlpha(mapTitleGroup, 1f - blend);
        SetTitleAlpha(chapterTitleGroup, blend);
    }

    private void UpdateGameTitleVisibility()
    {
        bool inMenu = SceneManager.GetActiveScene().name == "MainMenu";
        if (!inMenu)
        {
            followChapterCamera = false;
            SetTitleAlpha(mapTitleGroup, 0f);
            SetTitleAlpha(chapterTitleGroup, 0f);
        }
        else if (followChapterCamera && mainMenuCamera != null)
            BlendTitles(mainMenuCamera.ChapterBlend);
        else
            BlendTitles(InChapterSelect && chapterTitle != null &&
                        !string.IsNullOrWhiteSpace(chapterTitle.text) ? 1f : 0f);
        if (inGameContainer != null) inGameContainer.SetActive(!inMenu);
        UpdateStartGameButton();
    }

    private void OnGameStateChanged(GameState state)
    {
        UpdateStartGameButton();
        if (state == GameState.Battle) PlayStartGameSound();
    }

    private void UpdateStartGameButton()
    {
        if (startGameButton != null)
            startGameButton.interactable = GameStateManager.Instance != null &&
                GameStateManager.Instance.CurrentState == GameState.Preparation;
    }

    public void StartBattle()
    {
        if (GameStateManager.Instance != null && GameStateManager.Instance.CurrentState == GameState.Preparation)
        {
            GameStateManager.Instance.StartBattle();
        }
    }

    private void PlayStartGameSound()
    {
        if (startGameSound == null) return;
        if (startGameAudioSource == null)
        {
            var player = new GameObject("Start Game Sound", typeof(AudioSource));
            player.transform.SetParent(transform, false);
            startGameAudioSource = player.GetComponent<AudioSource>();
            startGameAudioSource.playOnAwake = false;
            startGameAudioSource.spatialBlend = 0f;
            startGameAudioSource.priority = 0;
            // The default VFX channel follows saved VFX volume and live changes.
            player.AddComponent<OptionsAudioSource>();
        }
        startGameAudioSource.PlayOneShot(startGameSound, startGameSoundGain);
    }

    private void OnDestroy()
    {
        if (Instance != this) return;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        GameStateManager.OnGameStateChanged -= OnGameStateChanged;
        Instance = null;
    }

    public void OpenPopup()
    {
        if (popupPanel == null)
        {
            return;
        }

        popupOpen = true;

        popupPanel.SetActive(true);

        UpdateOverlayEffect();
        UpdateCameraInput();
    }

    public void ClosePopup()
    {
        popupOpen = false;
        if (activePopup != null)
            activePopup.Hide();
        activePopup = null;

        if (reparentedPopup != null && originalPopupParent != null)
            reparentedPopup.SetParent(originalPopupParent, false);
        reparentedPopup = null;
        originalPopupParent = null;

        if (popupPanel != null)
        {
            popupPanel.SetActive(false);
        }

        UpdateOverlayEffect();
        UpdateCameraInput();
    }

    private void CloseAllPanels()
    {
        if (archivePanel != null)
            archivePanel.SetActive(false);

        if (myLegionPanel != null)
            myLegionPanel.SetActive(false);

        if (achievementsPanel != null)
            achievementsPanel.SetActive(false);

        if (optionsPanel != null)
            optionsPanel.SetActive(false);

        if (levelPreviewContainer != null)
            levelPreviewContainer.SetActive(false);

        if (popupPanel != null)
            popupPanel.SetActive(false);

        if (campaignDemoPopup != null)
            campaignDemoPopup.gameObject.SetActive(false);
        if (achievementsDemoPopup != null)
            achievementsDemoPopup.gameObject.SetActive(false);
        if (mainMenuExitPopup != null)
            mainMenuExitPopup.gameObject.SetActive(false);
        if (inGameExitPopup != null)
            inGameExitPopup.gameObject.SetActive(false);

        currentLevelPreviewPanel =
            null;

        popupOpen = false;
        currentState = UIState.Normal;
    }

    public UIState GetCurrentState()
    {
        return currentState;
    }

    public bool IsPopupOpen()
    {
        return popupOpen;
    }
}

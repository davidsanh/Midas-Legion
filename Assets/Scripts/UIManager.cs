using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    public enum UIState
    {
        Normal,
        Archive,
        MyLegion,
        Achievements,
        Options,
        LevelPreview
    }

    [Header("Persistent Global UI")]
    [SerializeField] private RectTransform topPanel;
    [SerializeField] private GameObject gameTitle;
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

    [Header("Main Menu Camera")]
    [SerializeField] private MainMenuCamera mainMenuCamera;

    [Header("State")]
    [SerializeField]
    private UIState currentState =
        UIState.Normal;

    private GameObject currentLevelPreviewPanel;
    private bool popupOpen;
    private ExitConfirmation exitConfirmation;

    private float topStartY = 300f;
    private float topTargetY = 0f;

    private float animationDuration = 3f;
    private float animationDelay = 1f;

    private float fadeSpeedMultiplier = 1f;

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
        if (inGameContainer == null && topPanel != null)
            inGameContainer = topPanel.Find("In-Game Container")?.gameObject;
        if (startGameButton == null && inGameContainer != null)
            startGameButton = inGameContainer.transform.Find("Start Game")?.GetComponent<UnityEngine.UI.Button>();
        UpdateGameTitleVisibility();

        GameOptions.Initialize();
        if (GetComponent<MusicManager>() == null)
            gameObject.AddComponent<MusicManager>();
        if (optionsPanel != null && optionsPanel.GetComponent<OptionsMenu>() == null)
            optionsPanel.AddComponent<OptionsMenu>();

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
        StartCoroutine(
            InitializeMenu()
        );
    }

    private void Update()
    {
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
    }

    private void HandleEscape()
    {
        if (popupOpen)
        {
            ClosePopup();
            return;
        }

        if (
            currentState ==
            UIState.LevelPreview
        )
        {
            CloseLevelPreview();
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

        if (
            currentState ==
            UIState.LevelPreview &&
            newState != UIState.LevelPreview
        )
        {
            CloseLevelPreview();
        }

        currentState =
            newState;

        UpdateMainPanel();
        UpdateOverlayEffect();
        UpdateCameraInput();
    }

    private void UpdateMainPanel()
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

        bool shouldShowEffect =
            currentState != UIState.Normal &&
            currentState != UIState.LevelPreview;

        if (popupOpen)
        {
            shouldShowEffect = true;
        }

        if (shouldShowEffect)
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

        bool cameraInputEnabled =
            currentState == UIState.Normal &&
            !popupOpen;

        mainMenuCamera.SetInputEnabled(
            cameraInputEnabled
        );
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
        SetState(
            UIState.Achievements
        );
    }

    public void OpenOptions()
    {
        SetState(
            UIState.Options
        );
    }

    public void OpenLevelPreview(
        GameObject previewPanel,
        Transform cameraTarget,
        float previewZoom
    )
    {
        if (previewPanel == null)
        {
            return;
        }

        if (cameraTarget == null)
        {
            Debug.LogWarning(
                "UIManager: Level Preview Camera Target is missing."
            );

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

        currentState =
            UIState.LevelPreview;

        if (levelPreviewContainer != null)
        {
            levelPreviewContainer.SetActive(true);
        }

        currentLevelPreviewPanel.SetActive(true);

        UpdateOverlayEffect();
        UpdateCameraInput();

        if (mainMenuCamera != null)
        {
            mainMenuCamera.EnterLevelPreview(
                cameraTarget,
                previewZoom
            );
        }
        else
        {
            Debug.LogWarning(
                "UIManager: Main Menu Camera reference is missing."
            );
        }
    }

    private void CloseLevelPreview()
    {
        if (
            currentLevelPreviewPanel != null
        )
        {
            currentLevelPreviewPanel.SetActive(false);

            currentLevelPreviewPanel =
                null;
        }

        if (levelPreviewContainer != null)
        {
            levelPreviewContainer.SetActive(false);
        }

        currentState =
            UIState.Normal;

        UpdateOverlayEffect();
        UpdateCameraInput();

        if (mainMenuCamera != null)
        {
            mainMenuCamera.ExitLevelPreview();
        }
    }

    public void CloseUI()
    {
        if (popupOpen)
        {
            ClosePopup();
            return;
        }

        if (
            currentState ==
            UIState.LevelPreview
        )
        {
            CloseLevelPreview();
            return;
        }

        CloseAllMenus();
    }

    public void OpenExit()
    {
        if (exitConfirmation == null)
        {
            Transform parent = optionsPanel != null ? optionsPanel.transform.parent : topPanel.parent;
            exitConfirmation = ExitConfirmation.Create(parent, this);
        }

        ClosePopup();
        popupOpen = true;
        exitConfirmation.Show(SceneManager.GetActiveScene().name == "MainMenu");
        UpdateOverlayEffect();
        UpdateCameraInput();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        UpdateGameTitleVisibility();
        ClosePopup();
        mainMenuCamera = FindFirstObjectByType<MainMenuCamera>();
        CloseAllMenus();
    }

    private void UpdateGameTitleVisibility()
    {
        bool visible = SceneManager.GetActiveScene().name == "MainMenu";
        if (gameTitle != null && gameTitle.activeSelf != visible) gameTitle.SetActive(visible);
        if (inGameContainer != null && inGameContainer.activeSelf == visible) inGameContainer.SetActive(!visible);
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
        if (exitConfirmation != null) exitConfirmation.gameObject.SetActive(false);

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

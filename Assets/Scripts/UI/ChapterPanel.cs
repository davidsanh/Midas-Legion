using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class ChapterPanel : MonoBehaviour
{
    public static ChapterPanel Active { get; private set; }
    [SerializeField] private RectTransform frame;
    [SerializeField] private Graphic mapPreview;
    [SerializeField] private Button helpButton;
    [SerializeField] private Button dismissButton;
    [SerializeField] private Button closeButton;
    [SerializeField] private Button launchButton;
    [SerializeField] private TextMeshProUGUI launchLabel;
    [SerializeField] private TextMeshProUGUI loreTitle;
    [SerializeField] private TextMeshProUGUI lore;
    [SerializeField] private DayNightController worldLighting;
    [SerializeField] private Transform worldMapLocation;

    [SerializeField, Min(0)] private int chapterNumber;
    [SerializeField] private bool isTutorial;
    [SerializeField] private TMP_Text chapterProgressLabel;
    [SerializeField] private TMP_Text civilizationLabel;
    public string CivilizationName => civilizationLabel != null ? civilizationLabel.text : string.Empty;

    private static readonly Color[] MapTints =
    {
        Color.white,
        new Color32(255, 210, 165, 255),
        new Color32(104, 144, 232, 255)
    };

    private Action<ChapterTimeOfDay> launch;
    private Vector3 authoredFrameScale;
    private bool frameScaleInitialized;
    public Transform WorldMapLocation => worldMapLocation;

    private ChapterTimeOfDay selectedTime;
    private string chapterLoreTitle;
    private string chapterLore;
    private bool showingHelp;

    private void Awake()
    {
        if (frame != null)
        {
            authoredFrameScale = frame.localScale;
            frameScaleInitialized = true;
        }

        chapterLoreTitle = loreTitle.text;
        chapterLore = lore.text;

        helpButton.onClick.AddListener(() => SetHelp(!showingHelp));
        dismissButton.onClick.AddListener(Close);
        closeButton.onClick.AddListener(Close);
        launchButton.onClick.AddListener(() => launch?.Invoke(selectedTime));
    }

    public void SetLaunchAction(Action<ChapterTimeOfDay> startChapter)
    {
        launch = startChapter;
        launchButton.interactable = launch != null;
        launchLabel.text = launch == null ? "UNAVAILABLE" : isTutorial ? "TUTORIAL" : "START GAME";
    }

    public void RefreshProgress()
    {
        if (chapterProgressLabel != null)
        {
            int completedLevels = ChapterProgress.GetCompletedLevelCount(chapterNumber);
            chapterProgressLabel.text = $"LEVELS CLEARED {completedLevels:00}";
        }
    }

    private void OnEnable()
    {
        Active = this;
        RefreshProgress();
        FitFrame();
        SetHelp(false);
        if (worldLighting != null)
            worldLighting.DayNightValueChanged += RefreshTime;
        RefreshTime(0f);
    }

    private void OnDisable()
    {
        if (Active == this) Active = null;
        if (worldLighting != null)
            worldLighting.DayNightValueChanged -= RefreshTime;
    }

    private void RefreshTime(float _)
    {
        selectedTime = worldLighting != null && worldMapLocation != null
            ? worldLighting.GetTimeAt(worldMapLocation.position)
            : ChapterTimeOfDay.Day;
        if (mapPreview != null)
            mapPreview.color = MapTints[(int)selectedTime];
    }

    private void OnRectTransformDimensionsChange() => FitFrame();

    private void FitFrame()
    {
        if (!frameScaleInitialized || frame == null)
            return;

        Rect bounds = ((RectTransform)transform).rect;
        Vector2 size = frame.rect.size;
        float authoredWidth = size.x * Mathf.Abs(authoredFrameScale.x);
        float authoredHeight = size.y * Mathf.Abs(authoredFrameScale.y);
        if (bounds.width <= 0f || bounds.height <= 0f || authoredWidth <= 0f || authoredHeight <= 0f)
            return;

        float fit = Mathf.Min(1f, Mathf.Min(bounds.width / authoredWidth, bounds.height / authoredHeight));
        Vector3 fittedScale = authoredFrameScale * fit;
        if (frame.localScale != fittedScale)
            frame.localScale = fittedScale;
    }

    private void SetHelp(bool visible)
    {
        showingHelp = visible;
        loreTitle.text = visible ? "CHAPTER GUIDE" : chapterLoreTitle;
        lore.text = visible ? (launch != null
            ? "Select a time of day to preview the map lighting. Start Game opens the chapter."
            : "Select a time of day to preview the map lighting. This chapter is available to preview.") : chapterLore;
    }

    private static void Close() => UIManager.Instance?.CloseUI();
}

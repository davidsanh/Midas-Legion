using UnityEngine;
using UnityEngine.UI;

public class DayNightSlider : MonoBehaviour
{
    [Header("Slider")]

    [SerializeField]
    private Slider slider;
    [SerializeField] private Button[] timeTabs;
    private Button dawnButton;
    private CanvasGroup dawnGroup;
    private UIMainMenuButton dawnHover;
    private Canvas sliderCanvas;
    private Transform TimeLocation => ChapterPanel.Active != null ? ChapterPanel.Active.WorldMapLocation : null;


    [SerializeField]
    private DayNightController dayNightController;


    [Header("Sun Shine")]

    [SerializeField]
    private CanvasGroup sunBarShine;


    [Header("Moon Shine")]

    [SerializeField]
    private CanvasGroup moonBarShine;


    [Header("Rotation")]

    [SerializeField]
    private RectTransform rotationImage;


    [SerializeField]
    private float rotationAmount = 5f;


    [Header("Sun Image")]

    [SerializeField]
    private RectTransform sunImage;


    [SerializeField]
    private Vector3 sunMinScale = Vector3.one;


    [SerializeField]
    private Vector3 sunMaxScale = Vector3.one;


    [Header("Moon Image")]

    [SerializeField]
    private RectTransform moonImage;


    [SerializeField]
    private Vector3 moonMinScale = Vector3.one;


    [SerializeField]
    private Vector3 moonMaxScale = Vector3.one;


    [Header("Fade")]

    [SerializeField]
    private float fadeSpeed = 3f;


    private float previousValue;


    private void Awake()
    {
        if (slider == null)
        {
            slider = GetComponent<Slider>();
        }


        if (slider == null)
        {
            return;
        }


        slider.minValue = 0f;
        slider.maxValue = 100f;
        InitializeTimeButtons();


        previousValue = slider.value;


        slider.onValueChanged.AddListener(
            OnSliderValueChanged
        );


        OnSliderValueChanged(
            slider.value
        );
    }


    private void InitializeTimeButtons()
    {
        if (timeTabs == null || timeTabs.Length == 0) return;

        sliderCanvas = gameObject.AddComponent<Canvas>();
        gameObject.AddComponent<GraphicRaycaster>();

        for (int i = 0; i < timeTabs.Length; i++)
        {
            Button tab = timeTabs[i];
            var time = (ChapterTimeOfDay)i;
            if (time == ChapterTimeOfDay.Dawn)
            {
                dawnButton = tab;
                dawnGroup = tab.gameObject.AddComponent<CanvasGroup>();
                dawnHover = tab.GetComponent<UIMainMenuButton>();
            }
            tab.onClick.AddListener(() => dayNightController.SetChapterPreview(time, TimeLocation));
        }
    }

    private void RefreshDawn()
    {
        if (dawnButton == null) return;
        bool available = ChapterPanel.Active != null &&
                         (UIManager.Instance == null || UIManager.Instance.InChapterSelect);
        if (dawnButton.interactable == available && dawnGroup.blocksRaycasts == available) return;
        dawnButton.interactable = available;
        dawnGroup.blocksRaycasts = available;
        dawnGroup.alpha = available ? 1f : 0.4f;
        if (dawnHover != null) dawnHover.enabled = available;
    }

    private void LateUpdate()
    {
        RefreshDawn();
        if (sliderCanvas == null) return;
        var chapterCanvas = ChapterPanel.Active != null ? ChapterPanel.Active.GetComponent<Canvas>() : null;
        bool inChapter = chapterCanvas != null;
        if (sliderCanvas.overrideSorting != inChapter)
            sliderCanvas.overrideSorting = inChapter;
        if (inChapter && sliderCanvas.sortingOrder != chapterCanvas.sortingOrder + 1)
            sliderCanvas.sortingOrder = chapterCanvas.sortingOrder + 1;
    }

    private void OnEnable()
    {
        RefreshDawn();
        if (dayNightController != null)
        {
            dayNightController.DayNightValueChanged += SyncSliderValue;
            SyncSliderValue(dayNightController.DayNightValue);
        }
    }

    private void OnDisable()
    {
        if (dayNightController != null)
            dayNightController.DayNightValueChanged -= SyncSliderValue;
    }

    private void OnDestroy()
    {
        if (slider != null)
        {
            slider.onValueChanged.RemoveListener(
                OnSliderValueChanged
            );
        }
    }


    private void Update()
    {
        FadeShines();
    }


    private void OnSliderValueChanged(float value)
    {
        UpdateSliderVisuals(value);

        if (dayNightController != null)
        {
            dayNightController.SetDayNightValue(
                value
            );
        }
    }

    private void SyncSliderValue(float value)
    {
        if (slider == null || slider.value == value)
            return;

        slider.SetValueWithoutNotify(value);
        UpdateSliderVisuals(slider.value);
    }

    private void UpdateSliderVisuals(float value)
    {
        UpdateCelestialScales(
            value
        );


        if (value < previousValue)
        {
            ShowSunShine();
            RotateImage(
                rotationAmount
            );
        }
        else if (value > previousValue)
        {
            ShowMoonShine();
            RotateImage(
                -rotationAmount
            );
        }


        previousValue = value;
    }


    public void SetSliderValue(float value)
    {
        if (slider == null)
        {
            return;
        }


        slider.value =
            Mathf.Clamp(
                value,
                slider.minValue,
                slider.maxValue
            );
    }


    private void UpdateCelestialScales(float value)
    {
        float normalizedValue =
            Mathf.InverseLerp(
                0f,
                100f,
                value
            );


        if (sunImage != null)
        {
            sunImage.localScale =
                Vector3.Lerp(
                    sunMinScale,
                    sunMaxScale,
                    normalizedValue
                );
        }


        if (moonImage != null)
        {
            moonImage.localScale =
                Vector3.Lerp(
                    moonMaxScale,
                    moonMinScale,
                    normalizedValue
                );
        }
    }


    private void ShowSunShine()
    {
        if (sunBarShine != null)
        {
            sunBarShine.alpha = 1f;
        }
    }


    private void ShowMoonShine()
    {
        if (moonBarShine != null)
        {
            moonBarShine.alpha = 1f;
        }
    }


    private void RotateImage(float amount)
    {
        if (rotationImage == null)
        {
            return;
        }


        rotationImage.Rotate(
            0f,
            0f,
            amount
        );
    }


    private void FadeShines()
    {
        if (sunBarShine != null)
        {
            sunBarShine.alpha =
                Mathf.MoveTowards(
                    sunBarShine.alpha,
                    0f,
                    fadeSpeed * Time.deltaTime
                );
        }


        if (moonBarShine != null)
        {
            moonBarShine.alpha =
                Mathf.MoveTowards(
                    moonBarShine.alpha,
                    0f,
                    fadeSpeed * Time.deltaTime
                );
        }
    }
}

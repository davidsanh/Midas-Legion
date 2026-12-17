using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Connects the authored Options panel to the player's saved settings.</summary>
public class OptionsMenu : MonoBehaviour
{
    [Serializable]
    private class Tab
    {
        public Button button;
        public TMP_Text label;
        public GameObject page;
        private Color normalLabelColor;

        public void Initialize() => normalLabelColor = label.color;

        public void SetSelected(bool selected, Sprite selectedSprite, Color selectedLabelColor)
        {
            page.SetActive(selected);
            button.image.overrideSprite = selected ? selectedSprite : null;
            label.color = selected && selectedSprite != null ? selectedLabelColor : normalLabelColor;
        }
    }

    [Serializable]
    private class VolumeControl
    {
        public Slider slider;
        public TMP_Text valueLabel;

        public void Bind(float initial, Action<float> setVolume)
        {
            slider.SetValueWithoutNotify(initial);
            UpdateLabel(initial);
            slider.onValueChanged.AddListener(value =>
            {
                setVolume(value);
                UpdateLabel(value);
                GameOptions.ApplyAudio();
            });
        }

        private void UpdateLabel(float value) => valueLabel.text = Mathf.RoundToInt(value * 100) + "%";
    }

    [SerializeField] private Sprite selectedTabSprite;
    [SerializeField] private Tab[] tabs;
    [SerializeField] private Toggle healthbars;
    [SerializeField] private TMP_Dropdown resolution, mode, quality, textures, filtering, vsync, frameRate;
    [SerializeField] private Button applyVideoButton;
    [SerializeField] private GameObject confirmation;
    [SerializeField] private TMP_Text status;
    [SerializeField] private Button keepButton, revertButton;
    [SerializeField] private VolumeControl master, vfx, music, voice;

    private readonly List<Vector2Int> resolutions = new List<Vector2Int>();
    private static readonly int[] FrameRates = { 30, 60, 90, 120, 144, 165, 240, 360, -1 };
    private static readonly Color SelectedTabLabelColor = new Color(.09f, .08f, .065f, 1);
    private int oldWidth, oldHeight, oldMode;
    private float confirmUntil;
    private bool pendingDisplay;

    private void Awake()
    {
        GameOptions.Initialize();
        PopulateVideoOptions();

        foreach (var tab in tabs)
        {
            tab.Initialize();
            tab.button.onClick.AddListener(() => SelectTab(tab));
        }

        healthbars.onValueChanged.AddListener(SetHealthbars);
        vsync.onValueChanged.AddListener(value => frameRate.interactable = value == 0);
        applyVideoButton.onClick.AddListener(ApplyVideo);
        keepButton.onClick.AddListener(KeepDisplay);
        revertButton.onClick.AddListener(RevertDisplay);

        var settings = GameOptions.Current;
        master.Bind(settings.master, value => settings.master = value);
        vfx.Bind(settings.vfx, value => settings.vfx = value);
        music.Bind(settings.music, value => settings.music = value);
        voice.Bind(settings.voice, value => settings.voice = value);

        confirmation.SetActive(false);
        SelectTab(tabs[0]);
    }

    private void OnEnable()
    {
        healthbars.SetIsOnWithoutNotify(GameOptions.Current.alwaysShowHealthbars);
        RefreshVideo();
    }

    private void OnDisable()
    {
        if (pendingDisplay)
            RevertDisplay();
        GameOptions.Save();
    }

    private void Update()
    {
        if (!pendingDisplay)
            return;

        status.text = "Keep these display settings?\nReverting in " +
            Mathf.CeilToInt(confirmUntil - Time.unscaledTime) + " seconds";
        if (Time.unscaledTime >= confirmUntil)
            RevertDisplay();
    }

    private void SelectTab(Tab selectedTab)
    {
        foreach (var tab in tabs)
            tab.SetSelected(tab == selectedTab, selectedTabSprite, SelectedTabLabelColor);

        if (resolution.isActiveAndEnabled)
            RefreshVideo();
    }

    private void SetHealthbars(bool visible)
    {
        GameOptions.Current.alwaysShowHealthbars = visible;
        HealthBarManager.Instance?.SetHealthBarsVisible(visible);
        GameOptions.Save();
    }

    private void PopulateVideoOptions()
    {
        foreach (var displayResolution in Screen.resolutions)
        {
            var size = new Vector2Int(displayResolution.width, displayResolution.height);
            if (!resolutions.Contains(size))
                resolutions.Add(size);
        }

        var settings = GameOptions.Current;
        var current = new Vector2Int(settings.width, settings.height);
        if (!resolutions.Contains(current))
            resolutions.Add(current);

        resolutions.Sort((a, b) => a.x == b.x ? a.y.CompareTo(b.y) : a.x.CompareTo(b.x));
        resolution.ClearOptions();
        resolution.AddOptions(resolutions.Select(size => size.x + " x " + size.y).ToList());
        quality.ClearOptions();
        quality.AddOptions(QualitySettings.names.ToList());
    }

    private void RefreshVideo()
    {
        var d = GameOptions.Current;
        resolution.SetValueWithoutNotify(Mathf.Max(0, resolutions.IndexOf(new Vector2Int(d.width, d.height))));
        mode.SetValueWithoutNotify(d.mode); quality.SetValueWithoutNotify(d.quality);
        textures.SetValueWithoutNotify(d.textureLimit); filtering.SetValueWithoutNotify(d.filtering);
        vsync.SetValueWithoutNotify(d.vsync);
        frameRate.SetValueWithoutNotify(Mathf.Max(0, System.Array.IndexOf(FrameRates, d.frameRate)));
        frameRate.interactable = d.vsync == 0;
    }
    private void ApplyVideo()
    {
        if (pendingDisplay) return;
        var d = GameOptions.Current;
        oldWidth = Screen.width; oldHeight = Screen.height; oldMode = GameOptions.ModeIndex(Screen.fullScreenMode);
        var size = resolutions[resolution.value];
        d.width = size.x; d.height = size.y; d.mode = mode.value;
        d.quality = quality.value; d.textureLimit = textures.value; d.filtering = filtering.value;
        d.vsync = vsync.value; d.frameRate = FrameRates[frameRate.value];
        pendingDisplay = oldWidth != d.width || oldHeight != d.height || oldMode != d.mode;
        GameOptions.ApplyVideo(pendingDisplay);
        if (pendingDisplay)
        {
            confirmUntil = Time.unscaledTime + 15;
            confirmation.SetActive(true);
            confirmation.transform.SetAsLastSibling();
        }
        else GameOptions.Save();
    }
    private void KeepDisplay()
    {
        pendingDisplay = false; confirmation.SetActive(false); GameOptions.Save();
    }
    private void RevertDisplay()
    {
        pendingDisplay = false;
        var d = GameOptions.Current;
        d.width = oldWidth; d.height = oldHeight; d.mode = oldMode;
        Screen.SetResolution(oldWidth, oldHeight, GameOptions.DisplayMode(oldMode));
        confirmation.SetActive(false); RefreshVideo(); GameOptions.Save();
    }
    private void OnApplicationPause(bool paused)
    {
        if (paused)
            GameOptions.Save();
    }

    private void OnApplicationQuit() => GameOptions.Save();
}

using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Builds the settings controls inside Game UI's existing OPTIONS panel.</summary>
public class OptionsMenu : MonoBehaviour
{
    private readonly List<GameObject> pages = new List<GameObject>();
    private readonly List<Button> tabs = new List<Button>();
    private readonly List<Vector2Int> resolutions = new List<Vector2Int>();
    private TMP_Dropdown resolution, mode, quality, textures, filtering, vsync, frameRate;
    private TMP_Text status;
    private GameObject confirmation;
    private int oldWidth, oldHeight, oldMode;
    private float confirmUntil;
    private bool pendingDisplay;
    private readonly int[] frameRates = { 30, 60, 90, 120, 144, 165, 240, 360, -1 };
    private static readonly Color Gold = new Color(1, .8f, .5f);
    private static readonly Color Dark = new Color(.09f, .08f, .065f, 1);

    private void Awake()
    {
        GameOptions.Initialize();
        // This panel is intentionally built once, and persists with UIManager.
        var blocker = gameObject.AddComponent<Image>();
        blocker.color = new Color(0, 0, 0, .35f);
        var window = Box("Options Window", transform, new Vector2(.18f, .12f), new Vector2(.82f, .85f), Dark);
        Text("OPTIONS", window, new Vector2(.05f, .87f), new Vector2(.8f, .98f), 32);
        Button("Close", window, new Vector2(.82f, .9f), new Vector2(.97f, .98f), () => UIManager.Instance.CloseUI());
        string[] names = { "Gameplay", "Video", "Audio" };
        for (int i = 0; i < names.Length; i++)
        {
            int index = i;
            tabs.Add(Button(names[i], window, new Vector2(.05f + i * .3f, .78f),
                new Vector2(.33f + i * .3f, .86f), () => SelectTab(index)));
            pages.Add(Rect(names[i] + " Panel", window, new Vector2(.05f, .12f), new Vector2(.95f, .75f)).gameObject);
        }
        BuildGameplay(pages[0].transform);
        BuildVideo(pages[1].transform);
        BuildAudio(pages[2].transform);
        Text("Preferences are saved automatically. Apply to change video settings.", window,
            new Vector2(.05f, .025f), new Vector2(.95f, .09f), 16);
        confirmation = Box("Display Confirmation", window, new Vector2(.12f, .27f), new Vector2(.88f, .64f), Dark).gameObject;
        status = Text("", confirmation.transform, new Vector2(.06f, .48f), new Vector2(.94f, .92f), 22);
        Button("Keep", confirmation.transform, new Vector2(.07f, .1f), new Vector2(.47f, .36f), KeepDisplay);
        Button("Revert", confirmation.transform, new Vector2(.53f, .1f), new Vector2(.93f, .36f), RevertDisplay);
        confirmation.SetActive(false);
        SelectTab(0);
    }

    private void OnEnable() { if (resolution != null) RefreshVideo(); }
    private void OnDisable()
    {
        if (pendingDisplay) RevertDisplay();
        if (GameOptions.Current != null) GameOptions.Save();
    }
    private void Update()
    {
        if (!pendingDisplay) return;
        status.text = "Keep these display settings?\nReverting in " + Mathf.CeilToInt(confirmUntil - Time.unscaledTime) + " seconds";
        if (Time.unscaledTime >= confirmUntil) RevertDisplay();
    }
    private void SelectTab(int index)
    {
        for (int i = 0; i < pages.Count; i++)
        {
            pages[i].SetActive(i == index);
            tabs[i].GetComponent<Image>().color = i == index ? new Color(.38f, .27f, .13f) : new Color(.18f, .16f, .13f);
        }
        if (index == 1) RefreshVideo();
    }
    private void BuildGameplay(Transform parent)
    {
        var row = Box("Always show healthbars", parent, new Vector2(0, .8f),
            new Vector2(1, .95f), Color.clear);
        var box = Box("Checkbox", row, new Vector2(0, .5f), new Vector2(0, .5f),
            new Color(.2f, .18f, .15f));
        box.pivot = new Vector2(0, .5f);
        box.sizeDelta = new Vector2(32, 32);
        var checkmark = Text("\u2713", box, Vector2.zero, Vector2.one, 26);
        checkmark.alignment = TextAlignmentOptions.Center;
        var label = Text("Always show healthbars", row, Vector2.zero, Vector2.one, 22);
        label.rectTransform.offsetMin = new Vector2(46, 0);
        var toggle = row.gameObject.AddComponent<Toggle>();
        toggle.targetGraphic = box.GetComponent<Image>();
        toggle.graphic = checkmark;
        toggle.SetIsOnWithoutNotify(GameOptions.Current.alwaysShowHealthbars);
        toggle.onValueChanged.AddListener(visible =>
        {
            GameOptions.Current.alwaysShowHealthbars = visible;
            HealthBarManager.Instance?.SetHealthBarsVisible(visible);
            GameOptions.Save();
        });
        Text("Start with healthbars visible. Press Tab during play to show or hide them.",
            parent, new Vector2(0, .6f), new Vector2(1, .77f), 18);
    }

    private void BuildVideo(Transform parent)
    {
        foreach (var r in Screen.resolutions)
        {
            var size = new Vector2Int(r.width, r.height);
            if (!resolutions.Contains(size)) resolutions.Add(size);
        }
        var current = new Vector2Int(GameOptions.Current.width, GameOptions.Current.height);
        if (!resolutions.Contains(current)) resolutions.Add(current);
        resolutions.Sort((a, b) => a.x == b.x ? a.y.CompareTo(b.y) : a.x.CompareTo(b.x));
        resolution = Dropdown("Resolution", parent, 0, resolutions.Select(r => r.x + " x " + r.y).ToArray());
        mode = Dropdown("Display mode", parent, 1, new[] { "Fullscreen", "Borderless", "Windowed" });
        quality = Dropdown("Quality preset", parent, 2, QualitySettings.names);
        textures = Dropdown("Texture quality", parent, 3, new[] { "Full", "Half", "Quarter", "Eighth" });
        filtering = Dropdown("Anisotropic filtering", parent, 4, new[] { "Off", "Per texture", "Forced on" });
        vsync = Dropdown("VSync", parent, 5, new[] { "Off", "Every refresh", "Every second refresh" });
        frameRate = Dropdown("Frame rate limit", parent, 6, frameRates.Select(f => f < 0 ? "Unlimited" : f + " FPS").ToArray());
        vsync.onValueChanged.AddListener(v => frameRate.interactable = v == 0);
        Button("Apply Video", parent, new Vector2(.55f, 0), new Vector2(1, .1f), ApplyVideo);
        RefreshVideo();
    }
    private void RefreshVideo()
    {
        var d = GameOptions.Current;
        resolution.SetValueWithoutNotify(Mathf.Max(0, resolutions.IndexOf(new Vector2Int(d.width, d.height))));
        mode.SetValueWithoutNotify(d.mode); quality.SetValueWithoutNotify(d.quality);
        textures.SetValueWithoutNotify(d.textureLimit); filtering.SetValueWithoutNotify(d.filtering);
        vsync.SetValueWithoutNotify(d.vsync);
        frameRate.SetValueWithoutNotify(Mathf.Max(0, System.Array.IndexOf(frameRates, d.frameRate)));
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
        d.vsync = vsync.value; d.frameRate = frameRates[frameRate.value];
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
    private void BuildAudio(Transform parent)
    {
        var d = GameOptions.Current;
        Volume("Master", parent, 0, d.master, v => d.master = v);
        Volume("VFX", parent, 1, d.vfx, v => d.vfx = v);
        Volume("Music", parent, 2, d.music, v => d.music = v);
        Volume("Voicelines", parent, 3, d.voice, v => d.voice = v);
    }
    private void Volume(string title, Transform parent, int index, float initial, UnityEngine.Events.UnityAction<float> change)
    {
        float y = .8f - index * .19f;
        Text(title, parent, new Vector2(0, y), new Vector2(.32f, y + .12f), 22);
        var value = Text(Mathf.RoundToInt(initial * 100) + "%", parent, new Vector2(.85f, y), new Vector2(1, y + .12f), 20);
        var root = Rect(title + " Slider", parent, new Vector2(.35f, y + .025f), new Vector2(.82f, y + .095f));
        var background = Box("Track", root, new Vector2(0, .35f), new Vector2(1, .65f), new Color(.25f, .23f, .2f));
        var area = Rect("Handle Area", root, Vector2.zero, Vector2.one);
        area.offsetMin = new Vector2(10, 0); area.offsetMax = new Vector2(-10, 0);
        var handle = Box("Handle", area, Vector2.zero, new Vector2(0, 1), Gold);
        handle.sizeDelta = new Vector2(20, 0);
        var slider = root.gameObject.AddComponent<Slider>();
        slider.targetGraphic = handle.GetComponent<Image>(); slider.handleRect = handle;
        slider.minValue = 0; slider.maxValue = 1; slider.SetValueWithoutNotify(initial);
        slider.onValueChanged.AddListener(v => { change(v); value.text = Mathf.RoundToInt(v * 100) + "%"; GameOptions.ApplyAudio(); });
        // Persist when the menu closes, avoiding disk writes while dragging.
    }
    private void OnApplicationPause(bool paused) { if (paused) GameOptions.Save(); }
    private void OnApplicationQuit() { GameOptions.Save(); }
    private void OnDestroy() { if (GameOptions.Current != null) GameOptions.Save(); }

    private TMP_Dropdown Dropdown(string title, Transform parent, int index, string[] options)
    {
        float y = .89f - index * .125f;
        Text(title, parent, new Vector2(0, y), new Vector2(.48f, y + .1f), 20);
        var root = Box(title, parent, new Vector2(.5f, y), new Vector2(1, y + .1f), new Color(.2f, .18f, .15f));
        var caption = Text("", root, new Vector2(.04f, 0), new Vector2(.94f, 1), 19);
        var dropdown = root.gameObject.AddComponent<TMP_Dropdown>();
        dropdown.targetGraphic = root.GetComponent<Image>(); dropdown.captionText = caption;
        var template = Box("Template", root, new Vector2(0, 0), new Vector2(1, 0), Dark);
        template.pivot = new Vector2(.5f, 1); template.sizeDelta = new Vector2(0, 220);
        var scroll = template.gameObject.AddComponent<ScrollRect>(); scroll.horizontal = false;
        var viewport = Box("Viewport", template, Vector2.zero, Vector2.one, Dark);
        viewport.gameObject.AddComponent<Mask>().showMaskGraphic = false;
        var content = Rect("Content", viewport, new Vector2(0, 1), Vector2.one);
        content.pivot = new Vector2(.5f, 1); content.sizeDelta = new Vector2(0, 36);
        var item = Box("Item", content, new Vector2(0, .5f), new Vector2(1, .5f), new Color(.22f, .19f, .14f));
        item.sizeDelta = new Vector2(0, 36);
        var toggle = item.gameObject.AddComponent<Toggle>(); toggle.targetGraphic = item.GetComponent<Image>();
        var mark = Box("Selected", item, new Vector2(0, .15f), new Vector2(.025f, .85f), Gold);
        toggle.graphic = mark.GetComponent<Image>();
        dropdown.itemText = Text("Option", item, new Vector2(.05f, 0), Vector2.one, 19);
        scroll.viewport = viewport; scroll.content = content;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        dropdown.template = template; template.gameObject.SetActive(false);
        dropdown.AddOptions(new List<string>(options));
        return dropdown;
    }
    private static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max)
    {
        var go = new GameObject(name, typeof(RectTransform)); go.layer = 5;
        var rect = (RectTransform)go.transform; rect.SetParent(parent, false);
        rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }
    private static RectTransform Box(string name, Transform parent, Vector2 min, Vector2 max, Color color)
    {
        var rect = Rect(name, parent, min, max); rect.gameObject.AddComponent<Image>().color = color; return rect;
    }
    private static TMP_Text Text(string text, Transform parent, Vector2 min, Vector2 max, float size)
    {
        var rect = Rect(text, parent, min, max);
        var label = rect.gameObject.AddComponent<TextMeshProUGUI>(); label.text = text;
        label.fontSize = size; label.color = Gold; label.alignment = TextAlignmentOptions.MidlineLeft;
        label.raycastTarget = false; return label;
    }
    private static Button Button(string title, Transform parent, Vector2 min, Vector2 max, UnityEngine.Events.UnityAction action)
    {
        var rect = Box(title, parent, min, max, new Color(.18f, .16f, .13f));
        var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = rect.GetComponent<Image>();
        var text = Text(title, rect, Vector2.zero, Vector2.one, 21); text.alignment = TextAlignmentOptions.Center;
        button.onClick.AddListener(action); return button;
    }
}

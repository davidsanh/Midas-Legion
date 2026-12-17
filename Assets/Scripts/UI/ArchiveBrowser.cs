using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class ArchiveBrowser : MonoBehaviour
{
    [Serializable]
    private class Entry
    {
        public GameObject page;
        public GameObject facts;
        public TMP_Text nameLabel;
        public TMP_Text periodLabel;
        public Sprite icon;
        public string[] regions;
        public GameObject[] pageNavigation;
    }

    [SerializeField] private TMP_Text title;
    [SerializeField] private Sprite buttonSprite;
    [SerializeField] private Entry[] entries;

    private static readonly string[] Regions = { "All", "Europe", "Asia", "Africa", "Americas" };
    private static readonly Color Gold = new Color32(255, 204, 128, 255);
    private static readonly Color Ivory = new Color32(255, 241, 219, 255);
    private static readonly Color Brown = new Color32(134, 111, 84, 255);
    private static readonly Color Selected = new Color32(255, 210, 112, 255);

    private RectTransform browser;
    private Vector2 archiveTitleSize;
    private float archiveTitleFontSize;
    private Button toggle;
    private RectTransform toggleArrow;
    private TMP_InputField search;
    private TMP_Text emptyLabel;
    private ScrollRect list;
    private Image[] tabs;
    private Image[] rows;
    private int region;

    private void Awake()
    {
        archiveTitleSize = ((RectTransform)title.transform.parent).sizeDelta;
        archiveTitleFontSize = title.fontSize;

        RectTransform panel = (RectTransform)transform;
        toggle = AddButton("Browse toggle", panel, new Rect(107, 295, 342, 52), Gold);
        RectTransform toggleRect = (RectTransform)toggle.transform;
        AddLabel("Label", toggleRect, new Rect(-160, -24, 300, 48),
            "Browse Civilizations", 23, Gold, TextAlignmentOptions.Center);
        toggleArrow = AddLabel("Arrow", toggleRect, new Rect(126, -16, 30, 32),
            ">", 24, Gold, TextAlignmentOptions.Center).rectTransform;
        toggleArrow.localRotation = Quaternion.Euler(0, 0, -90);
        toggle.onClick.AddListener(() => SetBrowsing(!browser.gameObject.activeSelf));

        browser = AddRect("Browse Civilizations", panel, new Rect(-450, -372, 900, 592));
        RectTransform searchBox = AddRect("Search civilizations", browser, new Rect(-450, 246, 900, 46));
        Image searchBackground = AddBackground(searchBox, Brown);
        RectTransform textArea = AddRect("Text Area", searchBox, new Rect(-425, -20, 850, 40));
        textArea.gameObject.AddComponent<RectMask2D>();
        TMP_Text placeholder = AddLabel("Placeholder", textArea, new Rect(-425, -20, 850, 40),
            "Search civilizations...", 22, new Color32(220, 200, 172, 255));
        placeholder.fontStyle = FontStyles.Italic;
        TMP_Text searchText = AddLabel("Text", textArea, new Rect(-425, -20, 850, 40), "", 22, Ivory);
        searchText.richText = false;
        search = searchBox.gameObject.AddComponent<TMP_InputField>();
        search.targetGraphic = searchBackground;
        search.textViewport = textArea;
        search.textComponent = searchText;
        search.placeholder = placeholder;
        search.onValueChanged.AddListener(_ => RefreshResults());

        tabs = new Image[Regions.Length];
        for (int i = 0; i < Regions.Length; i++)
        {
            int index = i;
            Button tab = AddButton(Regions[i], browser, new Rect(-450 + i * 182, 194, 172, 44), Brown);
            tabs[i] = (Image)tab.targetGraphic;
            AddLabel("Label", (RectTransform)tab.transform, new Rect(-82, -20, 164, 40),
                Regions[i], 21, Ivory, TextAlignmentOptions.Center);
            tab.onClick.AddListener(() =>
            {
                region = index;
                RefreshResults();
            });
        }

        RectTransform viewport = AddRect("Results", browser, new Rect(-450, -250, 900, 436));
        viewport.gameObject.AddComponent<RectMask2D>();
        list = viewport.gameObject.AddComponent<ScrollRect>();
        list.viewport = viewport;
        list.horizontal = false;
        list.movementType = ScrollRect.MovementType.Clamped;
        list.scrollSensitivity = 35;
        RectTransform content = AddRect("Rows", viewport, new Rect(-450, 0, 900, 0));
        content.anchorMin = content.anchorMax = new Vector2(0.5f, 1);
        content.pivot = new Vector2(0.5f, 1);
        content.anchoredPosition = Vector2.zero;
        list.content = content;

        rows = new Image[entries.Length];
        for (int i = 0; i < entries.Length; i++)
        {
            Entry entry = entries[i];
            Button row = AddButton(entry.nameLabel.text, content, new Rect(-450, -66, 900, 66), Brown);
            rows[i] = (Image)row.targetGraphic;
            RectTransform rowRect = (RectTransform)row.transform;
            Image icon = AddRect("Emblem", rowRect, new Rect(-428, -28, 70, 56)).gameObject.AddComponent<Image>();
            icon.sprite = entry.icon;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            AddLabel("Name", rowRect, new Rect(-338, 0, 730, 30), entry.nameLabel.text, 24, Ivory);
            AddLabel("Period", rowRect, new Rect(-338, -26, 730, 26), entry.periodLabel.text, 19, Gold);
            AddLabel("Open entry", rowRect, new Rect(376, -29, 48, 58), ">", 30, Gold, TextAlignmentOptions.Center);
            row.onClick.AddListener(() =>
            {
                foreach (Entry candidate in entries)
                    candidate.page.SetActive(candidate == entry);
                SetBrowsing(false);
            });
        }

        emptyLabel = AddLabel("Empty results", browser, new Rect(-450, 118, 900, 54),
            "No civilizations found.", 24, Ivory, TextAlignmentOptions.Center);
        AddLabel("Instructions", browser, new Rect(-450, -290, 900, 36),
            "Select a civilization to explore its history.", 20, Ivory, TextAlignmentOptions.Center)
            .fontStyle = FontStyles.Italic;
        browser.gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        if (browser != null && browser.gameObject.activeSelf)
            SetBrowsing(false);
    }

    private void SetBrowsing(bool browsing)
    {
        foreach (Entry entry in entries)
        {
            entry.facts.SetActive(!browsing);
            foreach (GameObject navigation in entry.pageNavigation)
                navigation.SetActive(!browsing);
        }

        title.text = browsing ? "BROWSE CIVILIZATIONS" : "ARCHIVE";
        title.fontSize = browsing ? archiveTitleFontSize * 0.8f : archiveTitleFontSize;
        ((RectTransform)title.transform.parent).sizeDelta =
            browsing ? new Vector2(570, archiveTitleSize.y) : archiveTitleSize;
        toggleArrow.localRotation = Quaternion.Euler(0, 0, browsing ? 90 : -90);
        if (!browsing && isActiveAndEnabled && EventSystem.current != null
            && EventSystem.current.currentSelectedGameObject is GameObject selected
            && selected.transform.IsChildOf(browser))
            toggle.Select();

        browser.gameObject.SetActive(browsing);
        if (browsing)
        {
            region = 0;
            search.SetTextWithoutNotify(string.Empty);
            RefreshResults();
        }
    }

    private void RefreshResults()
    {
        for (int i = 0; i < tabs.Length; i++)
            tabs[i].color = i == region ? Selected : Brown;

        int visibleCount = 0;
        string query = search.text.Trim();
        for (int i = 0; i < entries.Length; i++)
        {
            Entry entry = entries[i];
            Image row = rows[i];
            bool visible = (region == 0 || Array.IndexOf(entry.regions, Regions[region]) >= 0)
                && entry.nameLabel.text.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
            row.gameObject.SetActive(visible);
            if (!visible)
                continue;

            row.color = entry.page.activeSelf ? Selected : Brown;
            row.rectTransform.anchoredPosition = new Vector2(0, -33 - visibleCount * 70);
            visibleCount++;
        }

        list.StopMovement();
        list.content.sizeDelta = new Vector2(900, visibleCount * 70);
        list.content.anchoredPosition = Vector2.zero;
        emptyLabel.gameObject.SetActive(visibleCount == 0);
    }

    private static RectTransform AddRect(string name, RectTransform parent, Rect bounds)
    {
        RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.gameObject.layer = parent.gameObject.layer;
        rect.sizeDelta = bounds.size;
        rect.anchoredPosition = bounds.center;
        return rect;
    }

    private Image AddBackground(RectTransform rect, Color color)
    {
        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = buttonSprite;
        image.type = Image.Type.Sliced;
        image.color = color;
        return image;
    }

    private Button AddButton(string name, RectTransform parent, Rect bounds, Color color)
    {
        RectTransform rect = AddRect(name, parent, bounds);
        Image image = AddBackground(rect, color);
        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.normalColor = new Color32(227, 216, 199, 255);
        colors.highlightedColor = Color.white;
        colors.selectedColor = Color.white;
        button.colors = colors;
        return button;
    }

    private TMP_Text AddLabel(string name, RectTransform parent, Rect bounds, string value, int size,
        Color color, TextAlignmentOptions alignment = TextAlignmentOptions.MidlineLeft)
    {
        TextMeshProUGUI label = AddRect(name, parent, bounds).gameObject.AddComponent<TextMeshProUGUI>();
        label.font = title.font;
        label.text = value;
        label.fontSize = size;
        label.alignment = alignment;
        label.color = color;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.raycastTarget = false;
        return label;
    }
}

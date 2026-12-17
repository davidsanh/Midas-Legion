using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(SelectionManager), typeof(Canvas))]
public sealed class UnitSelectionPanel : MonoBehaviour
{
    [SerializeField] private TMP_FontAsset titleFont;
    [SerializeField] private Sprite panelSprite;
    [SerializeField] private Sprite nameplateSprite;
    [SerializeField] private Sprite portraitFrame;
    [SerializeField] private Sprite abilityFrame;
    [SerializeField] private Sprite orderButtonSprite;
    [SerializeField] private Sprite meterFrameSprite;
    [SerializeField] private Sprite meterFillSprite;
    [SerializeField] private Sprite boneguardPortrait;
    [SerializeField] private Sprite unitEmblem;
    [SerializeField] private Sprite attackIcon;
    [SerializeField] private Sprite armorIcon;
    [SerializeField] private Sprite attackSpeedIcon;
    [SerializeField] private Sprite moveSpeedIcon;

    private const float PanelWidth = 790f;
    private const float PanelHeight = 166f;
    private const int RosterGap = 6;
    private const int RosterPadding = 5;
    private const int RosterIconSize = 28;
    private const int RosterIconSpacing = 4;
    private const int RosterRows = 4;
    private const int MeterFillWidth = 178;
    private const int StatusIconSize = 28;
    private const int StatusIconSpacing = 5;
    private const int StatusIconStride = StatusIconSize + StatusIconSpacing;
    private const int StatusIconsPerRow = ((int)PanelWidth + StatusIconSpacing) / StatusIconStride;
    private const int TooltipWidth = 218;
    private const int TooltipHeight = 92;
    private static readonly Color Gold = new Color32(223, 187, 116, 255);
    private static readonly Color Ink = new Color32(22, 19, 18, 255);
    private static readonly Color Ivory = new Color32(243, 232, 209, 255);
    private static readonly Color Muted = new Color32(177, 164, 142, 255);
    private static readonly Color Trim = new Color32(119, 91, 50, 255);
    private static readonly Color ButtonSurface = new Color32(67, 53, 39, 255);
    private static readonly Color TargetingSurface = new Color32(133, 91, 42, 255);

    private readonly Button[] orderButtons = new Button[5];
    private readonly Button[] abilityButtons = new Button[3];
    private readonly Image[] abilityIcons = new Image[3];
    private readonly TextMeshProUGUI[] abilityNames = new TextMeshProUGUI[3];
    private UnitCommandAbility[] abilities = System.Array.Empty<UnitCommandAbility>();
    private SelectionManager selection;
    private UnitCommands commands;
    private RectTransform panel;
    private RectTransform details;
    private RectTransform roster;
    private readonly List<UnitMovement> rosterUnits = new();
    private readonly List<UnitMovement> nextRosterUnits = new();
    private readonly List<Button> rosterButtons = new();
    private readonly List<Image> rosterIcons = new();
    private readonly List<RectTransform> rosterHealthFills = new();
    private readonly List<UnitStatusIcon> statusIcons = new();
    private readonly List<TextMeshProUGUI> statusSymbols = new();
    private RectTransform statusStrip;
    private RectTransform statusTooltip;
    private TextMeshProUGUI statusTitle;
    private TextMeshProUGUI statusDescription;
    private TextMeshProUGUI statusDuration;
    private int visibleStatusCount;
    private int displayedStatusTenths = -1;
    private int hoveredStatus = -1;
    private Vector2 statusPointer;
    private Camera statusEventCamera;
    private UnitStatusController.ActiveStatus tooltipStatus;
    private bool rosterInteractionEnabled;
    private RectTransform canvasRect;
    private Image portrait;
    private TextMeshProUGUI unitName;
    private TextMeshProUGUI selectionCount;
    private TextMeshProUGUI attack;
    private TextMeshProUGUI defense;
    private TextMeshProUGUI attackSpeed;
    private TextMeshProUGUI moveSpeed;
    private TextMeshProUGUI abilityStatus;
    private TextMeshProUGUI orderStatus;
    private Meter health;
    private Meter mana;
    private UnitBehavior displayedUnit;

    private void Start()
    {
        selection = GetComponent<SelectionManager>();
        commands = GetComponent<UnitCommands>();
        canvasRect = GetComponent<RectTransform>();
        BuildPanel();
    }

    private void OnEnable()
    {
        if (panel != null)
            panel.gameObject.SetActive(true);
    }

    private void OnDisable()
    {
        if (panel != null)
            panel.gameObject.SetActive(false);
        HideStatusTooltip();
    }

    private void LateUpdate()
    {
        UpdateRoster();
        float width = PanelWidth + (roster.gameObject.activeSelf ? 2 * (roster.rect.width + RosterGap) : 0);
        float widthScale = Mathf.Max(0f, canvasRect.rect.width - 24f) / width;
        panel.localScale = Vector3.one * Mathf.Min(1.15f, Mathf.Min(widthScale, canvasRect.rect.height / 550f));

        UnitBehavior unit = selection.SelectedUnit;
        if (displayedUnit != unit)
            HideStatusTooltip();
        UpdateStatuses(unit != null ? unit.Statuses : null);
        if (unit == null)
        {
            if (details.gameObject.activeSelf)
                details.gameObject.SetActive(false);
            portrait.enabled = false;
            displayedUnit = null;
            return;
        }

        if (displayedUnit != unit)
            SetUnit(unit);

        if (!details.gameObject.activeSelf)
            details.gameObject.SetActive(true);
        int count = rosterUnits.Count;
        SetText(selectionCount, count > 1 ? $"{count} selected" : string.Empty);
        health.Set(unit.currentHealth, unit.maximumHealth);
        mana.Set(unit.currentMana, unit.maximumMana);
        UpdateStats(unit);
        UpdateButtons(unit);
    }

    private void SetUnit(UnitBehavior unit)
    {
        displayedUnit = unit;
        UnitType type = unit.GetUnitType();
        unitName.text = type switch
        {
            UnitType.KingMidas => "King Midas",
            UnitType.EnemyGuard => "Enemy Guard",
            _ => type.ToString()
        };
        bool hasPortrait = type == UnitType.Boneguard && boneguardPortrait != null;
        portrait.sprite = hasPortrait ? boneguardPortrait : unitEmblem;
        portrait.color = hasPortrait ? Color.white : Gold;
        portrait.enabled = portrait.sprite != null;
        portrait.rectTransform.sizeDelta = hasPortrait ? new Vector2(116f, 108f) : new Vector2(76f, 76f);
        portrait.rectTransform.anchoredPosition = hasPortrait ? new Vector2(14f, -17f) : new Vector2(34f, -33f);

        abilities = unit.GetComponentsInChildren<UnitCommandAbility>();
        for (int index = 0; index < abilityButtons.Length; index++)
        {
            UnitCommandAbility ability = GetAbility(index);
            abilityNames[index].text = ability != null ? ability.DisplayName : string.Empty;
            abilityIcons[index].sprite = ability != null ? ability.Icon : null;
            abilityIcons[index].enabled = abilityIcons[index].sprite != null;
        }
    }

    private void UpdateStats(UnitBehavior unit)
    {
        if (unit is UnitCombat combat)
        {
            float multiplier = unit.Statuses != null ? unit.Statuses.DamageMultiplier : 1f;
            int min = Mathf.Max(0, Mathf.RoundToInt(combat.attackMin * multiplier));
            int max = Mathf.Max(0, Mathf.RoundToInt(combat.attackMax * multiplier));
            SetText(attack, min == max ? $"{min}" : $"{min}–{max}");
            SetText(defense, $"{combat.defense:0.#}%");
            SetText(attackSpeed, $"{combat.attackSpeed:0.##}/s");
        }
        else
        {
            SetText(attack, "—");
            SetText(defense, "—");
            SetText(attackSpeed, "—");
        }
        SetText(moveSpeed, $"{unit.EffectiveMovementSpeed:0.##}");
    }

    private void UpdateButtons(UnitBehavior unit)
    {
        bool inBattle = GameStateManager.Instance != null &&
            GameStateManager.Instance.CurrentState == GameState.Battle;
        bool canOrder = selection.SelectionEnabled && commands != null && commands.CanCommandSelection;
        foreach (Button button in orderButtons)
            button.interactable = canOrder;

        UnitTargetCommand pending = canOrder ? commands.PendingCommand : UnitTargetCommand.None;
        for (int index = 0; index < 3; index++)
            orderButtons[index].image.color = (int)pending == index + 1 ? TargetingSurface : ButtonSurface;

        SetText(orderStatus, pending switch
        {
            UnitTargetCommand.Move => "Click a destination · Esc cancels",
            UnitTargetCommand.Attack => "Click an enemy · Esc cancels",
            UnitTargetCommand.AttackMove => "Click a destination · Esc cancels",
            _ when canOrder => string.Empty,
            _ when !inBattle => "Orders available in battle",
            _ => "No controllable units"
        });

        bool canUseAbilities = selection.SelectionEnabled && inBattle && unit.Faction == Faction.Player &&
            unit.CurrentState != UnitState.Awakening && unit.CurrentState != UnitState.Pregame &&
            !unit.IsActionLocked;
        for (int index = 0; index < abilityButtons.Length; index++)
        {
            UnitCommandAbility ability = GetAbility(index);
            abilityButtons[index].interactable = canUseAbilities && ability != null && ability.isActiveAndEnabled;
        }
        SetText(abilityStatus, abilities.Length == 0 ? "No active abilities" : string.Empty);
    }

    private UnitCommandAbility GetAbility(int index) => index < abilities.Length ? abilities[index] : null;

    private void BuildPanel()
    {
        panel = CreateRect("Unit Selection Panel", canvasRect, 0, 0, PanelWidth, PanelHeight);
        panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0f);
        panel.pivot = new Vector2(0.5f, 0f);
        panel.anchoredPosition = new Vector2(0f, 12f);
        Image background = AddImage(panel, panelSprite != null ? Color.white : Ink, true);
        background.sprite = panelSprite;
        if (panelSprite != null && panelSprite.border != Vector4.zero)
        {
            background.type = Image.Type.Sliced;
            background.pixelsPerUnitMultiplier = 8f;
        }

        Image frame = Surface("Portrait frame", panel, 8, 9, 144, 142, Color.white);
        frame.sprite = portraitFrame;
        if (portraitFrame == null)
            frame.color = Trim;
        portrait = Surface("Unit portrait", frame.rectTransform, 14, 17, 116, 108, Color.white);
        portrait.preserveAspect = true;
        portrait.enabled = false;

        if (nameplateSprite != null)
            Surface("Nameplate", panel, 158, 9, 206, 31, Color.white).sprite = nameplateSprite;
        details = CreateRect("Unit Details", panel, 0, 0, PanelWidth, PanelHeight);
        unitName = Label("Unit name", details, 171, 9, 180, 31, 21, Gold, true);
        unitName.alignment = TextAlignmentOptions.Center;
        selectionCount = Label("Selection count", details, 164, 38, 195, 15, 11, Muted);
        health = CreateMeter("Health", 163, 56, new Color32(53, 113, 70, 255));
        mana = CreateMeter("Mana", 163, 77, new Color32(54, 93, 149, 255));
        attack = Stat("Damage", attackIcon, 164, 103, 229);
        defense = Stat("Defense", armorIcon, 268, 103, 331);
        attackSpeed = Stat("Atk speed", attackSpeedIcon, 164, 129, 229);
        moveSpeed = Stat("Move", moveSpeedIcon, 268, 129, 331);

        Label("Abilities", details, 386, 13, 150, 24, 15, Gold, true);
        for (int index = 0; index < abilityButtons.Length; index++)
        {
            int slot = index;
            int x = 386 + index * 52;
            Button button = CreateButton("Ability " + (index + 1), x, 46, 46, 46, abilityFrame,
                () =>
                {
                    UnitCommandAbility ability = GetAbility(slot);
                    if (abilityButtons[slot].interactable && ability != null)
                        ability.Use();
                });
            abilityButtons[index] = button;
            abilityIcons[index] = Surface("Ability icon", button.transform, 5, 5, 36, 36, Color.white);
            abilityIcons[index].preserveAspect = true;
            abilityNames[index] = Label("Ability name", details, x - 2, 96, 50, 30, 10, Ivory);
            abilityNames[index].alignment = TextAlignmentOptions.Top;
            abilityNames[index].textWrappingMode = TextWrappingModes.Normal;
        }
        abilityStatus = Label("Ability status", details, 386, 125, 150, 22, 12, Muted);

        Label("Orders", details, 561, 13, 209, 24, 15, Gold, true);
        orderButtons[0] = Order("Move", 561, 46, () => commands.QueueTargetCommand(UnitTargetCommand.Move));
        orderButtons[1] = Order("Attack", 634, 46, () => commands.QueueTargetCommand(UnitTargetCommand.Attack));
        orderButtons[2] = Order("Attack Move", 707, 46, () => commands.QueueTargetCommand(UnitTargetCommand.AttackMove));
        orderButtons[3] = Order("Hold", 561, 85, () => commands.HoldPosition());
        orderButtons[4] = Order("Stop", 634, 85, () => commands.Stop());
        orderStatus = Label("Order status", details, 561, 125, 218, 22, 12, Muted);
        details.gameObject.SetActive(false);
        BuildRoster();
        BuildStatusStrip();
    }

    private void BuildStatusStrip()
    {
        statusStrip = CreateRect("Buffs and Debuffs", panel, 0, -StatusIconSize - 6,
            PanelWidth, StatusIconSize);
        Image backing = Surface("Status Tooltip", canvasRect, 0, 0, TooltipWidth, TooltipHeight, Ink);
        statusTooltip = backing.rectTransform;
        var outline = backing.gameObject.AddComponent<Outline>();
        outline.effectColor = Trim;
        outline.effectDistance = Vector2.one;
        statusTitle = Label("Status Name", statusTooltip, 10, 6, TooltipWidth - 20, 22, 15, Gold, true);
        statusDescription = Label("Status Effects", statusTooltip, 10, 30,
            TooltipWidth - 20, 36, 12, Ivory);
        statusDescription.alignment = TextAlignmentOptions.TopLeft;
        statusDescription.textWrappingMode = TextWrappingModes.Normal;
        statusDuration = Label("Time Remaining", statusTooltip, 10, 69,
            TooltipWidth - 20, 17, 11, Muted);
        statusTooltip.gameObject.SetActive(false);
    }

    private void UpdateStatuses(UnitStatusController controller)
    {
        var statuses = controller != null ? controller.ActiveStatuses : null;
        int count = statuses?.Count ?? 0;
        for (int i = 0; i < count; i++)
        {
            if (i == statusIcons.Count)
                AddStatusIcon(i);
            if (visibleStatusCount != count)
            {
                int row = i / StatusIconsPerRow;
                int rowCount = Mathf.Min(StatusIconsPerRow, count - row * StatusIconsPerRow);
                float rowWidth = rowCount * StatusIconStride - StatusIconSpacing;
                statusIcons[i].rectTransform.anchoredPosition = new Vector2(
                    (PanelWidth - rowWidth) * .5f + i % StatusIconsPerRow * StatusIconStride,
                    row * StatusIconStride);
            }
            var status = statuses[i];
            bool isDebuff = status.SpeedMultiplier < 1f || status.DamageMultiplier < 1f;
            bool isVoid = status.Id == UnitStatusController.VoidEmpowerment;
            statusIcons[i].color = isVoid ? new Color32(38, 140, 255, 255) :
                isDebuff ? new Color32(151, 42, 49, 255) : new Color32(44, 116, 68, 255);
            SetText(statusSymbols[i], isVoid ? string.Empty : isDebuff ? "−" : "+");
            if (!statusIcons[i].gameObject.activeSelf)
                statusIcons[i].gameObject.SetActive(true);
        }
        for (int i = count; i < statusIcons.Count; i++)
        {
            if (statusIcons[i].gameObject.activeSelf)
                statusIcons[i].gameObject.SetActive(false);
        }
        visibleStatusCount = count;

        if (hoveredStatus < 0 || hoveredStatus >= count)
        {
            HideStatusTooltip();
            return;
        }

        var hovered = statuses[hoveredStatus];
        if (!statusTooltip.gameObject.activeSelf || tooltipStatus.Id != hovered.Id ||
            tooltipStatus.SpeedMultiplier != hovered.SpeedMultiplier ||
            tooltipStatus.DamageMultiplier != hovered.DamageMultiplier)
        {
            tooltipStatus = hovered;
            statusTitle.text = CultureInfo.InvariantCulture.TextInfo.ToTitleCase(hovered.Id.Replace('-', ' ').Replace('_', ' '));
            string speed = FormatModifier("movement speed", hovered.SpeedMultiplier);
            string damage = FormatModifier("damage", hovered.DamageMultiplier);
            statusDescription.text = speed.Length == 0
                ? (damage.Length == 0 ? "No stat changes." : damage)
                : damage.Length == 0 ? speed : speed + "\n" + damage;
            statusTooltip.SetAsLastSibling();
            statusTooltip.gameObject.SetActive(true);
        }

        int remainingTenths = Mathf.CeilToInt(hovered.RemainingSeconds * 10f);
        if (displayedStatusTenths != remainingTenths)
        {
            displayedStatusTenths = remainingTenths;
            statusDuration.text = $"{remainingTenths / 10f:0.0}s remaining";
        }

        Vector2 pointer = Mouse.current != null ? Mouse.current.position.ReadValue() : statusPointer;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                canvasRect, pointer, statusEventCamera, out Vector2 position))
        {
            Rect rect = canvasRect.rect;
            float x = position.x + 14f;
            if (x + TooltipWidth > rect.xMax)
                x = position.x - TooltipWidth - 14f;
            float y = position.y + TooltipHeight + 12f;
            statusTooltip.anchoredPosition = new Vector2(
                Mathf.Clamp(x - rect.xMin, 0f, Mathf.Max(0f, rect.width - TooltipWidth)),
                Mathf.Clamp(y - rect.yMax, Mathf.Min(0f, TooltipHeight - rect.height), 0f));
        }
    }

    private void AddStatusIcon(int index)
    {
        RectTransform rect = CreateRect("Status Icon", statusStrip, 0, 0, StatusIconSize, StatusIconSize);
        rect.gameObject.AddComponent<CanvasRenderer>();
        var icon = rect.gameObject.AddComponent<UnitStatusIcon>();
        icon.raycastTarget = true;
        statusIcons.Add(icon);
        TextMeshProUGUI symbol = Label(string.Empty, rect, 0, 0, StatusIconSize, StatusIconSize, 17, Ivory, true);
        symbol.alignment = TextAlignmentOptions.Center;
        statusSymbols.Add(symbol);

        var trigger = rect.gameObject.AddComponent<EventTrigger>();
        var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        enter.callback.AddListener(data =>
        {
            var pointer = (PointerEventData)data;
            hoveredStatus = index;
            statusPointer = pointer.position;
            statusEventCamera = pointer.enterEventCamera;
        });
        trigger.triggers.Add(enter);
        var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
        exit.callback.AddListener(_ =>
        {
            if (hoveredStatus == index)
                HideStatusTooltip();
        });
        trigger.triggers.Add(exit);
    }

    private void HideStatusTooltip()
    {
        hoveredStatus = -1;
        if (statusTooltip != null && statusTooltip.gameObject.activeSelf)
            statusTooltip.gameObject.SetActive(false);
    }

    private static string FormatModifier(string stat, float multiplier) =>
        multiplier == 1f ? string.Empty : $"{(multiplier - 1f) * 100f:+0.#;-0.#;0}% {stat}";

    private void BuildRoster()
    {
        Image background = Surface("Selected Skeletons", panel, 0, 9,
            RosterIconSize + 2 * RosterPadding, 142, panelSprite != null ? Color.white : Ink, true);
        background.sprite = panelSprite;
        if (panelSprite != null && panelSprite.border != Vector4.zero)
        {
            background.type = Image.Type.Sliced;
            background.pixelsPerUnitMultiplier = 8f;
        }

        roster = background.rectTransform;
        roster.pivot = new Vector2(1f, 1f);
        roster.anchoredPosition = new Vector2(-RosterGap, -9f);
        roster.gameObject.SetActive(false);
    }

    private void UpdateRoster()
    {
        nextRosterUnits.Clear();
        foreach (UnitMovement unit in selection.SelectedSkeletons)
        {
            if (SelectionManager.IsSelectableSkeleton(unit))
                nextRosterUnits.Add(unit);
        }

        bool changed = nextRosterUnits.Count != rosterUnits.Count;
        for (int i = 0; !changed && i < rosterUnits.Count; i++)
            changed = nextRosterUnits[i] != rosterUnits[i];

        if (changed)
        {
            rosterUnits.Clear();
            rosterUnits.AddRange(nextRosterUnits);
            bool showRoster = rosterUnits.Count > 1;
            roster.gameObject.SetActive(showRoster);
            if (showRoster)
            {
                int columns = (rosterUnits.Count + RosterRows - 1) / RosterRows;
                int width = 2 * RosterPadding + columns * RosterIconSize + (columns - 1) * RosterIconSpacing;
                roster.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
                for (int i = 0; i < rosterUnits.Count; i++)
                {
                    if (i == rosterButtons.Count)
                        AddRosterButton(i);

                    bool hasPortrait = rosterUnits[i].GetUnitType() == UnitType.Boneguard && boneguardPortrait != null;
                    rosterIcons[i].sprite = hasPortrait ? boneguardPortrait : unitEmblem;
                    rosterIcons[i].color = hasPortrait ? Color.white : Gold;
                    rosterIcons[i].enabled = rosterIcons[i].sprite != null;
                    rosterButtons[i].gameObject.SetActive(true);
                }
                for (int i = rosterUnits.Count; i < rosterButtons.Count; i++)
                    rosterButtons[i].gameObject.SetActive(false);
            }
        }

        if (roster.gameObject.activeSelf && (changed || rosterInteractionEnabled != selection.SelectionEnabled))
        {
            rosterInteractionEnabled = selection.SelectionEnabled;
            for (int i = 0; i < rosterUnits.Count; i++)
                rosterButtons[i].interactable = rosterInteractionEnabled;
        }

        if (!roster.gameObject.activeSelf)
            return;

        for (int i = 0; i < rosterUnits.Count; i++)
        {
            UnitMovement unit = rosterUnits[i];
            float fraction = unit.maximumHealth > 0
                ? Mathf.Clamp01((float)unit.currentHealth / unit.maximumHealth)
                : 0f;
            RectTransform fill = rosterHealthFills[i];
            if (fill.anchorMax.x != fraction)
                fill.anchorMax = new Vector2(fraction, 1f);
        }
    }

    private void AddRosterButton(int index)
    {
        Image backing = Surface("Select Skeleton", roster, 0, 0, RosterIconSize, RosterIconSize,
            abilityFrame != null ? Color.white : ButtonSurface, true);
        backing.sprite = abilityFrame;
        RectTransform rect = backing.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
        const int stride = RosterIconSize + RosterIconSpacing;
        rect.anchoredPosition = new Vector2(-RosterPadding - index / RosterRows * stride,
            -RosterPadding - index % RosterRows * stride);
        var button = backing.gameObject.AddComponent<Button>();
        button.targetGraphic = backing;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(() =>
        {
            if (index < rosterUnits.Count)
                selection.SelectSkeletonFromGroup(rosterUnits[index]);
        });
        Image icon = Surface("Portrait", backing.transform, 2, 2, RosterIconSize - 4, RosterIconSize - 4, Color.white);
        icon.preserveAspect = true;
        Image healthTrack = Surface("Health bar", backing.transform, 2, RosterIconSize - 6,
            RosterIconSize - 4, 4, Ink);
        RectTransform fill = Surface("Health fill", healthTrack.transform, 0, 0, 0, 0,
            new Color32(96, 197, 111, 255)).rectTransform;
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = Vector2.one;
        fill.offsetMin = fill.offsetMax = Vector2.zero;
        rosterButtons.Add(button);
        rosterIcons.Add(icon);
        rosterHealthFills.Add(fill);
    }

    private Button Order(string caption, int x, int y, UnityAction action)
    {
        Button button = CreateButton(caption, x, y, 68, 33, orderButtonSprite, action);
        TextMeshProUGUI label = Label(caption, button.transform, 2, 0, 64, 33, 11,
            orderButtonSprite != null ? Ink : Ivory);
        label.alignment = TextAlignmentOptions.Center;
        return button;
    }

    private Button CreateButton(string name, int x, int y, int width, int height, Sprite sprite,
        UnityAction action)
    {
        Image background = Surface(name, details, x, y, width, height,
            sprite != null ? Color.white : ButtonSurface, true);
        background.sprite = sprite;
        if (sprite == null)
        {
            var outline = background.gameObject.AddComponent<Outline>();
            outline.effectColor = Trim;
            outline.effectDistance = new Vector2(1f, 1f);
        }
        Button button = background.gameObject.AddComponent<Button>();
        button.targetGraphic = background;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        ColorBlock colors = button.colors;
        colors.highlightedColor = new Color32(255, 230, 176, 255);
        colors.pressedColor = new Color32(184, 155, 123, 255);
        colors.disabledColor = new Color32(122, 114, 104, 175);
        button.colors = colors;
        button.onClick.AddListener(action);
        return button;
    }

    private TextMeshProUGUI Stat(string name, Sprite icon, int x, int y, int valueX)
    {
        Image symbol = Surface(name + " icon", details, x, y + 4, 15, 15, Gold);
        symbol.sprite = icon;
        symbol.enabled = icon != null;
        symbol.preserveAspect = true;
        Label(name, details, x + 18, y, valueX - x - 18, 23, 11, Muted);
        return Label("Value", details, valueX, y, 43, 23, 12, Ivory);
    }

    private Meter CreateMeter(string name, int x, int y, Color color)
    {
        RectTransform track = CreateRect(name + " meter", details, x, y, 200, 17);
        Surface("Meter backing", track, 11, 3, MeterFillWidth, 11, Ink);
        Image fill = Surface(name + " fill", track, 11, 3, MeterFillWidth, 11, color);
        fill.sprite = meterFillSprite;
        if (meterFillSprite != null)
        {
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
        }
        if (meterFrameSprite != null)
            Surface("Meter frame", track, 0, 0, 200, 17, Color.white).sprite = meterFrameSprite;
        TextMeshProUGUI label = Label("Value", track, 0, 0, 200, 17, 11, Ivory);
        label.alignment = TextAlignmentOptions.Center;
        return new Meter(track.gameObject, fill, label, name);
    }

    private TextMeshProUGUI Label(string text, Transform parent, int x, int y, int width, int height,
        int size, Color color, bool title = false)
    {
        RectTransform rect = CreateRect(text, parent, x, y, width, height);
        var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        if (title && titleFont != null)
            label.font = titleFont;
        label.text = text;
        label.fontSize = size;
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Ellipsis;
        label.color = color;
        label.raycastTarget = false;
        return label;
    }

    private static Image Surface(string name, Transform parent, int x, int y, int width, int height,
        Color color, bool raycast = false)
    {
        return AddImage(CreateRect(name, parent, x, y, width, height), color, raycast);
    }

    private static Image AddImage(RectTransform rect, Color color, bool raycast)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = raycast;
        return image;
    }

    private static RectTransform CreateRect(string name, Transform parent, int x, int y, float width,
        float height)
    {
        var element = new GameObject(name, typeof(RectTransform));
        element.layer = parent.gameObject.layer;
        var rect = (RectTransform)element.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
        return rect;
    }

    private static void SetText(TextMeshProUGUI label, string text)
    {
        if (label.text != text)
            label.text = text;
    }

    private sealed class Meter
    {
        private readonly GameObject track;
        private readonly Image fill;
        private readonly TextMeshProUGUI label;
        private readonly string name;
        private int previousValue = int.MinValue;
        private int previousMaximum = int.MinValue;

        public Meter(GameObject track, Image fill, TextMeshProUGUI label, string name)
        {
            this.track = track;
            this.fill = fill;
            this.label = label;
            this.name = name;
        }

        public void Set(int value, int maximum)
        {
            if (value == previousValue && maximum == previousMaximum)
                return;
            previousValue = value;
            previousMaximum = maximum;
            track.SetActive(maximum > 0);
            if (maximum <= 0)
                return;
            float fraction = Mathf.Clamp01((float)value / maximum);
            if (fill.sprite != null)
                fill.fillAmount = fraction;
            else
                fill.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, MeterFillWidth * fraction);
            label.text = $"{name}  {Mathf.Max(0, value)} / {maximum}";
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class SelectionManager : MonoBehaviour
{
    public static SelectionManager Instance { get; private set; }

    [Header("Drag Settings")]
    [SerializeField] private float dragDelay = 0.25f;
    [SerializeField] private float dragDistance = 10f;
    [SerializeField] private LayerMask groundLayer;

    [Header("Box Selection")]
    [SerializeField] private Color boxFillColor = new Color(0.2f, 0.8f, 1f, 0.15f);
    [SerializeField] private Color boxBorderColor = new Color(0.2f, 0.8f, 1f, 1f);

    private GameInput input;
    private Selectable currentHovered;
    private readonly List<Selectable> selected = new List<Selectable>();
    private readonly List<UnitMovement> selectedSkeletons = new List<UnitMovement>();
    private readonly List<UnitMovement>[] controlGroups = new List<UnitMovement>[9];
    private static readonly Key[] controlGroupKeys =
    {
        Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5,
        Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9
    };
    public IReadOnlyList<UnitMovement> SelectedSkeletons => selectedSkeletons;
    public int SelectedSkeletonCount
    {
        get
        {
            int count = 0;
            foreach (UnitMovement unit in selectedSkeletons)
                if (IsSelectableSkeleton(unit))
                    count++;
            return count;
        }
    }

    public UnitBehavior SelectedUnit
    {
        get
        {
            UnitMovement skeleton = SelectedSkeleton;
            if (skeleton != null)
                return skeleton;

            foreach (Selectable selectable in selected)
                if (selectable is UnitBehavior unit && unit != null &&
                    unit.isActiveAndEnabled && !unit.IsPlacementGhost &&
                    unit.CurrentState != UnitState.Dead)
                    return unit;
            return null;
        }
    }

    public UnitMovement SelectedSkeleton
    {
        get
        {
            foreach (UnitMovement unit in selectedSkeletons)
                if (IsSelectableSkeleton(unit))
                    return unit;
            return null;
        }
    }
    public bool SelectionEnabled { get; private set; } = true;

    private Vector2 clickStartPosition;
    private float dragTimer;
    private bool waitingForDrag;
    private bool isDragging;
    private Selectable pendingSingleSelection;
    private UnitMovement draggedSkeleton;
    private readonly List<UnitMovement> dragGroup = new List<UnitMovement>();
    private readonly List<Vector3> dragOffsets = new List<Vector3>();
    private readonly List<Quaternion> dragRotations = new List<Quaternion>();
    private readonly List<Vector3> dragDestinations = new List<Vector3>();
    private bool waitingForBox;
    private bool isBoxSelecting;
    private bool additiveSelection;
    private readonly HashSet<UnitMovement> boxPreview = new HashSet<UnitMovement>();
    private readonly HashSet<UnitMovement> boxCandidates = new HashSet<UnitMovement>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        input = new GameInput();
        if (GetComponent<UnitCommands>() == null)
            gameObject.AddComponent<UnitCommands>();
    }

    private void OnEnable()
    {
        input.RTS.Enable();
        input.RTS.Click.started += StartClick;
        input.RTS.Click.canceled += EndClick;
    }

    private void OnDisable()
    {
        ResetDrag();
        input.RTS.Click.started -= StartClick;
        input.RTS.Click.canceled -= EndClick;
        input.RTS.Disable();
    }

    private void Update()
    {
        if (!SelectionEnabled)
            return;
        if (HandleControlGroupInput())
            return;
        HandleHover();
        Vector2 pointer = input.RTS.Point.ReadValue<Vector2>();
        if (waitingForBox && Vector2.Distance(clickStartPosition, pointer) >= dragDistance)
        {
            waitingForBox = false;
            isBoxSelecting = true;
            ClearHover();
        }
        if (isBoxSelecting)
            UpdateBoxPreview();

        bool preparation = GameStateManager.Instance != null &&
            GameStateManager.Instance.CurrentState == GameState.Preparation;
        if (!preparation)
        {
            waitingForDrag = false;
            isDragging = false;
            draggedSkeleton = null;
        }
        if (waitingForDrag)
        {
            dragTimer += Time.deltaTime;
            if (dragTimer >= dragDelay &&
                Vector2.Distance(clickStartPosition, pointer) >= dragDistance)
            {
                waitingForDrag = false;
                isDragging = true;
            }
        }
        if (isDragging)
            HandleSkeletonDrag();
    }

    private bool HandleControlGroupInput()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return false;

        // Number shortcuts must not interfere with entering text in UI fields.
        GameObject focused = EventSystem.current != null
            ? EventSystem.current.currentSelectedGameObject : null;
        if (focused != null &&
            (focused.GetComponentInParent<TMPro.TMP_InputField>() != null ||
             focused.GetComponentInParent<UnityEngine.UI.InputField>() != null))
            return false;

        bool saving = keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed;
        for (int i = 0; i < controlGroupKeys.Length; i++)
        {
            if (!keyboard[controlGroupKeys[i]].wasPressedThisFrame)
                continue;

            if (saving)
                SaveControlGroup(i + 1);
            else
                SelectControlGroup(i + 1);
            return true;
        }
        return false;
    }

    // Group numbers match the keyboard: 1 through 9.
    public void SaveControlGroup(int groupNumber)
    {
        if (!SelectionEnabled || groupNumber < 1 || groupNumber > controlGroups.Length)
            return;

        List<UnitMovement> group = null;
        foreach (UnitMovement unit in selectedSkeletons)
        {
            if (!IsSelectableSkeleton(unit))
                continue;
            if (group == null)
                group = new List<UnitMovement>();
            group.Add(unit);
        }
        // An empty selection leaves an existing group intact.
        if (group != null)
            controlGroups[groupNumber - 1] = group;
    }

    public void SelectControlGroup(int groupNumber)
    {
        if (!SelectionEnabled || groupNumber < 1 || groupNumber > controlGroups.Length)
            return;

        List<UnitMovement> group = controlGroups[groupNumber - 1];
        if (group == null)
            return;

        group.RemoveAll(unit => !IsSelectableSkeleton(unit));
        if (group.Count == 0)
            return;

        ResetDrag();
        ClearHover();
        Deselect();
        foreach (UnitMovement unit in group)
            AddSelection(unit);
    }

    public void DisableSelection()
    {
        SelectionEnabled = false;
        ResetDrag();
        ClearHover();
    }

    public void EnableSelection() => SelectionEnabled = true;

    private void HandleHover()
    {
        if (isBoxSelecting)
            return;
        Selectable hovered = IsPointerOverUI() ? null : GetSelectableUnderMouse();
        if (hovered == currentHovered)
            return;
        ClearHover();
        currentHovered = hovered;
        if (currentHovered != null && !selected.Contains(currentHovered))
            currentHovered.OnHoverEnter();
    }

    private void ClearHover()
    {
        if (currentHovered != null)
            currentHovered.OnHoverExit();
        currentHovered = null;
    }

    private void StartClick(InputAction.CallbackContext context)
    {
        if (!SelectionEnabled || IsPointerOverUI())
            return;
        UnitCommands commands = GetComponent<UnitCommands>();
        if (commands != null && commands.PendingCommand != UnitTargetCommand.None)
            return;
        ResetDrag();
        Keyboard keyboard = Keyboard.current;
        additiveSelection = keyboard != null &&
            (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed);
        clickStartPosition = input.RTS.Point.ReadValue<Vector2>();
        Selectable selectable = GetSelectableUnderMouse();
        if (selectable != null)
        {
            if (additiveSelection)
                AddSelection(selectable);
            else if (!selected.Contains(selectable))
                Select(selectable);
            else if (selected.Count > 1)
                pendingSingleSelection = selectable;
        }

        UnitMovement unit = selectable != null
            ? selectable.GetComponentInParent<UnitMovement>() : null;
        if (IsSelectableSkeleton(unit) && GameStateManager.Instance != null &&
            GameStateManager.Instance.CurrentState == GameState.Preparation)
        {
            draggedSkeleton = unit;
            foreach (UnitMovement member in selectedSkeletons)
            {
                if (!IsSelectableSkeleton(member))
                    continue;
                dragGroup.Add(member);
                dragOffsets.Add(member.transform.position - unit.transform.position);
                dragRotations.Add(member.transform.rotation);
            }
            waitingForDrag = true;
        }
        else
            waitingForBox = true;
    }

    private void EndClick(InputAction.CallbackContext context)
    {
        if (SelectionEnabled)
        {
            bool movedFarEnough = Vector2.Distance(clickStartPosition,
                input.RTS.Point.ReadValue<Vector2>()) >= dragDistance;
            if (isBoxSelecting || (waitingForBox && movedFarEnough))
                SelectInsideBox();
            // Wait until release to distinguish a single click from dragging the formation.
            else if (!isDragging && !movedFarEnough && CanSelect(pendingSingleSelection))
                Select(pendingSingleSelection);
        }
        ResetDrag();
    }

    private void ResetDrag()
    {
        ClearBoxPreview();
        waitingForDrag = false;
        isDragging = false;
        pendingSingleSelection = null;
        draggedSkeleton = null;
        waitingForBox = false;
        isBoxSelecting = false;
        additiveSelection = false;
        dragTimer = 0f;
        dragGroup.Clear();
        dragOffsets.Clear();
        dragRotations.Clear();
        dragDestinations.Clear();
    }

    private void HandleSkeletonDrag()
    {
        if (!IsSelectableSkeleton(draggedSkeleton) || Camera.main == null || dragGroup.Count == 0)
            return;
        Ray ray = Camera.main.ScreenPointToRay(input.RTS.Point.ReadValue<Vector2>());
        if (!Physics.Raycast(ray, out RaycastHit hit, 500f, groundLayer,
                QueryTriggerInteraction.Ignore))
            return;

        // Check the whole destination before moving anyone. Ignore the group's old positions.
        dragDestinations.Clear();
        for (int i = 0; i < dragGroup.Count; i++)
        {
            UnitMovement member = dragGroup[i];
            if (!IsSelectableSkeleton(member))
                return;
            Vector3 desired = hit.point + dragOffsets[i];
            if (!SkeletonPlacementValidation.TryGetPosition(member.gameObject, desired,
                    out Vector3 destination, dragGroup))
                return;
            // Reject NavMesh edge snapping that would compress or distort the formation.
            Vector2 horizontalSnap = new Vector2(destination.x - desired.x, destination.z - desired.z);
            if (horizontalSnap.sqrMagnitude > 0.0001f)
                return;
            dragDestinations.Add(destination);
        }
        for (int i = 0; i < dragGroup.Count; i++)
            dragGroup[i].TeleportFormationMemberDuringPreparation(dragDestinations[i],
                dragRotations[i], dragGroup);
    }
    internal static bool IsSelectableSkeleton(UnitMovement unit)
    {
        if (unit == null || !unit.gameObject.activeInHierarchy || unit.IsPlacementGhost ||
            unit.Faction != Faction.Player || unit.CurrentState == UnitState.Dead)
            return false;
        UnitType type = unit.GetUnitType();
        return type == UnitType.Boneguard || type == UnitType.Gravebow || type == UnitType.Soulweaver;
    }

    private Rect SelectionRect()
    {
        Vector2 end = input.RTS.Point.ReadValue<Vector2>();
        return Rect.MinMaxRect(Mathf.Min(clickStartPosition.x, end.x),
            Mathf.Min(clickStartPosition.y, end.y), Mathf.Max(clickStartPosition.x, end.x),
            Mathf.Max(clickStartPosition.y, end.y));
    }

    private void FindBoxCandidates()
    {
        boxCandidates.Clear();
        Camera camera = Camera.main;
        if (camera != null && UnitManager.Instance != null)
        {
            Rect rect = SelectionRect();
            foreach (UnitBehavior behavior in UnitManager.Instance.AllUnits)
            {
                UnitMovement unit = behavior as UnitMovement;
                if (!IsSelectableSkeleton(unit))
                    continue;
                Vector3 point = camera.WorldToScreenPoint(unit.transform.position);
                if (point.z > 0f && rect.Contains(new Vector2(point.x, point.y)))
                    boxCandidates.Add(unit);
            }
        }

    }

    private void UpdateBoxPreview()
    {
        FindBoxCandidates();
        foreach (UnitMovement unit in boxPreview)
            if (unit != null && !boxCandidates.Contains(unit) && !selected.Contains(unit))
                unit.OnDeselected();
        foreach (UnitMovement unit in boxCandidates)
            if (!boxPreview.Contains(unit) && !selected.Contains(unit))
                unit.OnSelected();

        boxPreview.Clear();
        boxPreview.UnionWith(boxCandidates);
    }

    private void ClearBoxPreview()
    {
        foreach (UnitMovement unit in boxPreview)
            if (unit != null && !selected.Contains(unit))
                unit.OnDeselected();
        boxPreview.Clear();
        boxCandidates.Clear();
    }
    private void SelectInsideBox()
    {
        FindBoxCandidates();
        if (boxCandidates.Count == 0)
            return;

        if (!additiveSelection)
            Deselect();
        foreach (UnitMovement unit in boxCandidates)
            AddSelection(unit);
    }

    private void Select(Selectable selectable)
    {
        Deselect();
        AddSelection(selectable);
    }

    public void SelectSkeletonFromGroup(UnitMovement unit)
    {
        if (!SelectionEnabled || !IsSelectableSkeleton(unit) || !selectedSkeletons.Contains(unit))
            return;

        ResetDrag();
        ClearHover();
        Select(unit);
    }

    private void AddSelection(Selectable selectable)
    {
        if (selectable == null || selected.Contains(selectable))
            return;
        selected.Add(selectable);
        UnitMovement unit = selectable as UnitMovement;
        if (IsSelectableSkeleton(unit))
            selectedSkeletons.Add(unit);
        selectable.OnSelected();
    }

    private void Deselect()
    {
        foreach (Selectable selectable in selected)
            if (selectable != null)
                selectable.OnDeselected();
        selected.Clear();
        selectedSkeletons.Clear();
    }

    private readonly List<RaycastResult> uiRaycastResults = new List<RaycastResult>();

    private bool IsPointerOverUI()
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null)
            return false;

        PointerEventData pointer = new PointerEventData(eventSystem)
        {
            position = input.RTS.Point.ReadValue<Vector2>()
        };
        uiRaycastResults.Clear();
        eventSystem.RaycastAll(pointer, uiRaycastResults);
        foreach (RaycastResult result in uiRaycastResults)
            if (result.module is UnityEngine.UI.GraphicRaycaster)
                return true;
        return false;
    }

    private Selectable GetSelectableUnderMouse()
    {
        if (Camera.main == null)
            return null;
        Ray ray = Camera.main.ScreenPointToRay(input.RTS.Point.ReadValue<Vector2>());
        if (!Physics.Raycast(ray, out RaycastHit hit))
            return null;

        Selectable selectable = hit.collider.GetComponentInParent<Selectable>();
        return CanSelect(selectable) ? selectable : null;
    }

    private static bool CanSelect(Selectable selectable) =>
        selectable != null && selectable.isActiveAndEnabled &&
        (selectable is not UnitBehavior unit || (!unit.IsPlacementGhost && unit.CurrentState != UnitState.Dead));

    private void OnGUI()
    {
        if (!SelectionEnabled || !isBoxSelecting)
            return;
        Rect screen = SelectionRect();
        Rect rect = new Rect(screen.x, Screen.height - screen.yMax, screen.width, screen.height);
        Color previous = GUI.color;
        GUI.color = boxFillColor;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = boxBorderColor;
        GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, 2f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(rect.x, rect.yMax - 2f, rect.width, 2f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(rect.x, rect.y, 2f, rect.height), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(rect.xMax - 2f, rect.y, 2f, rect.height), Texture2D.whiteTexture);
        GUI.color = previous;
    }
}

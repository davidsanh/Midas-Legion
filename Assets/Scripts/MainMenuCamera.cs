using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

public class MainMenuCamera : MonoBehaviour
{
    [Header("Camera Rotation")]
    [SerializeField]
    private Vector3 cameraRotation =
        new Vector3(45f, 45f, 0f);

    [Header("Chapter Focus")]
    [SerializeField, Min(0.1f)] private float chapterDistance = 4f;
    [SerializeField, Min(0.01f)] private float chapterTransitionDuration = 0.65f;
    [SerializeField, Range(0f, 0.05f)] private float completionShake = 0.014f;
    private Vector3 completionOffset;
    [Header("Transitions")]
    [SerializeField, Min(0.01f)] private float switchDuration = 0.55f;
    [SerializeField, Min(0f)] private float switchPullback = 1.2f;
    [SerializeField, Min(0.01f)] private float completionDuration = 0.9f;
    [SerializeField, Min(0.01f)] private float launchDuration = 0.7f;
    [SerializeField, Range(0.2f, 1f)] private float launchDistanceScale = 0.5f;

    private enum View { Map, Chapter, Switch, Completion, Launch, Returning }
    private View view;
    private Vector3 pivot, origin, destination;
    private float distance, startDistance, endDistance;
    private float progress = 1f, duration, startBlend, startPanel, pullback;
    private Quaternion startRotation;
    public bool IsTransitioning => progress < 1f;
    public bool Launching => view == View.Launch;
    public float LaunchBlend => Launching ? Mathf.SmoothStep(0f, 1f, progress) : 0f;
    public float ChapterPanelBlend { get; private set; }
    [Header("Chapter Orbit")]
    [SerializeField, Min(1f)] private float orbitSeconds = 48f;
    [SerializeField] private float orbitYaw = 6f;
    [SerializeField] private float orbitPitch = 2f;
    private float orbitPhase;
    private bool InChapter => view == View.Chapter || view == View.Switch;
    private Camera mapCamera;
    private UIMapObject[] markers;
    private UIMapObject hovered, pressed;
    private Vector2 pressPosition;
    private readonly System.Collections.Generic.List<RaycastResult> uiHits = new();
    private PointerEventData pointer;
    private ChapterBorder chapterBorder;
    private ChapterBorder highlighted;
    private float highlightBlend;
    [SerializeField, Range(0f, 1f)] private float selectionOpacity = 0.10f;

    [SerializeField] private ChapterCrack chapterCrack = new();

    private bool cracksDirty;
    private void InvalidateCracks() => cracksDirty = true;

    private void OnEnable()
    {
        ChapterProgress.CompletionChanged += InvalidateCracks;
        InvalidateCracks();
    }

    private void RefreshCracks()
    {
        chapterCrack.Clear();
        foreach (var border in FindObjectsByType<ChapterBorder>(FindObjectsSortMode.None))
        {
            if (border.chapterNumber >= 0 && border.destinations.Count > 0 &&
                ChapterProgress.IsCompleted(border.chapterNumber, border.chapterPartNumber, out _))
                chapterCrack.ShowCompleted(border);
        }
    }

    private void OnDisable()
    {
        if (hovered) hovered.ModelHovered = false;
        hovered = pressed = null;
        ChapterProgress.CompletionChanged -= InvalidateCracks;
        UpdateHighlight(null, 0f);
        chapterCrack.Clear();
    }

    private void UpdateHighlight(ChapterBorder border, float blend)
    {
        if (highlighted != border)
        {
            highlighted = border;
            if (border) border.BindSelection();
        }
        if (highlightBlend == blend) return;
        highlightBlend = blend;
        Shader.SetGlobalFloat("_ChapterSelectionOpacity", blend);
    }
    public ChapterBorder FocusedBorder => view != View.Map && !IsReturningToMap ? chapterBorder : null;
    public float ChapterBlend { get; private set; }
    public bool ShowingCompletion => view == View.Completion;
    public bool IsReturningToMap => view == View.Returning;

    [Header("Movement")]
    [SerializeField] private float movementSmoothing = 10f;

    [Header("Movement Speed By Zoom")]
    [SerializeField] private float minZoomMovementSpeed = 5f;
    [SerializeField] private float maxZoomMovementSpeed = 40f;

    [SerializeField] private float minZoomDragSpeed = 0.5f;
    [SerializeField] private float maxZoomDragSpeed = 3f;

    [Header("Screen Edge Movement")]
    [SerializeField] private bool useScreenEdgeMovement = true;
    [SerializeField] private float screenEdgeSize = 25f;

    [Header("Zoom")]
    [SerializeField] private float zoomSpeed = 1f;
    [SerializeField] private float zoomSmoothing = 10f;
    [SerializeField] private float minZoom = 10f;
    [SerializeField] private float maxZoom = 50f;

    [Header("Camera Bounds")]
    [SerializeField] private Vector3 boundPointA;
    [SerializeField] private Vector3 boundPointB;
    [SerializeField] private Vector3 boundPointC;
    [SerializeField] private Vector3 boundPointD;

    [SerializeField] private float boundsReturnSpeed = 5f;
    [SerializeField] private float boundsReturnDistance = 0.5f;

    private Vector3 panPosition;

    private Vector3 moveVelocity;

    private bool isDragging;
    private bool inputEnabled = true;

    private float zoomValue;
    private float targetZoomValue;

    private void Awake()
    {
        mapCamera = GetComponentInChildren<Camera>();
        transform.rotation =
            Quaternion.Euler(cameraRotation);

        zoomValue =
            Mathf.Clamp(
                Mathf.Abs(transform.localPosition.z),
                minZoom,
                maxZoom
            );

        targetZoomValue = zoomValue;

        panPosition =
            transform.position +
            transform.forward * zoomValue;

        panPosition =
            GetClosestPointInsideBounds(
                panPosition
            );

        ApplyCameraPosition();
    }

    // Snapshot the displayed pose so every move can interrupt the previous one.
    private void Begin(View next, Vector3 target, float zoom, float seconds, float arc = 0f)
    {
        if (view == View.Map) orbitPhase = 0f;
        view = next;
        origin = pivot;
        startDistance = distance;
        startRotation = transform.rotation;
        startBlend = ChapterBlend;
        startPanel = ChapterPanelBlend;
        destination = target;
        endDistance = zoom;
        duration = Mathf.Max(0.01f, seconds);
        pullback = arc;
        progress = 0f;
    }

    public void FocusChapter(Transform target)
    {
        if (!target || ShowingCompletion || Launching) return;
        bool switching = InChapter;
        chapterBorder = target.GetComponent<ChapterBorder>();
        Begin(switching ? View.Switch : View.Chapter, target.position, chapterDistance,
            switching ? switchDuration : chapterTransitionDuration,
            switching ? Mathf.Min(switchPullback, Vector3.Distance(pivot, target.position) * 0.5f) : 0f);
        ChapterPanelBlend = startPanel = 0f;
    }

    public void BeginLaunch()
    {
        Begin(View.Launch, destination, chapterDistance * launchDistanceScale, launchDuration);
    }

    public void CancelLaunch()
    {
        if (Launching) Begin(View.Chapter, destination, chapterDistance, chapterTransitionDuration);
    }

    public void ShowCompletion(ChapterBorder border)
    {
        if (ShowingCompletion && chapterBorder == border) return;
        chapterBorder = border;
        SetInputEnabled(false);
        Transform target = border.completionCameraTarget ? border.completionCameraTarget : border.transform;
        Begin(View.Completion, target.position, chapterDistance, completionDuration);
    }

    public void EndCompletion()
    {
        completionOffset = Vector3.zero;
        BeginReturn();
        SetInputEnabled(UIManager.Instance == null || !UIManager.Instance.BlocksCameraInput);
    }

    public void ShakeCompletion(float progress, float duration)
    {
        // Integrate a falling frequency (15 to 2 Hz) so the shake never reverses its clock.
        float phase = 2f * Mathf.PI * duration * progress * (15f - 6.5f * progress);
        float remaining = 1f - progress;
        float strength = chapterDistance * completionShake * remaining * remaining;
        float x = 0.72f * Mathf.Cos(phase) + 0.28f * Mathf.Cos(phase * 1.37f);
        float y = 0.62f * Mathf.Sin(phase * 0.83f - 1f) - 0.23f * Mathf.Cos(phase * 1.21f);
        completionOffset = (transform.right * x + transform.up * y) * strength;
        // Reveal runs after Update at full focus. Apply this frame's offset without accumulating it.
        transform.position = pivot - transform.forward * distance + completionOffset;
    }

    public void ReturnToMap()
    {
        if (InChapter) BeginReturn();
    }

    private void BeginReturn()
    {
        Begin(View.Returning, panPosition, zoomValue, chapterTransitionDuration);
    }

    private void UpdateView(float dt)
    {
        Vector3 angles = cameraRotation;
        if (InChapter)
        {
            orbitPhase = Mathf.Repeat(orbitPhase + dt * 2f * Mathf.PI / orbitSeconds, 2f * Mathf.PI);
            angles.x += orbitPitch * Mathf.Sin(2f * orbitPhase);
            angles.y += orbitYaw * Mathf.Sin(orbitPhase);
        }
        Quaternion rotation = Quaternion.Euler(angles);
        if (!IsTransitioning)
        {
            if (InChapter) ApplyView(rotation);
            return;
        }

        progress = Mathf.Min(1f, progress + dt / duration);
        float p = progress;
        float t = Mathf.Clamp01(p * p * p * (p * (6f * p - 15f) + 10f));
        ChapterBlend = Mathf.Lerp(startBlend, IsReturningToMap ? 0f : 1f, t);
        ChapterPanelBlend = Mathf.Lerp(startPanel, InChapter ? 1f : 0f, t);
        pivot = Vector3.Lerp(origin, destination, t);
        distance = Mathf.Lerp(startDistance, endDistance, t) + pullback * 4f * t * (1f - t);
        ApplyView(Quaternion.Slerp(startRotation, rotation, t));
        if (IsReturningToMap && !IsTransitioning) view = View.Map;
    }

    private void ApplyView(Quaternion rotation)
    {
        transform.SetPositionAndRotation(pivot - rotation * Vector3.forward * distance + completionOffset, rotation);
    }

    private void Update()
    {
        // Wait until all markers have applied the saved access state.
        if (cracksDirty)
        {
            cracksDirty = false;
            RefreshCracks();
        }
        chapterCrack.Draw(ShowingCompletion ? null : FocusedBorder);
        if (view != View.Map)
        {
            UpdateView(Mathf.Min(Time.unscaledDeltaTime, 0.05f));
            return;
        }

        if (!inputEnabled)
            return;

        HandlePan();
        HandleZoom();
        HandleCameraBounds();

        transform.rotation =
            Quaternion.Euler(cameraRotation);

        ApplyCameraPosition();
    }

    // ============================================================
    // INPUT CONTROL
    // ============================================================

    private bool OverControl(Vector2 position, out UIMapObject pin)
    {
        pin = null;
        var events = EventSystem.current;
        if (!events) return false;
        pointer ??= new PointerEventData(events);
        pointer.Reset();
        pointer.position = position;
        events.RaycastAll(pointer, uiHits);
        foreach (var hit in uiHits)
        {
            if (!(hit.module is UnityEngine.UI.GraphicRaycaster)) continue;
            // Treat a pin and its model as one target, even if the pointer crosses their boundary.
            var go = hit.gameObject;
            pin = go.GetComponentInParent<UIMapObject>();
            if (pin)
            {
                if (!pin.CanInteract || (InChapter && pin.Border == chapterBorder)) pin = null;
                return false;
            }
            if (ExecuteEvents.GetEventHandler<IPointerClickHandler>(go) ||
                ExecuteEvents.GetEventHandler<IPointerDownHandler>(go) ||
                ExecuteEvents.GetEventHandler<IDragHandler>(go)) return true;
        }
        return false;
    }

    private UIMapObject PickModel(Vector2 position)
    {
        markers ??= FindObjectsByType<UIMapObject>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        Ray ray = mapCamera.ScreenPointToRay(position);
        float nearest = mapCamera.farClipPlane;
        float closestPixels = 14f * 14f;
        UIMapObject direct = null, nearby = null;
        foreach (var marker in markers)
        {
            if (!marker || !marker.isActiveAndEnabled || !marker.CanInteract ||
                (InChapter && marker.Border == chapterBorder)) continue;
            if (!marker.ModelCollider) marker.BindModel();
            var sphere = marker.ModelCollider;
            if (!sphere || !sphere.enabled || !sphere.gameObject.activeInHierarchy) continue;
            // In close-up, use the visible model's bounds so oversized trigger spheres
            // cannot intercept clicks intended for a neighbouring chapter.
            if (InChapter && marker.Border && marker.Border.worldModel)
            {
                var model = marker.Border.worldModel;
                if (model.bounds.IntersectRay(ray, out float depth) && depth < nearest)
                {
                    nearest = depth;
                    direct = marker;
                }
            }
            else if (sphere.Raycast(ray, out var hit, nearest))
            {
                nearest = hit.distance;
                direct = marker;
            }
            // Keep distant models clickable without enlarging overlapping colliders.
            Vector3 screen = mapCamera.WorldToScreenPoint(sphere.transform.TransformPoint(sphere.center));
            if (screen.z < mapCamera.nearClipPlane || screen.z > mapCamera.farClipPlane) continue;
            float distance = ((Vector2)screen - position).sqrMagnitude;
            if (distance >= closestPixels) continue;
            closestPixels = distance;
            nearby = marker;
        }
        return direct ? direct : nearby;
    }

    private void LateUpdate()
    {
        // Resolve the nearest model after the camera and UI have processed input.
        var mouse = Mouse.current;
        Vector2 position = mouse != null ? mouse.position.ReadValue() : Vector2.zero;
        UIMapObject pin = null;
        bool canPick = mouse != null && mapCamera && UIManager.Instance && UIManager.Instance.CanPickChapter &&
                       mapCamera.pixelRect.Contains(position) && !OverControl(position, out pin);
        if (hovered) hovered.ModelHovered = false;
        hovered = canPick ? (pin ? pin : PickModel(position)) : null;
        if (hovered) hovered.ModelHovered = true;
        if (!canPick) pressed = null;
        else if (mouse.leftButton.wasPressedThisFrame)
        {
            pressed = hovered;
            pressPosition = position;
        }
        if (mouse != null && mouse.leftButton.wasReleasedThisFrame)
        {
            if (pressed && pressed.Border != FocusedBorder &&
                (pressed == hovered || (position - pressPosition).sqrMagnitude <= 36f))
                pressed.SelectChapter();
            pressed = null;
        }

        ChapterBorder outline = hovered ? hovered.Border : chapterBorder;
        float blend = hovered ? 1f : ChapterBlend;
        bool visible = outline && outline.isActiveAndEnabled && blend > 0f;
        bool selected = visible && (hovered || InChapter) && !ShowingCompletion && outline.points.Count >= 3;
        UpdateHighlight(selected ? outline : null, selected ? blend * selectionOpacity : 0f);
        if (visible) outline.Draw(blend, selected);
    }

    public void SetInputEnabled(
        bool enabled
    )
    {
        inputEnabled = enabled;

        if (!enabled)
        {
            moveVelocity = Vector3.zero;
            isDragging = false;
            targetZoomValue = zoomValue;
        }
    }

    public bool IsInputEnabled()
    {
        return inputEnabled;
    }

    // ============================================================
    // NORMAL CAMERA MOVEMENT
    // ============================================================

    private void HandlePan()
    {
        Vector3 inputDirection =
            Vector3.zero;

        Keyboard keyboard =
            Keyboard.current;

        if (keyboard != null)
        {
            if (
                keyboard.wKey.isPressed ||
                keyboard.upArrowKey.isPressed
            )
            {
                inputDirection +=
                    Vector3.forward;
            }

            if (
                keyboard.sKey.isPressed ||
                keyboard.downArrowKey.isPressed
            )
            {
                inputDirection +=
                    Vector3.back;
            }

            if (
                keyboard.aKey.isPressed ||
                keyboard.leftArrowKey.isPressed
            )
            {
                inputDirection +=
                    Vector3.left;
            }

            if (
                keyboard.dKey.isPressed ||
                keyboard.rightArrowKey.isPressed
            )
            {
                inputDirection +=
                    Vector3.right;
            }
        }

        if (useScreenEdgeMovement)
        {
            Mouse mouse =
                Mouse.current;

            if (mouse != null)
            {
                Vector2 mousePosition =
                    mouse.position.ReadValue();

                if (
                    mousePosition.x <=
                    screenEdgeSize
                )
                {
                    inputDirection +=
                        Vector3.left;
                }

                if (
                    mousePosition.x >=
                    Screen.width -
                    screenEdgeSize
                )
                {
                    inputDirection +=
                        Vector3.right;
                }

                if (
                    mousePosition.y <=
                    screenEdgeSize
                )
                {
                    inputDirection +=
                        Vector3.back;
                }

                if (
                    mousePosition.y >=
                    Screen.height -
                    screenEdgeSize
                )
                {
                    inputDirection +=
                        Vector3.forward;
                }
            }
        }

        Mouse mouseInput =
            Mouse.current;

        if (
            mouseInput != null &&
            mouseInput.middleButton.wasPressedThisFrame
        )
        {
            isDragging = true;
        }

        if (
            mouseInput != null &&
            mouseInput.middleButton.wasReleasedThisFrame
        )
        {
            isDragging = false;
        }

        if (
            isDragging &&
            mouseInput != null
        )
        {
            Vector2 mouseDelta =
                mouseInput.delta.ReadValue();

            float dragSpeed =
                GetZoomAdjustedDragSpeed();

            inputDirection +=
                new Vector3(
                    -mouseDelta.x,
                    0f,
                    -mouseDelta.y
                ) *
                dragSpeed;
        }

        if (
            inputDirection.sqrMagnitude >
            1f
        )
        {
            inputDirection.Normalize();
        }

        float movementSpeed =
            GetZoomAdjustedMovementSpeed();

        Vector3 desiredMovement =
            inputDirection *
            movementSpeed;

        moveVelocity =
            Vector3.Lerp(
                moveVelocity,
                desiredMovement,
                1f -
                Mathf.Exp(
                    -movementSmoothing *
                    Time.deltaTime
                )
            );

        panPosition +=
            moveVelocity *
            Time.deltaTime;
    }

    // ============================================================
    // MOVEMENT SPEED
    // ============================================================

    private float GetZoomAdjustedMovementSpeed()
    {
        float zoomT =
            Mathf.InverseLerp(
                minZoom,
                maxZoom,
                zoomValue
            );

        return Mathf.Lerp(
            minZoomMovementSpeed,
            maxZoomMovementSpeed,
            zoomT
        );
    }

    private float GetZoomAdjustedDragSpeed()
    {
        float zoomT =
            Mathf.InverseLerp(
                minZoom,
                maxZoom,
                zoomValue
            );

        return Mathf.Lerp(
            minZoomDragSpeed,
            maxZoomDragSpeed,
            zoomT
        );
    }

    // ============================================================
    // NORMAL ZOOM
    // ============================================================

    private void HandleZoom()
    {
        Mouse mouse =
            Mouse.current;

        if (mouse == null)
            return;

        float scroll =
            mouse.scroll.ReadValue().y;

        if (Mathf.Abs(scroll) > 0.01f)
        {
            targetZoomValue -=
                scroll *
                zoomSpeed;

            targetZoomValue =
                Mathf.Clamp(
                    targetZoomValue,
                    minZoom,
                    maxZoom
                );
        }

        float t =
            1f -
            Mathf.Exp(
                -zoomSmoothing *
                Time.deltaTime
            );

        zoomValue =
            Mathf.Lerp(
                zoomValue,
                targetZoomValue,
                t
            );
    }

    // ============================================================
    // CAMERA BOUNDS
    // ============================================================

    private void HandleCameraBounds()
    {
        Vector3 closestPoint =
            GetClosestPointInsideBounds(
                panPosition
            );

        Vector3 difference =
            closestPoint -
            panPosition;

        difference.y = 0f;

        float distance =
            difference.magnitude;

        if (
            distance <=
            boundsReturnDistance
        )
        {
            return;
        }

        float t =
            1f -
            Mathf.Exp(
                -boundsReturnSpeed *
                Time.deltaTime
            );

        panPosition =
            Vector3.Lerp(
                panPosition,
                closestPoint,
                t
            );
    }

    // ============================================================
    // CAMERA POSITION
    // ============================================================

    private void ApplyCameraPosition()
    {
        pivot = panPosition;
        distance = zoomValue;
        transform.position =
            panPosition -
            transform.forward *
            zoomValue;
    }

    private Vector3 GetClosestPointInsideBounds(
        Vector3 position
    )
    {
        float minX =
            Mathf.Min(
                boundPointA.x,
                boundPointB.x,
                boundPointC.x,
                boundPointD.x
            );

        float maxX =
            Mathf.Max(
                boundPointA.x,
                boundPointB.x,
                boundPointC.x,
                boundPointD.x
            );

        float minZ =
            Mathf.Min(
                boundPointA.z,
                boundPointB.z,
                boundPointC.z,
                boundPointD.z
            );

        float maxZ =
            Mathf.Max(
                boundPointA.z,
                boundPointB.z,
                boundPointC.z,
                boundPointD.z
            );

        return new Vector3(
            Mathf.Clamp(
                position.x,
                minX,
                maxX
            ),
            position.y,
            Mathf.Clamp(
                position.z,
                minZ,
                maxZ
            )
        );
    }
}

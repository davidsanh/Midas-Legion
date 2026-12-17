using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

[DisallowMultipleComponent]
[DefaultExecutionOrder(100)]
public sealed class WorldMinimap : MonoBehaviour
{
    [SerializeField] private Canvas hudCanvas;
    [SerializeField] private Sprite frameSprite;
    [SerializeField, Min(1f)] private float worldSize = 64f;
    [Tooltip("Move the four points horizontally to change the minimap coverage. The view fits their X/Z bounds into a square.")]
    [SerializeField] private Transform[] corners = new Transform[4];
    [Tooltip("Bottom and top of the captured volume relative to this object's Y position.")]
    [SerializeField] private Vector2 heightRange = new Vector2(-110f, 24f);
    [SerializeField] private LayerMask visibleLayers = 25; // Default, Ground, Water
    [SerializeField] private int rendererIndex = -1;

    private const int TextureSize = 256;
    private const float RefreshInterval = 0.125f;
    private const float FrameSize = 236f;
    private const float ScreenMargin = 16f;
    private const float CameraPadding = 1f;
    private const float FullyZoomedOutBoundaryScale = .5f;
    private static readonly Quaternion OverheadRotation = Quaternion.Euler(90f, 0f, 0f);

    private Camera mapCamera;
    private RenderTexture mapTexture;
    private RectTransform frame;
    private MinimapUnitMarkers markers;
    private MinimapCameraBounds cameraBounds;
    private Camera viewCamera;
    private UniversalRenderPipeline.SingleCameraRequest renderRequest;
    private float nextRefreshTime;
    private Bounds renderedBounds;
    private int renderedLayers;
    private int environmentLayers;
    private bool backgroundDirty;
    private readonly List<Renderer> unitRenderers = new();
    private readonly List<Renderer> hiddenRenderers = new();

    private bool HasFourCorners => corners != null && corners.Length == 4 &&
        corners[0] != null && corners[1] != null && corners[2] != null && corners[3] != null;

    public Bounds CaptureBounds
    {
        get
        {
            float bottom = Mathf.Min(heightRange.x, heightRange.y);
            float top = Mathf.Max(heightRange.x, heightRange.y);
            Vector3 center = transform.position + Vector3.up * ((bottom + top) * .5f);
            float size = worldSize;
            if (HasFourCorners)
            {
                Vector3 min = corners[0].position;
                Vector3 max = min;
                for (int i = 1; i < corners.Length; i++)
                {
                    min = Vector3.Min(min, corners[i].position);
                    max = Vector3.Max(max, corners[i].position);
                }

                center.x = (min.x + max.x) * .5f;
                center.z = (min.z + max.z) * .5f;
                size = Mathf.Max(1f, Mathf.Max(max.x - min.x, max.z - min.z));
            }

            return new Bounds(center, new Vector3(size, top - bottom, size));
        }
    }

    public Vector3 GetCameraBoundaryCorrection(Camera camera, float zoom)
    {
        if (camera == null || !HasFourCorners)
            return Vector3.zero;

        Vector3 focus = MinimapCameraBounds.ProjectCenter(
            camera, CaptureBounds, transform.position.y, out _, out _);
        Vector3 center = (corners[0].position + corners[1].position +
            corners[2].position + corners[3].position) * .25f;
        // Clamp against the original polygon in unscaled space.
        float scale = Mathf.Lerp(1f, FullyZoomedOutBoundaryScale, zoom >= .999f ? 1f : zoom);
        Vector3 unscaledFocus = center + (focus - center) / scale;
        var point = new Vector2(unscaledFocus.x, unscaledFocus.z);
        Vector2 closest = point;
        float closestDistance = float.PositiveInfinity;
        bool inside = false;
        for (int i = 0; i < corners.Length; i++)
        {
            Vector3 start = corners[i].position;
            Vector3 end = corners[(i + 1) % corners.Length].position;
            var a = new Vector2(start.x, start.z);
            var b = new Vector2(end.x, end.z);
            Vector2 edge = b - a;
            if (edge.sqrMagnitude <= Mathf.Epsilon)
                continue;

            if ((a.y > point.y) != (b.y > point.y) &&
                point.x < a.x + edge.x * (point.y - a.y) / edge.y)
                inside = !inside;

            Vector2 candidate = a + edge * Mathf.Clamp01(Vector2.Dot(point - a, edge) / edge.sqrMagnitude);
            float distance = (candidate - point).sqrMagnitude;
            if (distance < closestDistance)
            {
                closest = candidate;
                closestDistance = distance;
            }
        }

        if (inside || closestDistance < 0.000001f)
            return Vector3.zero;

        Vector2 correction = (closest - point) * scale;
        return new Vector3(correction.x, 0f, correction.y);
    }

    private void OnEnable()
    {
        if (hudCanvas == null)
            return;

        if (mapCamera == null)
            BuildMinimap();

        nextRefreshTime = 0f;
        backgroundDirty = true;
        frame.gameObject.SetActive(true);
    }

    private void LateUpdate()
    {
        if (mapCamera == null || hudCanvas == null)
            return;

        if (Time.unscaledTime >= nextRefreshTime)
            RefreshMap();

        if (viewCamera == null)
            viewCamera = Camera.main;
        cameraBounds.Refresh(renderedBounds, viewCamera, transform.position.y);
    }

    private void RefreshMap()
    {
        nextRefreshTime = Time.unscaledTime + RefreshInterval;
        Bounds bounds = CaptureBounds;
        int layers = visibleLayers.value & environmentLayers;
        if (backgroundDirty || bounds != renderedBounds || layers != renderedLayers || !mapTexture.IsCreated())
        {
            CaptureBackground(bounds, layers);
            renderedBounds = bounds;
            renderedLayers = layers;
            backgroundDirty = false;
        }

        Rect canvasRect = ((RectTransform)hudCanvas.transform).rect;
        float size = Mathf.Min(FrameSize, Mathf.Min(canvasRect.width, canvasRect.height) * .32f);
        frame.sizeDelta = Vector2.one * size;
        markers.Refresh(bounds);
    }

    private void OnDisable()
    {
        if (frame != null)
            frame.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (frame != null)
            Destroy(frame.gameObject);
        if (mapCamera != null)
        {
            mapCamera.targetTexture = null;
            Destroy(mapCamera.gameObject);
        }
        if (mapTexture != null)
        {
            mapTexture.Release();
            Destroy(mapTexture);
        }
    }

    private void BuildMinimap()
    {
        environmentLayers = LayerMask.GetMask("Default", "Ground", "Water");
        mapTexture = new RenderTexture(TextureSize, TextureSize, 24, RenderTextureFormat.ARGB32)
        {
            name = "Minimap Render Texture",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        var cameraObject = new GameObject("Minimap Camera");
        cameraObject.transform.SetParent(transform, false);
        mapCamera = cameraObject.AddComponent<Camera>();
        mapCamera.enabled = false;
        mapCamera.orthographic = true;
        mapCamera.aspect = 1f;
        mapCamera.clearFlags = CameraClearFlags.SolidColor;
        mapCamera.backgroundColor = new Color32(24, 21, 18, 255);
        mapCamera.useOcclusionCulling = false;
        mapCamera.allowHDR = false;
        mapCamera.allowMSAA = false;
        mapCamera.depth = -10f;
        var cameraData = mapCamera.GetUniversalAdditionalCameraData();
        cameraData.SetRenderer(rendererIndex);
        cameraData.renderPostProcessing = false;
        cameraData.renderShadows = false;
        renderRequest = new UniversalRenderPipeline.SingleCameraRequest { destination = mapTexture };

        var frameObject = new GameObject("Minimap", typeof(RectTransform), typeof(Image));
        frameObject.layer = hudCanvas.gameObject.layer;
        frame = (RectTransform)frameObject.transform;
        frame.SetParent(hudCanvas.transform, false);
        frame.anchorMin = frame.anchorMax = frame.pivot = new Vector2(1f, 0f);
        frame.anchoredPosition = new Vector2(-ScreenMargin, ScreenMargin);
        var frameImage = frameObject.GetComponent<Image>();
        frameImage.sprite = frameSprite;
        if (frameSprite == null)
            frameImage.color = new Color32(120, 92, 52, 255);

        var viewObject = new GameObject("World View", typeof(RectTransform), typeof(RawImage),
            typeof(RectMask2D), typeof(EventTrigger));
        viewObject.layer = frameObject.layer;
        var view = (RectTransform)viewObject.transform;
        view.SetParent(frame, false);
        view.anchorMin = new Vector2(.12f, .12f);
        view.anchorMax = new Vector2(.88f, .88f);
        view.offsetMin = view.offsetMax = Vector2.zero;
        var viewImage = viewObject.GetComponent<RawImage>();
        viewImage.texture = mapTexture;
        viewImage.raycastTarget = true;
        var click = new EventTrigger.Entry { eventID = EventTriggerType.PointerClick };
        click.callback.AddListener(data => HandleMapClick(view, (PointerEventData)data));
        viewObject.GetComponent<EventTrigger>().triggers.Add(click);

        cameraBounds = AddOverlay<MinimapCameraBounds>(view, "Camera Bounds");
        markers = AddOverlay<MinimapUnitMarkers>(view, "Unit Markers");
    }

    private void HandleMapClick(RectTransform view, PointerEventData pointer)
    {
        if (pointer.button != PointerEventData.InputButton.Left || renderedBounds.size.x <= 0f ||
            viewCamera == null || (UIManager.Instance != null && UIManager.Instance.BlocksCameraInput))
            return;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                view, pointer.position, pointer.pressEventCamera, out Vector2 point))
            return;

        Rect rect = view.rect;
        if (!rect.Contains(point))
            return;

        var controller = viewCamera.GetComponentInParent<PlayerCamera>();
        if (controller == null || !controller.isActiveAndEnabled)
            return;

        Vector3 min = renderedBounds.min;
        Vector3 max = renderedBounds.max;
        Vector3 destination = new Vector3(
            Mathf.Lerp(min.x, max.x, Mathf.InverseLerp(rect.xMin, rect.xMax, point.x)),
            0f,
            Mathf.Lerp(min.z, max.z, Mathf.InverseLerp(rect.yMin, rect.yMax, point.y)));
        Vector3 focus = MinimapCameraBounds.ProjectCenter(
            viewCamera, CaptureBounds, transform.position.y, out _, out _);
        controller.PanOnGround(destination - focus);
    }

    private static T AddOverlay<T>(RectTransform parent, string name) where T : MaskableGraphic
    {
        var overlay = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(T));
        overlay.layer = parent.gameObject.layer;
        var rect = (RectTransform)overlay.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var graphic = overlay.GetComponent<T>();
        graphic.raycastTarget = false;
        return graphic;
    }

    private void CaptureBackground(Bounds bounds, int layers)
    {
        Vector3 cameraPosition = bounds.center + Vector3.up * (bounds.extents.y + CameraPadding);
        mapCamera.transform.SetPositionAndRotation(cameraPosition, OverheadRotation);
        mapCamera.orthographicSize = bounds.extents.z;
        mapCamera.nearClipPlane = CameraPadding;
        mapCamera.farClipPlane = bounds.size.y + CameraPadding + .01f;
        mapCamera.cullingMask = layers;
        // Platforms and some unit accessories share Default. Hide unit renderers only for this capture.
        try
        {
            foreach (var unit in FindObjectsByType<UnitBehavior>(FindObjectsSortMode.None))
            {
                unit.GetComponentsInChildren(false, unitRenderers);
                foreach (Renderer renderer in unitRenderers)
                {
                    if (renderer == null || renderer.forceRenderingOff ||
                        (layers & (1 << renderer.gameObject.layer)) == 0)
                        continue;

                    hiddenRenderers.Add(renderer);
                    renderer.forceRenderingOff = true;
                }
            }

            RenderPipeline.SubmitRenderRequest(mapCamera, renderRequest);
        }
        finally
        {
            foreach (Renderer renderer in hiddenRenderers)
            {
                if (renderer != null)
                    renderer.forceRenderingOff = false;
            }
            hiddenRenderers.Clear();
            unitRenderers.Clear();
        }
    }

    private void OnDrawGizmosSelected()
    {
        Bounds bounds = CaptureBounds;
        Gizmos.color = new Color(1f, .77f, .28f);
        Gizmos.DrawWireCube(bounds.center, bounds.size);
        var footprintCenter = new Vector3(bounds.center.x, transform.position.y, bounds.center.z);
        Gizmos.DrawWireCube(footprintCenter, new Vector3(bounds.size.x, 0f, bounds.size.z));
        if (corners == null)
            return;

        foreach (Transform corner in corners)
        {
            if (corner != null)
                Gizmos.DrawSphere(corner.position, .35f);
        }
    }
}

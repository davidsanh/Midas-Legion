using TMPro;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.EventSystems;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class LegionUnitPreview : MonoBehaviour, IDragHandler
{
    [SerializeField] private RawImage surface;
    [SerializeField] private TMP_Text title;
    [SerializeField] private Button previous;
    [SerializeField] private Button next;
    [Tooltip("Asset names under Resources/LegionPreviews, in display order.")]
    [SerializeField] private string[] models = { "Boneguard" };
    [SerializeField, Range(10, 60)] private int frameRate = 30;
    [SerializeField] private float dragSensitivity = 0.25f;

    private int selected;
    private int loading;
    private ResourceRequest pending;
    private GameObject stage;
    private Transform pivot;
    private GameObject model;
    private Camera previewCamera;
    private RenderTexture texture;
    private UniversalRenderPipeline.SingleCameraRequest request;
    private PlayableGraph animationGraph;
    private float elapsed;
    private bool dirty;

    private void OnEnable()
    {
        surface.enabled = false;
        previous.gameObject.SetActive(models.Length > 1);
        next.gameObject.SetActive(models.Length > 1);
        previous.onClick.AddListener(Previous);
        next.onClick.AddListener(Next);
        if (models.Length > 0) SelectModel(Mathf.Clamp(selected, 0, models.Length - 1));
    }

    private void Previous() => SelectModel((selected + models.Length - 1) % models.Length);
    private void Next() => SelectModel((selected + 1) % models.Length);

    public void SelectModel(int index)
    {
        if (index < 0 || index >= models.Length) return;
        selected = index;
        if (!isActiveAndEnabled || pending != null) return;
        loading = index;
        pending = Resources.LoadAsync<LegionPreviewModel>("LegionPreviews/" + models[index]);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!pivot) return;
        pivot.Rotate(Vector3.up, -eventData.delta.x * dragSensitivity);
        dirty = true;
    }

    private void LateUpdate()
    {
        if (pending != null && pending.isDone)
        {
            var entry = pending.asset as LegionPreviewModel;
            pending = null;
            // Rapid arrow clicks only instantiate the latest requested model.
            if (loading != selected) SelectModel(selected);
            else if (entry && entry.model) Display(entry);
            else Debug.LogError($"Missing Legion preview model: {models[selected]}", this);
        }

        if (!model) return;
        elapsed += Time.unscaledDeltaTime;
        if (!dirty && elapsed < 1f / frameRate && texture.IsCreated()) return;
        if (animationGraph.IsValid()) animationGraph.Evaluate(elapsed);
        elapsed = 0f;
        dirty = false;
        if (!texture.IsCreated()) texture.Create();
        RenderPipeline.SubmitRenderRequest(previewCamera, request);
        surface.enabled = true;
    }

    private void CreateStage()
    {
        // Keep the preview outside the menu camera's 1000-unit far plane.
        stage = new GameObject("Legion Preview Stage");
        stage.transform.position = Vector3.up * 2000f;
        pivot = new GameObject("Turntable").transform;
        pivot.SetParent(stage.transform, false);
        texture = new RenderTexture(480, 600, 24, RenderTextureFormat.ARGB32)
        {
            name = "Legion Preview", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
        };
        surface.texture = texture;
        request = new UniversalRenderPipeline.SingleCameraRequest { destination = texture };
        previewCamera = new GameObject("Legion Preview Camera").AddComponent<Camera>();
        previewCamera.enabled = false;
        previewCamera.transform.SetParent(stage.transform, false);
        previewCamera.transform.localPosition = Vector3.forward * 4f;
        previewCamera.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        previewCamera.orthographic = true;
        previewCamera.aspect = (float)texture.width / texture.height;
        previewCamera.nearClipPlane = 0.1f;
        previewCamera.farClipPlane = 8f;
        previewCamera.clearFlags = CameraClearFlags.SolidColor;
        previewCamera.backgroundColor = Color.clear;
        previewCamera.cullingMask = LayerMask.GetMask("Unit");
        previewCamera.allowHDR = previewCamera.allowMSAA = previewCamera.useOcclusionCulling = false;
        var data = previewCamera.GetUniversalAdditionalCameraData();
        data.SetRenderer(1); // Feature-free forward renderer also used for the minimap.
        data.renderShadows = data.renderPostProcessing = false;
        data.requiresColorOption = data.requiresDepthOption = CameraOverrideOption.Off;

        var key = new GameObject("Preview Light").AddComponent<Light>();
        key.transform.SetParent(stage.transform, false);
        key.transform.localPosition = new Vector3(1.4f, 1.6f, 2f);
        key.type = LightType.Point;
        key.color = new Color(1f, 0.9f, 0.78f);
        key.intensity = 8f;
        key.range = 5f;
        key.shadows = LightShadows.None;
        key.cullingMask = previewCamera.cullingMask;
    }

    private void Display(LegionPreviewModel entry)
    {
        if (!stage) CreateStage();
        ClearModel();
        pivot.localRotation = Quaternion.identity;
        model = Instantiate(entry.model, pivot, false);
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.Euler(0f, entry.facingAngle, 0f);
        model.SetActive(true);
        if (entry.idle)
        {
            if (!model.TryGetComponent(out Animator animator)) animator = model.AddComponent<Animator>();
            if (entry.avatar) animator.avatar = entry.avatar;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.fireEvents = false;
            animationGraph = PlayableGraph.Create("Legion idle");
            animationGraph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var output = AnimationPlayableOutput.Create(animationGraph, "Idle", animator);
            output.SetSourcePlayable(AnimationClipPlayable.Create(animationGraph, entry.idle));
            animationGraph.Play();
            animationGraph.Evaluate(0f);
        }

        // Measure the posed mesh once. Imported skinned bounds can span every animation.
        var baked = new Mesh();
        var bounds = new Bounds();
        var properties = new MaterialPropertyBlock();
        properties.SetFloat("_GoldBlend", 0f);
        int layer = LayerMask.NameToLayer("Unit");
        foreach (var renderer in model.GetComponentsInChildren<Renderer>())
        {
            if (!renderer.enabled || renderer is not (MeshRenderer or SkinnedMeshRenderer)) continue;
            renderer.gameObject.layer = layer;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.SetPropertyBlock(properties);
            Bounds part = renderer.bounds;
            if (renderer is SkinnedMeshRenderer skin && skin.sharedMesh)
            {
                skin.updateWhenOffscreen = true;
                skin.BakeMesh(baked);
                baked.RecalculateBounds();
                skin.localBounds = baked.bounds;
                part = skin.bounds;
            }
            if (bounds.size == Vector3.zero) bounds = part;
            else bounds.Encapsulate(part);
        }
        Destroy(baked);
        float height = Mathf.Max(bounds.size.y, bounds.size.x / previewCamera.aspect, 0.001f);
        float scale = 2f * entry.framing / height;
        model.transform.localScale *= scale;
        model.transform.localPosition = (pivot.position - bounds.center) * scale;
        previewCamera.orthographicSize = 1f;
        title.text = entry.displayName;
        elapsed = 0f;
        dirty = true;
    }

    private void ClearModel()
    {
        if (animationGraph.IsValid()) animationGraph.Destroy();
        if (!model) return;
        model.SetActive(false);
        Destroy(model);
    }

    private void OnDisable()
    {
        previous.onClick.RemoveListener(Previous);
        next.onClick.RemoveListener(Next);
        pending = null;
        ClearModel();
        surface.enabled = false;
        surface.texture = null;
        if (stage) Destroy(stage);
        if (texture)
        {
            texture.Release();
            Destroy(texture);
        }
        stage = null;
        model = null;
        request = null;
    }
}

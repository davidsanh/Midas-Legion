using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>One bounded Shuriken system for every faction. No per-unit Update or effect objects.</summary>
[DefaultExecutionOrder(1000)]
[DisallowMultipleComponent]
public sealed class UnitFootstepManager : MonoBehaviour
{
    private sealed class UnitRecord
    {
        public UnitBehavior unit;
        public Transform transform;
        public FootstepStride stride;
        public bool rightFoot;
        public int generation;
    }

    private static UnitFootstepManager instance;
    private static bool quitting;
    private readonly List<UnitRecord> units = new List<UnitRecord>(256);
    private readonly Dictionary<UnitBehavior, int> indices = new Dictionary<UnitBehavior, int>(256);
    private readonly Stack<UnitRecord> spareRecords = new Stack<UnitRecord>(256);
    private readonly RaycastHit[] hits = new RaycastHit[8];
    private readonly Plane[] frustum = new Plane[6];
    private FootstepVFXSettings settings;
    private ParticleSystem particles;
    private ParticleSystemRenderer particleRenderer;
    private Material configuredMaterial;
    private Camera viewCamera;
    private float nextCameraSearch, tokens;
    private int cursor;
    private bool ownsSettings;
    private int configuredCapacity;
    private int excludedUnitMask, sampleGeneration;
    private bool wasEmissionEnabled;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { instance = null; quitting = false; }

    public static void Register(UnitBehavior unit)
    {
        if (!Application.isPlaying || quitting || unit == null || unit.IsPlacementGhost || unit.CurrentState == UnitState.Dead) return;
#if UNITY_EDITOR
        if (UnityEditor.SceneManagement.EditorSceneManager.IsPreviewScene(unit.gameObject.scene)) return;
#endif
        if (instance == null)
        {
            // Normally created once. Also supports entering Play with scene reload disabled.
            instance = FindFirstObjectByType<UnitFootstepManager>();
            if (instance == null) new GameObject("Shared Footstep VFX").AddComponent<UnitFootstepManager>();
        }
        if (instance.indices.ContainsKey(unit)) return;
        var record = instance.spareRecords.Count > 0 ? instance.spareRecords.Pop() : new UnitRecord();
        record.unit = unit;
        record.transform = unit.transform;
        record.generation = instance.sampleGeneration;
        record.rightFoot = false;
        record.stride.Reset(record.transform.position);
        instance.indices.Add(unit, instance.units.Count);
        instance.units.Add(record);
    }

    public static void Unregister(UnitBehavior unit)
    {
        if (ReferenceEquals(unit, null)) return;
        if (instance != null && instance.indices.TryGetValue(unit, out int index)) instance.RemoveAt(index);
    }

    private void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;
        DontDestroyOnLoad(gameObject);
        int unitLayer = LayerMask.NameToLayer("Unit");
        excludedUnitMask = unitLayer >= 0 ? 1 << unitLayer : 0;
        settings = Resources.Load<FootstepVFXSettings>("FootstepVFXSettings");
        if (settings == null)
        {
            settings = ScriptableObject.CreateInstance<FootstepVFXSettings>();
            ownsSettings = true;
            Debug.LogWarning("FootstepVFXSettings resource is missing. Assign a footstep material to enable marks.", this);
        }
        CreateParticles();
        tokens = Mathf.Max(1, settings.footstepsPerFrame);
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void CreateParticles()
    {
        var child = new GameObject("Footstep Particles");
        child.transform.SetParent(transform, false);
        particles = child.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = particles.main;
        main.playOnAwake = false;
        main.loop = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
        main.startSpeed = 0;
        main.startSize3D = true;
        main.startRotation3D = true;
        main.maxParticles = configuredCapacity = Mathf.Clamp(settings.maximumParticles, 1, 16384);
        main.stopAction = ParticleSystemStopAction.None;
        var emission = particles.emission; emission.enabled = false;
        var shape = particles.shape; shape.enabled = false;
        var fade = particles.colorOverLifetime;
        fade.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
            new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 0.2f), new GradientAlphaKey(0, 1) });
        fade.color = gradient;
        var renderer = particles.GetComponent<ParticleSystemRenderer>();
        particleRenderer = renderer;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.alignment = ParticleSystemRenderSpace.World;
        renderer.sortMode = ParticleSystemSortMode.None;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.lightProbeUsage = LightProbeUsage.Off;
        renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        renderer.sharedMaterial = configuredMaterial = settings.material;
        particles.Play();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Prevent marks from a previous level appearing at coordinates in a new level.
        if (mode == LoadSceneMode.Single) particles.Clear();
        viewCamera = null;
        nextCameraSearch = 0;
        wasEmissionEnabled = false;
    }

    private void LateUpdate()
    {
        if (Time.deltaTime <= 0 || units.Count == 0) return;
        if (!settings.enableFootsteps || settings.material == null)
        {
            wasEmissionEnabled = false;
            return;
        }
        if (viewCamera == null || !viewCamera.isActiveAndEnabled)
        {
            if (Time.unscaledTime >= nextCameraSearch)
            {
                viewCamera = Camera.main;
                nextCameraSearch = Time.unscaledTime + 1;
            }
        }
        if (viewCamera == null || !viewCamera.isActiveAndEnabled) { wasEmissionEnabled = false; return; }
        if (!wasEmissionEnabled) { sampleGeneration++; wasEmissionEnabled = true; tokens = 0; }
        if (configuredMaterial != settings.material) particleRenderer.sharedMaterial = configuredMaterial = settings.material;
        int capacity = Mathf.Clamp(settings.maximumParticles, 1, 16384);
        if (capacity != configuredCapacity) { var main = particles.main; main.maxParticles = configuredCapacity = capacity; }
        Vector3 cameraPosition = viewCamera.transform.position;
        GeometryUtility.CalculateFrustumPlanes(viewCamera, frustum);
        float distanceSquared = settings.maximumCameraDistance * settings.maximumCameraDistance;
        tokens = Mathf.Min(Mathf.Max(1, settings.footstepsPerFrame), tokens + Mathf.Max(0, settings.footstepsPerSecond) * Time.deltaTime);
        int emissionsLeft = Mathf.Min(Mathf.Max(0, settings.footstepsPerFrame), Mathf.FloorToInt(tokens));
        emissionsLeft = Mathf.Min(emissionsLeft, Mathf.Max(0, configuredCapacity - particles.particleCount));
        int queriesLeft = Mathf.Max(0, settings.raycastsPerFrame);
        int samples = Mathf.Min(Mathf.Max(1, settings.unitsSampledPerFrame), units.Count);
        for (int i = 0; i < samples && units.Count > 0; i++)
        {
            if (cursor >= units.Count) cursor = 0;
            var record = units[cursor];
            if (record.unit == null || !record.unit.isActiveAndEnabled) { RemoveAt(cursor); continue; }
            cursor++;
            Vector3 position = record.transform.position;
            if (record.generation != sampleGeneration)
            {
                record.generation = sampleGeneration;
                record.stride.Reset(position);
                continue;
            }
            if (!record.unit.CanEmitFootsteps || (position - cameraPosition).sqrMagnitude > distanceSquared ||
                !GeometryUtility.TestPlanesAABB(frustum, new Bounds(position, Vector3.one)))
            {
                record.stride.Reset(position);
                continue;
            }
            if (!record.stride.Advance(position, record.unit.FootstepSpacing, Mathf.Max(0.1f, settings.teleportDistance))) continue;
            if (emissionsLeft <= 0 || queriesLeft <= 0) continue;
            queriesLeft--;
            if (EmitStep(record, position)) { emissionsLeft--; tokens -= 1; }
        }
    }

    private bool EmitStep(UnitRecord record, Vector3 position)
    {
        float side = record.rightFoot ? 1 : -1;
        Vector3 foot = position + record.transform.right * (side * record.unit.FootstepSpread);
        float start = Mathf.Max(0.01f, settings.rayStartHeight);
        int mask = settings.groundLayers.value & ~excludedUnitMask;
        int count = Physics.RaycastNonAlloc(foot + Vector3.up * start, Vector3.down, hits,
            start + Mathf.Max(0.01f, settings.groundReach), mask, QueryTriggerInteraction.Ignore);
        int nearest = -1;
        float best = float.PositiveInfinity;
        for (int i = 0; i < count; i++)
        {
            if (hits[i].distance >= best || hits[i].normal.y < settings.minimumGroundNormalY ||
                hits[i].collider.GetComponentInParent<UnitBehavior>() != null) continue;
            nearest = i; best = hits[i].distance;
        }
        if (nearest < 0) return false;
        var hit = hits[nearest];
        Vector3 forward = Vector3.ProjectOnPlane(record.transform.forward, hit.normal);
        if (forward.sqrMagnitude < 0.001f) forward = Vector3.ProjectOnPlane(Vector3.forward, hit.normal);
        Quaternion rotation = Quaternion.AngleAxis(side * 4, hit.normal) * Quaternion.LookRotation(hit.normal, forward);
        Vector2 size = record.unit.FootstepSize;
        var emit = new ParticleSystem.EmitParams
        {
            position = hit.point + hit.normal * Mathf.Max(0.001f, settings.groundOffset),
            velocity = Vector3.zero,
            rotation3D = rotation.eulerAngles,
            startSize3D = new Vector3(Mathf.Max(0.01f, size.x), Mathf.Max(0.01f, size.y), 1),
            startLifetime = Mathf.Max(0.1f, settings.lifetime),
            startColor = settings.color,
            applyShapeToPosition = false
        };
        particles.Emit(emit, 1);
        record.rightFoot = !record.rightFoot;
        return true;
    }

    private void RemoveAt(int index)
    {
        int last = units.Count - 1;
        var removed = units[index];
        indices.Remove(removed.unit);
        if (index != last) { units[index] = units[last]; indices[units[index].unit] = index; }
        units.RemoveAt(last);
        removed.unit = null;
        removed.transform = null;
        spareRecords.Push(removed);
        if (index < cursor) cursor = index;
    }

    private void OnApplicationQuit() => quitting = true;
    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (instance == this) instance = null;
        if (ownsSettings && settings != null) Destroy(settings);
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering.Universal;

/// <summary>Shared directional Shuriken spray and a bounded GPU-instanced stain ring.</summary>
public sealed class BloodVFXManager : MonoBehaviour
{
    private struct Stain
    {
        public Matrix4x4 matrix;
        public Vector3 point;
        public float born, expires, seed;
    }
    private struct StainInstance { public Matrix4x4 objectToWorld; }
    private const int StainCapacity = 256;
    private static BloodVFXManager instance;
    private static bool quitting;
    private BloodVFXSettings settings;
    private ParticleSystem spray;
    private readonly List<ParticleCollisionEvent> collisions = new List<ParticleCollisionEvent>(4096);
    private readonly RaycastHit[] hits = new RaycastHit[8];
    private readonly Plane[] frustum = new Plane[6];
    private readonly Stain[] stains = new Stain[StainCapacity];
    private readonly StainInstance[] drawInstances = new StainInstance[StainCapacity];
    private readonly Vector4[] drawData = new Vector4[StainCapacity];
    private MaterialPropertyBlock properties;
    private Mesh cube;
    private Camera viewCamera;
    private int nextStain, frame = -1, frameHits, frameStains, frameQueries, environmentMask;
    private float nextCameraSearch, tokens, tokenTime;
    private float latestStainExpiry;
    private bool instancingSupported;
    private static readonly int StainDataId = Shader.PropertyToID("_StainData");
    private static readonly int BloodTintId = Shader.PropertyToID("_BloodTint");

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { instance = null; quitting = false; }

    public static void Prewarm(EnemySpearman owner)
    {
        if (!Application.isPlaying || quitting || owner == null || SceneManager.GetActiveScene().name == "MainMenu") return;
#if UNITY_EDITOR
        if (UnityEditor.SceneManagement.EditorSceneManager.IsPreviewScene(owner.gameObject.scene)) return;
#endif
        EnsureInstance();
    }

    private static void EnsureInstance()
    {
        if (instance != null) return;
        instance = FindFirstObjectByType<BloodVFXManager>();
        if (instance == null) new GameObject("Shared Spearman Blood VFX").AddComponent<BloodVFXManager>();
    }

    public static void Emit(CombatHit hit, int damage)
    {
        // Deliberately restricted here as well as at the Spearman's OnHit hook.
        if (!Application.isPlaying || quitting || damage <= 0 || hit.IsDefensiveAttachmentHit ||
            !(hit.Target is EnemySpearman) || hit.Target.IsPlacementGhost) return;
        EnsureInstance();
        CombatVFXManager.PlaySpearFleshSound(hit);
        instance.EmitHit(hit);
    }

    private void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;
        DontDestroyOnLoad(gameObject);
        settings = Resources.Load<BloodVFXSettings>("BloodVFXSettings");
        if (settings == null || settings.sprayMaterial == null || settings.stainMaterial == null)
        {
            Debug.LogError("BloodVFXSettings or its materials are missing.", this);
            enabled = false; return;
        }
        int unitLayer = LayerMask.NameToLayer("Unit");
        environmentMask = settings.surfaceLayers.value & ~(unitLayer >= 0 ? 1 << unitLayer : 0);
        properties = new MaterialPropertyBlock();
        instancingSupported = SystemInfo.supportsInstancing;
        if (!settings.stainMaterial.enableInstancing) settings.stainMaterial.enableInstancing = true;
        if (settings.shaderVariants != null) settings.shaderVariants.WarmUp();
        cube = BuildCube();
        CreateSpray();
        tokens = Mathf.Max(1, settings.hitsPerFrame);
        tokenTime = Time.time;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void CreateSpray()
    {
        var child = new GameObject("Blood Spray");
        child.transform.SetParent(transform, false);
        spray = child.AddComponent<ParticleSystem>();
        spray.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = spray.main;
        main.playOnAwake = false; main.loop = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
        main.maxParticles = Mathf.Clamp(settings.maximumSprayParticles, 1, 4096);
        main.gravityModifier = 1;
        main.stopAction = ParticleSystemStopAction.None;
        var emission = spray.emission; emission.enabled = false;
        var shape = spray.shape; shape.enabled = false;
        var fade = spray.colorOverLifetime; fade.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
            new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 0.6f), new GradientAlphaKey(0, 1) });
        fade.color = gradient;
        var collision = spray.collision;
        collision.enabled = true; collision.type = ParticleSystemCollisionType.World;
        collision.mode = ParticleSystemCollisionMode.Collision3D;
        collision.quality = ParticleSystemCollisionQuality.Medium;
        collision.collidesWith = environmentMask;
        collision.enableDynamicColliders = false;
        collision.maxCollisionShapes = 128;
        collision.lifetimeLoss = 1; collision.dampen = 1; collision.bounce = 0;
        collision.sendCollisionMessages = true;
        child.AddComponent<BloodParticleCollision>().owner = this;
        var renderer = spray.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = settings.sprayMaterial;
        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.lengthScale = 1.4f; renderer.velocityScale = 0.025f;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.lightProbeUsage = LightProbeUsage.Off;
        renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        spray.Play();
    }

    private void ResetFrameBudget()
    {
        if (frame == Time.frameCount) return;
        frame = Time.frameCount; frameHits = frameStains = frameQueries = 0;
        tokens = Mathf.Min(Mathf.Max(1, settings.hitsPerFrame), tokens + Mathf.Max(0, settings.hitsPerSecond) * (Time.time - tokenTime));
        tokenTime = Time.time;
    }

    private void EmitHit(CombatHit hit)
    {
        if (!enabled || settings == null || !settings.enableBlood) return;
        ResetFrameBudget();
        if (frameHits >= settings.hitsPerFrame || tokens < 1) return;
        RefreshCamera();
        if (viewCamera == null || !viewCamera.isActiveAndEnabled ||
            (hit.HitPoint - viewCamera.transform.position).sqrMagnitude > settings.maximumCameraDistance * settings.maximumCameraDistance) return;
        GeometryUtility.CalculateFrustumPlanes(viewCamera, frustum);
        if (!GeometryUtility.TestPlanesAABB(frustum, new Bounds(hit.HitPoint, Vector3.one * 3))) return;
        frameHits++; tokens--;
        Vector3 fallback = hit.Attacker != null ? hit.Target.transform.position - hit.Attacker.transform.position : hit.Target.transform.forward;
        // Reverse the resolved spray by 180 degrees for the intended hit response.
        // Both airborne droplets and the ballistic stain trace use this direction.
        Vector3 direction = -BloodHitDirection.Calculate(hit.HitDirection, hit.HitNormal, fallback, settings.reflectOffWound);
        Vector3 normal = hit.HitNormal.sqrMagnitude > 0.0001f ? hit.HitNormal.normalized : direction;
        Vector3 origin = hit.HitPoint + normal * 0.04f;
        int count = Mathf.Min(settings.dropletsPerHit, Mathf.Max(0, spray.main.maxParticles - spray.particleCount));
        for (int i = 0; i < count; i++)
        {
            Vector3 velocity = (direction + Random.insideUnitSphere * settings.coneSpread + Vector3.up * 0.12f).normalized *
                Random.Range(settings.speedRange.x, settings.speedRange.y);
            var emit = new ParticleSystem.EmitParams
            {
                position = origin, velocity = velocity, startColor = settings.sprayColor,
                startSize = Random.Range(settings.particleSizeRange.x, settings.particleSizeRange.y),
                startLifetime = Mathf.Max(0.1f, settings.sprayLifetime), applyShapeToPosition = false
            };
            spray.Emit(emit, 1);
        }
        // One additional ballistic trace guarantees a coherent larger floor/wall
        // splat among the smaller native particle collision marks. No per-drop raycasts.
        Vector3 launch = direction * ((settings.speedRange.x + settings.speedRange.y) * 0.5f) + Vector3.up * 0.5f;
        Vector3 previous = origin;
        bool landed = false;
        const int segments = 3;
        for (int i = 1; i <= segments && frameQueries < settings.surfaceQueriesPerFrame; i++)
        {
            float t = i * 0.3f;
            Vector3 point = origin + launch * t + Physics.gravity * (0.5f * t * t);
            frameQueries++;
            if (TryHitSurface(previous, point, out RaycastHit contact))
            {
                AddStain(contact.point, contact.normal, Random.Range(settings.stainSizeRange.x, settings.stainSizeRange.y), Time.time + t);
                landed = true;
                break;
            }
            previous = point;
        }
        if (!landed && frameQueries < settings.surfaceQueriesPerFrame)
        {
            Vector3 landing = origin + launch * 0.55f;
            landing.y = origin.y + 0.5f;
            frameQueries++;
            if (TryHitSurface(landing, landing + Vector3.down * 5, out RaycastHit floor))
                AddStain(floor.point, floor.normal, Random.Range(settings.stainSizeRange.x, settings.stainSizeRange.y), Time.time + 0.65f);
        }
    }

    private bool TryHitSurface(Vector3 from, Vector3 to, out RaycastHit contact)
    {
        contact = default;
        Vector3 delta = to - from;
        float distance = delta.magnitude;
        if (distance < 0.0001f) return false;
        int count = Physics.RaycastNonAlloc(from, delta / distance, hits, distance, environmentMask, QueryTriggerInteraction.Ignore);
        float best = float.PositiveInfinity;
        bool found = false;
        for (int i = 0; i < count; i++)
            if (hits[i].distance < best && hits[i].collider.GetComponentInParent<UnitBehavior>() == null)
            { contact = hits[i]; best = contact.distance; found = true; }
        return found;
    }

    public void ReceiveParticleCollisions(GameObject other)
    {
        if (settings == null || !settings.enableBlood || other == null || other.GetComponentInParent<UnitBehavior>() != null) return;
        ResetFrameBudget();
        if (frameStains >= settings.stainsPerFrame) return;
        int count = spray.GetCollisionEvents(other, collisions);
        for (int i = 0; i < count && frameStains < settings.stainsPerFrame; i++)
            AddStain(collisions[i].intersection, collisions[i].normal,
                Random.Range(settings.stainSizeRange.x, settings.stainSizeRange.y), Time.time);
    }

    private void AddStain(Vector3 point, Vector3 normal, float size, float born)
    {
        if (frameStains >= settings.stainsPerFrame || normal.sqrMagnitude < 0.0001f) return;
        int capacity = Mathf.Clamp(settings.maximumStains, 1, StainCapacity);
        // Coalesce nearby droplets instead of drawing many overlapping decals.
        for (int i = 1; i <= Mathf.Min(capacity, 8); i++)
        {
            var previous = stains[(nextStain - i + capacity) % capacity];
            if (previous.expires > Time.time && (previous.point - point).sqrMagnitude < 0.0144f) return;
        }
        frameStains++;
        normal.Normalize();
        Quaternion rotation = Quaternion.LookRotation(normal) * Quaternion.AngleAxis(Random.Range(0, 360), Vector3.forward);
        stains[nextStain % capacity] = new Stain
        {
            matrix = Matrix4x4.TRS(point, rotation, new Vector3(Mathf.Max(0.02f, size), Mathf.Max(0.02f, size), Mathf.Max(0.02f, settings.stainDepth))),
            point = point, born = born, expires = born + Mathf.Max(0.1f, settings.stainLifetime), seed = Random.value * 100
        };
        latestStainExpiry = Mathf.Max(latestStainExpiry, born + Mathf.Max(0.1f, settings.stainLifetime));
        nextStain = (nextStain + 1) % capacity;
    }

    private void RefreshCamera()
    {
        if ((viewCamera == null || !viewCamera.isActiveAndEnabled) && Time.unscaledTime >= nextCameraSearch)
        {
            viewCamera = Camera.main; nextCameraSearch = Time.unscaledTime + 1;
            if (viewCamera != null) viewCamera.GetUniversalAdditionalCameraData().requiresDepthTexture = true;
        }
    }

    private void LateUpdate()
    {
        if (settings == null || settings.stainMaterial == null || cube == null || !instancingSupported || Time.time >= latestStainExpiry) return;
        RefreshCamera();
        if (viewCamera == null || !viewCamera.isActiveAndEnabled) return;
        GeometryUtility.CalculateFrustumPlanes(viewCamera, frustum);
        int count = 0;
        float now = Time.time;
        int capacity = Mathf.Clamp(settings.maximumStains, 1, StainCapacity);
        for (int i = 0; i < capacity; i++)
        {
            var stain = stains[i];
            if (stain.expires <= now || stain.born > now ||
                !GeometryUtility.TestPlanesAABB(frustum, new Bounds(stain.point, Vector3.one * Mathf.Max(1, settings.stainSizeRange.y * 2)))) continue;
            drawInstances[count].objectToWorld = stain.matrix;
            drawData[count] = new Vector4(Mathf.Clamp01((stain.expires - now) / Mathf.Max(0.01f, settings.stainFadeDuration)), stain.seed, 0, 0);
            count++;
        }
        if (count == 0) return;
        properties.SetVectorArray(StainDataId, drawData);
        properties.SetColor(BloodTintId, settings.stainColor);
        var parameters = new RenderParams(settings.stainMaterial)
        {
            matProps = properties, camera = viewCamera, layer = 0,
            shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false,
            lightProbeUsage = LightProbeUsage.Off, motionVectorMode = MotionVectorGenerationMode.ForceNoMotion
        };
        Graphics.RenderMeshInstanced(parameters, cube, 0, drawInstances, count);
    }

    private static Mesh BuildCube()
    {
        var mesh = new Mesh { name = "Blood Stain Projection Cube", hideFlags = HideFlags.HideAndDontSave };
        mesh.vertices = new[] { new Vector3(-.5f,-.5f,-.5f), new Vector3(.5f,-.5f,-.5f), new Vector3(.5f,.5f,-.5f), new Vector3(-.5f,.5f,-.5f),
            new Vector3(-.5f,-.5f,.5f), new Vector3(.5f,-.5f,.5f), new Vector3(.5f,.5f,.5f), new Vector3(-.5f,.5f,.5f) };
        mesh.triangles = new[] { 0,2,1,0,3,2,4,5,6,4,6,7,0,1,5,0,5,4,3,7,6,3,6,2,0,4,7,0,7,3,1,2,6,1,6,5 };
        mesh.RecalculateBounds();
        return mesh;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single) { System.Array.Clear(stains, 0, stains.Length); spray.Clear(); nextStain = 0; latestStainExpiry = 0; }
        viewCamera = null; nextCameraSearch = 0;
    }
    private void OnApplicationQuit() => quitting = true;
    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (cube != null) Destroy(cube);
        if (instance == this) instance = null;
    }
}

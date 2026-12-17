using UnityEngine;
using UnityEngine.Rendering;
#if UNITY_EDITOR
using UnityEditor;
#endif

[ExecuteAlways]
[RequireComponent(typeof(ParticleSystem))]
public sealed class WaterfallFlow : MonoBehaviour
{
    [SerializeField, Min(0.1f)] private float dropHeight = 6f;
    [SerializeField, Min(0.1f)] private float streamWidth = 1.2f;
    [SerializeField, Range(0.1f, 1.5f)] private float baseWidthMultiplier = 0.82f;
    [SerializeField] private Vector2 impactOffset;
    [SerializeField, Range(0f, 0.95f)] private float bendStart = 0.2f;
    [SerializeField] private Material surfaceMaterial;
    [SerializeField] private Material particleMaterial;
    // Preserves the authored alignment on waterfalls that were originally built in world space.
    [SerializeField, HideInInspector] private Quaternion localFlowOrientation = Quaternion.identity;

    [Header("Waterfall Crest")]
    [SerializeField] private Vector3 crestDirection = Vector3.back;
    [SerializeField, Min(0.1f)] private float crestReach = 0.9f;
    [SerializeField, Min(0.1f)] private float crestRise = 0.9f;
    [SerializeField, Min(0f)] private float seaReach;
    [SerializeField, Min(0f)] private float seaDip = 0.15f;

    private GameObject surface;
    private Mesh mesh;
    private ParticleSystem foam;

    private void OnEnable()
    {
#if UNITY_EDITOR
        if (!Application.IsPlaying(gameObject))
        {
            QueuePreview();
            return;
        }
#endif
        ApplyFlow(true);
    }

    private void OnDisable()
    {
#if UNITY_EDITOR
        EditorApplication.delayCall -= RefreshPreview;
#endif
        if (foam != null)
            foam.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        Release(surface);
        Release(mesh);
        surface = null;
        mesh = null;
        foam = null;
    }

    private static void Release(Object instance)
    {
        if (instance == null)
            return;

        if (Application.isPlaying)
            Destroy(instance);
        else
            DestroyImmediate(instance);
    }

#if UNITY_EDITOR
    private void OnValidate() => QueuePreview();

    private void QueuePreview()
    {
        EditorApplication.delayCall -= RefreshPreview;
        EditorApplication.delayCall += RefreshPreview;
    }

    private void RefreshPreview()
    {
        if (this == null || !isActiveAndEnabled || !gameObject.scene.IsValid() || !gameObject.scene.isLoaded)
            return;

        bool playing = Application.IsPlaying(gameObject);
        if (!playing && EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        ApplyFlow(playing);
        SceneView.RepaintAll();
    }
#endif

    private void ApplyFlow(bool playing)
    {
        ParticleSystem legacyStream = GetComponent<ParticleSystem>();
        Material foamMaterial = particleMaterial != null ? particleMaterial :
            legacyStream.GetComponent<ParticleSystemRenderer>().sharedMaterial;
        StopLegacyEmitter(legacyStream);

        Vector3 direction = Vector3.ProjectOnPlane(crestDirection, Vector3.up).normalized;
        if (direction == Vector3.zero)
            direction = Vector3.back;

        Vector3 across = Vector3.Cross(direction, Vector3.up);
        Vector3 impact = new Vector3(impactOffset.x, -dropHeight, impactOffset.y);
        Quaternion flowOrientation = transform.rotation * localFlowOrientation;
        BuildSurface(direction, across, impact, flowOrientation);
        ConfigureFoam(across, impact, flowOrientation, foamMaterial, playing);
    }

    private static void StopLegacyEmitter(ParticleSystem emitter)
    {
        emitter.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = emitter.main;
        main.playOnAwake = false;
    }

    private void BuildSurface(Vector3 direction, Vector3 across, Vector3 impact, Quaternion flowOrientation)
    {
        if (surface == null)
        {
            surface = new GameObject("Waterfall Surface") { hideFlags = HideFlags.HideAndDontSave };
            surface.transform.SetParent(transform, false);
            mesh = new Mesh { name = "Waterfall Surface", hideFlags = HideFlags.HideAndDontSave };
            surface.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = surface.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        surface.layer = gameObject.layer;
        surface.GetComponent<MeshRenderer>().sharedMaterial = surfaceMaterial != null ? surfaceMaterial :
            Resources.Load<Material>("Stylized Waterfall");

        const int columns = 16;
        const int crestRows = 16;
        const int fallRows = 40;
        int seaRows = seaReach > 0f ? 12 : 0;
        int lipRow = seaRows + crestRows;
        int rows = lipRow + fallRows;
        int stride = columns + 1;
        var vertices = new Vector3[(rows + 1) * stride];
        var uv = new Vector2[vertices.Length];
        var surfaceData = new Vector4[vertices.Length];
        var indices = new int[rows * columns * 6];
        float distance = 0f;
        Vector3 previous = Vector3.zero;

        for (int row = 0; row <= rows; row++)
        {
            float fall = Mathf.Max(0, row - lipRow) / (float)fallRows;
            Vector3 center;
            Vector3 face = direction;
            float crestHighlight = 0f;
            float profile = 1f;
            if (row < seaRows)
            {
                float approach = row / (float)seaRows;
                float blend = Mathf.SmoothStep(0f, 1f, approach);
                center = -direction * (crestReach + seaReach * (1f - approach)) +
                    Vector3.up * (crestRise - seaDip * (1f - blend));
                face = Vector3.up;
                profile = blend;
            }
            else if (row <= lipRow)
            {
                float angle = (row - seaRows) / (float)crestRows * Mathf.PI * 0.5f;
                float forward = Mathf.Sin(angle);
                float up = Mathf.Cos(angle);
                center = -direction * (crestReach * (1f - forward)) + Vector3.up * (crestRise * up);
                // Rotate the cross-section from the upstream surface into the falling sheet.
                face = (direction * (crestRise * forward) + Vector3.up * (crestReach * up)).normalized;
                crestHighlight = 4f * forward * forward * up * up;
            }
            else
            {
                float bend = Mathf.InverseLerp(bendStart, 1f, fall);
                center = Vector3.down * (dropHeight * fall) +
                    new Vector3(impact.x, 0f, impact.z) * (bend * bend);
            }

            if (row > 0)
                distance += Vector3.Distance(previous, center);
            previous = center;
            float width = streamWidth * Mathf.Lerp(1f, baseWidthMultiplier, fall);
            for (int column = 0; column <= columns; column++)
            {
                float u = column / (float)columns;
                float edge = u * 2f - 1f;
                float ripple = Mathf.Sin(fall * 16f + u * 4f) * fall * (1f - fall);
                Vector3 offset = center + across * (edge * width * (0.5f + 0.055f * ripple)) +
                    face * (profile * width * (0.045f * (1f - edge * edge) + 0.012f * Mathf.Sin(u * 25f + fall * 8f)));
                int index = row * stride + column;
                vertices[index] = transform.InverseTransformVector(flowOrientation * offset);
                uv[index] = new Vector2(u, distance);
                surfaceData[index] = new Vector4(crestHighlight, distance, 0f, width);

                if (row == 0 || column == columns)
                    continue;

                int start = ((row - 1) * columns + column) * 6;
                indices[start] = index - stride;
                indices[start + 1] = index;
                indices[start + 2] = index - stride + 1;
                indices[start + 3] = index - stride + 1;
                indices[start + 4] = index;
                indices[start + 5] = index + 1;
            }
        }

        for (int i = 0; i < uv.Length; i++)
        {
            surfaceData[i].z = distance - surfaceData[i].y;
            uv[i].y /= distance;
        }

        mesh.Clear();
        mesh.vertices = vertices;
        mesh.uv = uv;
        mesh.SetUVs(1, surfaceData);
        mesh.triangles = indices;
        mesh.RecalculateBounds();
    }

    private void ConfigureFoam(Vector3 across, Vector3 impact, Quaternion flowOrientation, Material material, bool playing)
    {
        Transform authoredSpray = transform.Find("Waterfall Spray");
        if (authoredSpray != null && authoredSpray.TryGetComponent(out ParticleSystem authoredFoam))
        {
            if (foam != null && foam.transform.parent == surface.transform)
                Release(foam.gameObject);
            foam = authoredFoam;
        }
        else
        {
            if (foam == null || foam.transform.parent != surface.transform)
            {
                var emitter = new GameObject("Waterfall Spray") { hideFlags = HideFlags.HideAndDontSave };
                emitter.transform.SetParent(surface.transform, false);
                foam = emitter.AddComponent<ParticleSystem>();
            }

            foam.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            ConfigureGeneratedFoam(across, impact, flowOrientation, material);
        }

        if (!foam.gameObject.activeInHierarchy)
            return;

        if (playing)
            foam.Play(false);
        else
            foam.Simulate(1.3f, false, true);
    }

    private void ConfigureGeneratedFoam(Vector3 across, Vector3 impact, Quaternion flowOrientation, Material material)
    {
        foam.transform.SetPositionAndRotation(transform.position + flowOrientation * impact,
            flowOrientation * Quaternion.LookRotation(Vector3.Cross(across, Vector3.up)));
        float width = streamWidth * baseWidthMultiplier;
        float size = Mathf.Clamp(width * 0.25f, 0.25f, 1.5f);

        var main = foam.main;
        main.loop = true;
        main.playOnAwake = false;
        main.startDelay = 0f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 1.3f);
        main.startSpeed = 0f;
        main.startSize3D = false;
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.25f, size);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.43f, 0.8f, 0.87f),
            new Color(0.91f, 0.99f, 1f));
        main.gravityModifier = 0.16f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Local;
        main.maxParticles = 256;

        var emission = foam.emission;
        emission.enabled = true;
        emission.rateOverTime = Mathf.Clamp(width * 26f, 32f, 160f);
        emission.rateOverDistance = 0f;
        emission.SetBursts(System.Array.Empty<ParticleSystem.Burst>());

        var shape = foam.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.position = Vector3.zero;
        shape.rotation = Vector3.zero;
        shape.scale = new Vector3(width, size * 0.14f, size * 0.5f);

        var velocity = foam.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.Local;
        velocity.x = new ParticleSystem.MinMaxCurve(-size, size);
        velocity.y = new ParticleSystem.MinMaxCurve(size * 0.65f, size * 2.2f);
        velocity.z = new ParticleSystem.MinMaxCurve(-size, size);

        var fade = new Gradient();
        fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.85f, 0.16f),
                new GradientAlphaKey(0.4f, 0.55f), new GradientAlphaKey(0f, 1f) });
        var color = foam.colorOverLifetime;
        color.enabled = true;
        color.color = fade;

        var renderer = foam.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.SetActiveVertexStreams(new System.Collections.Generic.List<ParticleSystemVertexStream>
        {
            ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV
        });
    }
}

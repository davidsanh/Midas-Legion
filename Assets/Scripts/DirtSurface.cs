using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Unity.AI.Navigation;

/// <summary>An editable ground overlay shared by dirt and grass. A distance field fades its polygon boundary.</summary>
[ExecuteAlways]
[DisallowMultipleComponent]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
[RequireComponent(typeof(NavMeshModifier))]
public sealed class DirtSurface : MonoBehaviour
{
    [Tooltip("Local X/Z perimeter points. Concave shapes are supported; crossing edges are not.")]
    [SerializeField] private List<Vector2> boundary = new List<Vector2>
    {
        new Vector2(-1.7f,-1.3f), new Vector2(1.4f,-1.5f), new Vector2(1.7f,0.7f),
        new Vector2(0.6f,1.5f), new Vector2(-1.5f,1.4f)
    };
    [Header("Placement")]
    public GroundrockPlatform platform;
    public bool followPlatformHeight = true;
    [Tooltip("World-space height offset from the platform. Bottom Texture allows negative values to lower it into the terrain.")]
    public float heightOffset = 0.015f;
    [HideInInspector] public bool isBottomSurface;
    [Tooltip("How far the Bottom Texture extends outward from its editable border, in local units.")]
    [Min(0.01f)] public float borderWidth = 0.8f;
    [Tooltip("Small inward overlap to hide gaps where the platform meets its Bottom Texture.")]
    [Min(0.001f)] public float innerOverlap = 0.3f;
    [Tooltip("Local surface Y when no platform is assigned, or following is disabled.")]
    public float surfaceHeight = 0.615f;
    [Header("Surface")]
    [Tooltip("Local units per seamless texture repeat.")]
    [Min(0.01f)] public float textureScale = 1f;
    [InspectorName("Surface Material")] public Material dirtMaterial;
    [Tooltip("Changes the irregular border pattern without changing the outline or the shared material.")]
    public int borderSeed;
    [Header("Transparency")]
    [Tooltip("Per-patch opacity, multiplied by the material opacity and the border fade.")]
    [Range(0, 1)] public float opacity = 1f;
    [Tooltip("Optional fade-out during gameplay, measured from when this surface is enabled. Zero keeps it permanent.")]
    [Min(0)] public float fadeOutDuration;
    [Min(0)] public float fadeOutDelay;
    [Tooltip("Border fade precision. 128 suits typical platforms; use 256 for larger or narrower patches.")]
    [Range(32,256)] public int distanceResolution = 128;
    public bool autoRebuild = true;
    [HideInInspector] public int targetOutlineVertices = 4;

    public IReadOnlyList<Vector2> Boundary => boundary;
    public string ValidationMessage { get; private set; }
    public float LocalHeight => platform != null && followPlatformHeight
        ? transform.InverseTransformPoint(platform.transform.TransformPoint(Vector3.up * (isBottomSurface ? platform.bottomHeight : platform.topHeight))
            + platform.transform.up * heightOffset).y : surfaceHeight;
    private Mesh generatedMesh;
    private Texture2D distanceTexture;
    private MaterialPropertyBlock properties;
    private bool rebuildRequested;
    private float lastHeight;
    private float enabledTime;
    private float lastOpacity = -1;
    private bool hiddenByOpacity;
    private MeshRenderer surfaceRenderer;
    private List<Vector2> builtBoundary, builtOutline, distanceOutline;
    private readonly List<Vector3> meshVertices = new List<Vector3>();
    private float builtTextureScale, builtBorderWidth, distanceExpansion;
    private bool builtBottomSurface;
    private int builtDistanceResolution;
    private Vector4 distanceBounds;
    private static readonly int DistanceId = Shader.PropertyToID("_DirtDistanceTex");
    private static readonly int BoundsId = Shader.PropertyToID("_DirtDistanceBounds");
    private string MeshName => "Dirt Surface (Generated " + GetInstanceID() + ")";
    private string TextureName => "Dirt Distance (Generated " + GetInstanceID() + ")";

    private void OnEnable()
    {
        enabledTime = Time.time;
        lastOpacity = -1;
        Rebuild();
    }
    private void OnValidate() => rebuildRequested = true;
    private void Update()
    {
        if (autoRebuild && (rebuildRequested || !Mathf.Approximately(lastHeight, LocalHeight))) Rebuild();
        UpdateOpacity();
    }
    private void OnDestroy()
    {
        Release(generatedMesh);
        Release(distanceTexture);
    }
    private void OnDisable()
    {
        if (hiddenByOpacity && surfaceRenderer != null) surfaceRenderer.forceRenderingOff = false;
        hiddenByOpacity = false;
        lastOpacity = -1;
    }
    private static void Release(UnityEngine.Object resource)
    {
        if (resource == null) return;
        if (Application.isPlaying) Destroy(resource); else DestroyImmediate(resource);
    }

    public bool SetBoundary(IReadOnlyList<Vector2> points)
    {
        if (points == null) throw new ArgumentNullException(nameof(points));
        boundary = new List<Vector2>(points.Count);
        for (int i = 0; i < points.Count; i++) boundary.Add(points[i]);
        return Rebuild();
    }

    /// <summary>Attach as a separate, upright child. Copying is explicit so subsequent edits stay independent.</summary>
    public bool AttachToPlatform(GroundrockPlatform source, bool copyOutline = true)
    {
        if (source == null) throw new ArgumentNullException(nameof(source));
        if (source.gameObject == gameObject) throw new ArgumentException("Dirt must be a separate child object.", nameof(source));
        platform = source;
        followPlatformHeight = true;
        transform.SetParent(source.transform, false);
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;
        transform.localScale = Vector3.one;
        return copyOutline ? SetBoundary(source.Boundary) : Rebuild();
    }

    public bool CopyPlatformOutline()
    {
        if (platform == null) return false;
        var points = new List<Vector2>();
        foreach (Vector2 p in platform.Boundary)
        {
            Vector3 local = transform.InverseTransformPoint(platform.transform.TransformPoint(new Vector3(p.x, isBottomSurface ? platform.bottomHeight : platform.topHeight, p.y)));
            points.Add(new Vector2(local.x, local.z));
        }
        return SetBoundary(points);
    }

    public static DirtSurface Create(GroundrockPlatform source, Material material)
    {
        if (source == null) throw new ArgumentNullException(nameof(source));
        var instance = new GameObject("Dirt Surface");
        var dirt = instance.AddComponent<DirtSurface>();
        dirt.dirtMaterial = material;
        if (dirt.AttachToPlatform(source)) return dirt;
        string error = dirt.ValidationMessage;
        Release(instance);
        throw new ArgumentException(error, nameof(source));
    }

    public bool Rebuild()
    {
        rebuildRequested = false;
        if (GetComponent<GroundrockPlatform>() != null)
            return Invalid("Dirt Surface must be on a separate child object, not on the rock object's MeshFilter.");
        var filter = GetComponent<MeshFilter>();
        var renderer = GetComponent<MeshRenderer>();
        if (filter == null || renderer == null) return false;
        surfaceRenderer = renderer;
        float height = LocalHeight;
        // Moving a platform or editing transparency must not retriangulate its
        // overlays or rebuild their O(resolution squared * edges) distance fields.
        if (generatedMesh != null && ValidationMessage == null && Finite(height) &&
            Finite(heightOffset) && (isBottomSurface || heightOffset >= 0) &&
            (!isBottomSurface || (Finite(innerOverlap) && innerOverlap > 0)) &&
            SameOutline(boundary, builtBoundary) && builtTextureScale == textureScale &&
            builtBottomSurface == isBottomSurface && (!isBottomSurface || builtBorderWidth == borderWidth))
        {
            if (!Mathf.Approximately(lastHeight, height))
            {
                for (int i = 0; i < meshVertices.Count; i++)
                {
                    Vector3 vertex = meshVertices[i]; vertex.y = height; meshVertices[i] = vertex;
                }
                generatedMesh.SetVertices(meshVertices);
                generatedMesh.RecalculateBounds();
                lastHeight = height;
            }
            if (dirtMaterial != null && renderer.sharedMaterial != dirtMaterial) renderer.sharedMaterial = dirtMaterial;
            BuildDistanceField(builtOutline, renderer);
            UpdateOpacity();
            return true;
        }
        var navigation = GetComponent<NavMeshModifier>();
        if (navigation != null) { navigation.ignoreFromBuild = true; navigation.applyToChildren = false; }
        if (generatedMesh == null && filter.sharedMesh != null && filter.sharedMesh.name == MeshName &&
            (filter.sharedMesh.hideFlags & HideFlags.DontSave) == HideFlags.DontSave)
            generatedMesh = filter.sharedMesh;
        if (generatedMesh == null) generatedMesh = new Mesh { name = MeshName, hideFlags = HideFlags.HideAndDontSave };
        generatedMesh.Clear();
        filter.sharedMesh = generatedMesh;
        var outline = boundary == null ? new List<Vector2>() : new List<Vector2>(boundary);
        if (!Finite(textureScale) || textureScale <= 0 || !Finite(LocalHeight) || !Finite(heightOffset) || (!isBottomSurface && heightOffset < 0))
            return Invalid("Texture scale must be positive and placement values must be finite. Upper surfaces require a nonnegative height offset.");
        if (isBottomSurface && (!Finite(borderWidth) || borderWidth <= 0 || !Finite(innerOverlap) || innerOverlap <= 0))
            return Invalid("Bottom border width and inner overlap must be positive and finite.");
        if (!GroundrockPlatform.ValidateOutline(outline, out double epsilon, out string error)) return Invalid(error);
        double area = 0;
        for (int i = 1; i + 1 < outline.Count; i++)
            area += ((double)outline[i].x-outline[0].x)*(outline[i+1].y-outline[0].y) -
                    ((double)outline[i].y-outline[0].y)*(outline[i+1].x-outline[0].x);
        if (area < 0) outline.Reverse();
        if (!GroundrockPlatform.Triangulate(outline, epsilon, out var triangles)) return Invalid("The dirt outline cannot be triangulated.");
        var vertices = meshVertices;
        vertices.Clear();
        var uv = new List<Vector2>();
        lastHeight = LocalHeight;
        var meshOutline = outline;
        if (isBottomSurface)
        {
            // A four-vertex carrier covers the apron. The original outline's signed
            // distance clips it into a border band, including concave corners.
            Vector2 min = outline[0], max = outline[0];
            foreach (Vector2 p in outline) { min = Vector2.Min(min, p); max = Vector2.Max(max, p); }
            min -= Vector2.one * borderWidth; max += Vector2.one * borderWidth;
            meshOutline = new List<Vector2> { min, new Vector2(max.x, min.y), max, new Vector2(min.x, max.y) };
            triangles = new List<int> { 0, 2, 1, 0, 3, 2 };
        }
        foreach (Vector2 point in meshOutline)
        {
            vertices.Add(new Vector3(point.x, lastHeight, point.y));
            uv.Add(point / textureScale);
        }
        generatedMesh.SetVertices(vertices);
        generatedMesh.SetUVs(0, uv);
        generatedMesh.SetTriangles(triangles, 0);
        generatedMesh.RecalculateNormals();
        generatedMesh.RecalculateTangents();
        generatedMesh.RecalculateBounds();
        if (dirtMaterial != null) renderer.sharedMaterial = dirtMaterial;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = true;
        BuildDistanceField(outline, renderer);
        builtBoundary = boundary == null ? null : new List<Vector2>(boundary);
        builtOutline = outline;
        builtTextureScale = textureScale;
        builtBorderWidth = borderWidth;
        builtBottomSurface = isBottomSurface;
        lastOpacity = -1;
        UpdateOpacity();
        ValidationMessage = null;
        return true;
    }

    private void BuildDistanceField(List<Vector2> outline, MeshRenderer renderer)
    {
        if (properties == null) properties = new MaterialPropertyBlock();
        renderer.GetPropertyBlock(properties);
        if (distanceTexture == null && properties.GetTexture(DistanceId) is Texture2D previous &&
            previous.name == TextureName && (previous.hideFlags & HideFlags.DontSave) == HideFlags.DontSave)
            distanceTexture = previous;
        int size = Mathf.Clamp(distanceResolution, 32, 256);
        if (distanceTexture != null && distanceTexture.width != size) { Release(distanceTexture); distanceTexture = null; }
        if (distanceTexture == null)
        {
            distanceTexture = new Texture2D(size, size, TextureFormat.RFloat, false, true)
            { name = TextureName, hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            builtDistanceResolution = 0;
        }
        float expansion = isBottomSurface ? borderWidth : 0;
        if (builtDistanceResolution != size || distanceExpansion != expansion || !SameOutline(outline, distanceOutline))
        {
            Vector2 min = outline[0], max = outline[0];
            foreach (Vector2 p in outline) { min = Vector2.Min(min,p); max = Vector2.Max(max,p); }
            if (isBottomSurface) { min -= Vector2.one * borderWidth; max += Vector2.one * borderWidth; }
            Vector2 padding = (max-min) * (2f / (size-4));
            min -= padding; max += padding;
            Vector2 span = max-min;
            // Write directly into the texture's CPU storage, avoiding a large managed
            // allocation and copy on every outline edit.
            var pixels = distanceTexture.GetRawTextureData<float>();
            var starts = new Vector2[outline.Count];
            var edges = new Vector2[outline.Count];
            var inverseLengths = new float[outline.Count];
            var inverseY = new float[outline.Count];
            for (int i = 0; i < outline.Count; i++)
            {
                starts[i] = outline[i];
                edges[i] = outline[(i + 1) % outline.Count] - outline[i];
                inverseLengths[i] = 1f / edges[i].sqrMagnitude;
                inverseY[i] = edges[i].y != 0 ? 1f / edges[i].y : 0;
            }
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    Vector2 point = min + Vector2.Scale(span, new Vector2((x+0.5f)/size, (y+0.5f)/size));
                    float distanceSquared = float.PositiveInfinity;
                    bool inside = false;
                    for (int i = 0; i < outline.Count; i++)
                    {
                        Vector2 a = starts[i], edge = edges[i], b = a + edge;
                        float t = Mathf.Clamp01(Vector2.Dot(point-a, edge) * inverseLengths[i]);
                        distanceSquared = Mathf.Min(distanceSquared, (point-a-edge*t).sqrMagnitude);
                        if ((a.y > point.y) != (b.y > point.y) && point.x < edge.x*(point.y-a.y)*inverseY[i]+a.x)
                            inside = !inside;
                    }
                    pixels[y*size+x] = Mathf.Sqrt(distanceSquared) * (inside ? 1 : -1);
                }
            distanceTexture.Apply(false,false);
            distanceBounds = new Vector4(min.x,min.y,span.x,span.y);
            builtDistanceResolution = size;
            distanceExpansion = expansion;
            distanceOutline = new List<Vector2>(outline);
        }
        properties.SetTexture(DistanceId,distanceTexture);
        properties.SetVector(BoundsId,distanceBounds);
        properties.SetVector("_BottomBorder", new Vector4(isBottomSurface ? 1 : 0, borderWidth, innerOverlap, 0));
        // Stable per-patch variation; avoid changing Unity's global random state.
        uint seed = unchecked((uint)borderSeed * 747796405u + 2891336453u);
        properties.SetVector("_EdgeNoiseOffset", borderSeed == 0 ? Vector4.zero :
            new Vector4((seed & 65535u) / 257f, (seed >> 16) / 257f, 0, 0));
        renderer.SetPropertyBlock(properties);
    }

    private static bool SameOutline(List<Vector2> a, List<Vector2> b)
    {
        if (a == null || b == null || a.Count != b.Count) return false;
        for (int i = 0; i < a.Count; i++)
            if (a[i].x != b[i].x || a[i].y != b[i].y) return false;
        return true;
    }

    private void UpdateOpacity()
    {
        if (surfaceRenderer == null) return;
        float alpha = Mathf.Clamp01(opacity);
        if (Application.isPlaying && fadeOutDuration > 0)
        {
            float t = Mathf.Clamp01((Time.time - enabledTime - Mathf.Max(0, fadeOutDelay)) / fadeOutDuration);
            alpha *= 1f - Mathf.SmoothStep(0, 1, t);
        }
        if (Mathf.Approximately(alpha, lastOpacity)) return;
        if (alpha <= 0 && !surfaceRenderer.forceRenderingOff)
        {
            surfaceRenderer.forceRenderingOff = true;
            hiddenByOpacity = true;
        }
        else if (alpha > 0 && hiddenByOpacity)
        {
            surfaceRenderer.forceRenderingOff = false;
            hiddenByOpacity = false;
        }
        if (properties == null) properties = new MaterialPropertyBlock();
        surfaceRenderer.GetPropertyBlock(properties);
        properties.SetFloat("_SurfaceOpacity", alpha);
        surfaceRenderer.SetPropertyBlock(properties);
        lastOpacity = alpha;
    }

    private bool Invalid(string message) { ValidationMessage = message; return false; }
    private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
}

using System;
using System.Collections.Generic;
using UnityEngine;
using Unity.AI.Navigation;

/// <summary>A flat polygon platform with optional faceted rock borders, editable or generated at runtime.</summary>
[ExecuteAlways]
[DisallowMultipleComponent]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider))]
[RequireComponent(typeof(NavMeshModifier))]
public sealed class GroundrockPlatform : MonoBehaviour
{
    [Tooltip("Boundary points in local X/Z coordinates, ordered around the perimeter. Concave shapes are supported; crossing edges are not.")]
    [SerializeField] private List<Vector2> boundary = new List<Vector2>
    {
        new Vector2(-2, -2), new Vector2(2, -2), new Vector2(2, 2), new Vector2(-2, 2)
    };
    [Tooltip("Local Y of the top surface, relative to this object's position.")]
    public float topHeight = 0.6f;
    [Tooltip("Local Y where the border walls end. Place this at, or slightly below, the ground.")]
    public float bottomHeight;
    public bool closeBottom = true;
    public bool generateCollider = true;
    public bool autoRebuild = true;
    [HideInInspector] public int targetOutlineVertices = 4;
    [Header("Textures and Materials")]
    [Tooltip("Local units per texture repeat on the flat top and upper bevel.")]
    [Min(0.01f)] public float textureScale = 1f;
    [InspectorName("Base Texture")] public Material topMaterial;
    public Material sideMaterial;

    [Header("Stylized Rock Borders")]
    public bool stylizedEdges = true;
    [Min(0f)] public float bevelWidth = 0.2f;
    [Min(0f)] public float bevelDepth = 0.17f;
    [Range(0f, 1f)] public float bevelVariation = 0.55f;
    [Tooltip("Approximate length of each rock facet in local units. Smaller values add detail.")]
    [Min(0.05f)] public float facetSize = 0.65f;
    [Min(0f)] public float edgeRoughness = 0.08f;
    [Min(0f)] public float sideRoughness = 0.08f;
    [Min(0f)] public float bottomInset = 0.1f;
    [Min(0.01f)] public float sideTextureScale = 0.8f;
    public int rockSeed = 12345;

    public IReadOnlyList<Vector2> Boundary => boundary;
    public string ValidationMessage { get; private set; }
    private Mesh generatedMesh;
    private bool rebuildRequested;

    private string MeshName => "Groundrock Platform (Generated " + GetInstanceID() + ")";

    private void OnEnable() => Rebuild();
    // Defer changes requested by serialization: mesh/collider updates are unsafe inside OnValidate.
    private void OnValidate() => rebuildRequested = true;
    private void Update()
    {
        if (rebuildRequested && autoRebuild) Rebuild();
    }
    private void OnDestroy()
    {
        if (generatedMesh == null) return;
        if (Application.isPlaying) Destroy(generatedMesh);
        else DestroyImmediate(generatedMesh);
    }

    public bool SetBoundary(IReadOnlyList<Vector2> points)
    {
        if (points == null) throw new ArgumentNullException(nameof(points));
        boundary = new List<Vector2>(points.Count);
        for (int i = 0; i < points.Count; i++) boundary.Add(points[i]);
        return Rebuild();
    }

    /// <summary>Create a platform at world position using a local X/Z perimeter.</summary>
    public static GroundrockPlatform Create(Vector3 position, IReadOnlyList<Vector2> points,
        float height = 0.6f, float baseHeight = 0f, Material top = null, Material sides = null)
    {
        var instance = new GameObject("Groundrock Platform");
        instance.transform.position = position;
        var platform = instance.AddComponent<GroundrockPlatform>();
        platform.topHeight = height;
        platform.bottomHeight = baseHeight;
        platform.topMaterial = top;
        platform.sideMaterial = sides;
        try
        {
            if (!platform.SetBoundary(points)) throw new ArgumentException(platform.ValidationMessage, nameof(points));
            return platform;
        }
        catch
        {
            if (Application.isPlaying) Destroy(instance);
            else DestroyImmediate(instance);
            throw;
        }
    }

    public bool Rebuild()
    {
        rebuildRequested = false;
        var filter = GetComponent<MeshFilter>();
        var collider = GetComponent<MeshCollider>();
        if (filter == null || collider == null) return false;
        var navigation = GetComponent<NavMeshModifier>();
        if (navigation != null)
        {
            navigation.ignoreFromBuild = false;
            navigation.applyToChildren = false;
            navigation.overrideArea = true;
            navigation.area = 0;
        }
        // Reuse only this component's own transient mesh across script reloads.
        // Duplicated objects get a different instance ID and therefore their own mesh.
        if (generatedMesh == null && filter.sharedMesh != null && filter.sharedMesh.name == MeshName &&
            (filter.sharedMesh.hideFlags & HideFlags.DontSave) == HideFlags.DontSave)
            generatedMesh = filter.sharedMesh;
        if (generatedMesh == null)
            generatedMesh = new Mesh { name = MeshName, hideFlags = HideFlags.HideAndDontSave };

        collider.sharedMesh = null;
        generatedMesh.Clear();
        filter.sharedMesh = generatedMesh;
        collider.enabled = generateCollider;
        var outline = boundary == null ? new List<Vector2>() : new List<Vector2>(boundary);
        if (!IsFinite(topHeight) || !IsFinite(bottomHeight) || topHeight <= bottomHeight + 0.0001f)
            return Invalid("Top Height must be above Bottom Height.");
        if (!IsFinite(textureScale) || textureScale <= 0)
            return Invalid("Texture Scale must be greater than zero.");
        if (!ValidateOutline(outline, out double epsilon, out string error)) return Invalid(error);

        double area = SignedArea(outline);
        if (area < 0) outline.Reverse();
        if (stylizedEdges)
        {
            if (!GroundrockRockGeometry.Build(this, outline, generatedMesh, out string rockError))
            {
                generatedMesh.Clear();
                return Invalid(rockError);
            }
        }
        else
        {
            if (!Triangulate(outline, epsilon, out var topTriangles))
                return Invalid("The boundary cannot be triangulated. Remove overlapping or very closely spaced points.");

            int count = outline.Count;
            var vertices = new List<Vector3>(count * 6);
            var uv = new List<Vector2>(count * 6);
            var sideTriangles = new List<int>(count * 6 + topTriangles.Count);
            for (int i = 0; i < count; i++)
            {
                vertices.Add(new Vector3(outline[i].x, topHeight, outline[i].y));
                uv.Add(outline[i] / textureScale);
            }
            float distance = 0;
            float wallHeight = (topHeight - bottomHeight) / textureScale;
            for (int i = 0; i < count; i++)
            {
                Vector2 a = outline[i], b = outline[(i + 1) % count];
                int start = vertices.Count;
                float nextDistance = distance + Vector2.Distance(a, b) / textureScale;
                vertices.Add(new Vector3(a.x, topHeight, a.y));
                vertices.Add(new Vector3(b.x, topHeight, b.y));
                vertices.Add(new Vector3(a.x, bottomHeight, a.y));
                vertices.Add(new Vector3(b.x, bottomHeight, b.y));
                uv.Add(new Vector2(distance, wallHeight));
                uv.Add(new Vector2(nextDistance, wallHeight));
                uv.Add(new Vector2(distance, 0));
                uv.Add(new Vector2(nextDistance, 0));
                sideTriangles.AddRange(new[] { start, start + 1, start + 2, start + 1, start + 3, start + 2 });
                distance = nextDistance;
            }
            if (closeBottom)
            {
                int start = vertices.Count;
                foreach (Vector2 p in outline)
                {
                    vertices.Add(new Vector3(p.x, bottomHeight, p.y));
                    uv.Add(p / textureScale);
                }
                for (int i = 0; i < topTriangles.Count; i += 3)
                    sideTriangles.AddRange(new[] { start + topTriangles[i], start + topTriangles[i + 2], start + topTriangles[i + 1] });
            }
            generatedMesh.SetVertices(vertices);
            generatedMesh.SetUVs(0, uv);
            generatedMesh.subMeshCount = 2;
            generatedMesh.SetTriangles(topTriangles, 0);
            generatedMesh.SetTriangles(sideTriangles, 1);
        }
        generatedMesh.RecalculateNormals();
        generatedMesh.RecalculateTangents();
        generatedMesh.RecalculateBounds();
        // Keep artist-assigned renderer materials if component overrides are not provided.
        var renderer = GetComponent<MeshRenderer>();
        var previous = renderer.sharedMaterials;
        Material top = topMaterial != null ? topMaterial : (previous.Length > 0 ? previous[0] : null);
        Material side = sideMaterial != null ? sideMaterial : (previous.Length > 1 ? previous[1] : top);
        renderer.sharedMaterials = new[] { top, side };
        if (generateCollider) collider.sharedMesh = generatedMesh;
        ValidationMessage = null;
        return true;
    }

    private bool Invalid(string message) { ValidationMessage = message; return false; }
    private static bool IsFinite(float f) => !float.IsNaN(f) && !float.IsInfinity(f);
    private static double Cross(Vector2 a, Vector2 b, Vector2 c) =>
        ((double)b.x - a.x) * ((double)c.y - a.y) - ((double)b.y - a.y) * ((double)c.x - a.x);
    private static double SignedArea(List<Vector2> points)
    {
        double sum = 0;
        for (int i = 1; i + 1 < points.Count; i++) sum += Cross(points[0], points[i], points[i + 1]);
        return sum * 0.5;
    }

    internal static bool ValidateOutline(List<Vector2> p, out double epsilon, out string error, int maxPoints = 512)
    {
        epsilon = 1e-10;
        error = null;
        if (p.Count < 3 || p.Count > maxPoints) { error = $"Use between 3 and {maxPoints} boundary points."; return false; }
        Vector2 min = p[0], max = p[0];
        foreach (Vector2 point in p)
        {
            if (!IsFinite(point.x) || !IsFinite(point.y)) { error = "Boundary points must have finite coordinates."; return false; }
            min = Vector2.Min(min, point); max = Vector2.Max(max, point);
        }
        double extent = Math.Max(max.x - min.x, max.y - min.y);
        epsilon = Math.Max(1e-10, extent * extent * 1e-8);
        double pointTolerance = Math.Max(1e-12, extent * extent * 1e-12);
        for (int i = 0; i < p.Count; i++)
        {
            for (int j = i + 1; j < p.Count; j++)
                if ((p[i] - p[j]).sqrMagnitude <= pointTolerance)
                { error = "Two boundary points overlap. Move or remove one of them."; return false; }
            Vector2 prev = p[(i + p.Count - 1) % p.Count], next = p[(i + 1) % p.Count];
            if (Math.Abs(Cross(prev, p[i], next)) <= epsilon && Vector2.Dot(prev - p[i], next - p[i]) > 0)
            { error = "An edge folds back over its neighbor."; return false; }
            for (int j = i + 1; j < p.Count; j++)
            {
                int aNext = (i + 1) % p.Count, bNext = (j + 1) % p.Count;
                if (aNext == j || bNext == i) continue;
                if (SegmentsIntersect(p[i], p[aNext], p[j], p[bNext], epsilon))
                { error = "Boundary edges cross or touch. Drag points to make a simple outline."; return false; }
            }
        }
        if (Math.Abs(SignedArea(p)) <= epsilon) { error = "The platform must have a nonzero surface area."; return false; }
        return true;
    }

    private static bool SegmentsIntersect(Vector2 a, Vector2 b, Vector2 c, Vector2 d, double epsilon)
    {
        double abC = Cross(a, b, c), abD = Cross(a, b, d), cdA = Cross(c, d, a), cdB = Cross(c, d, b);
        if (((abC > epsilon && abD < -epsilon) || (abC < -epsilon && abD > epsilon)) &&
            ((cdA > epsilon && cdB < -epsilon) || (cdA < -epsilon && cdB > epsilon))) return true;
        return (Math.Abs(abC) <= epsilon && OnSegment(a, b, c)) ||
               (Math.Abs(abD) <= epsilon && OnSegment(a, b, d)) ||
               (Math.Abs(cdA) <= epsilon && OnSegment(c, d, a)) ||
               (Math.Abs(cdB) <= epsilon && OnSegment(c, d, b));
    }
    private static bool OnSegment(Vector2 a, Vector2 b, Vector2 p) =>
        p.x >= Math.Min(a.x, b.x) && p.x <= Math.Max(a.x, b.x) &&
        p.y >= Math.Min(a.y, b.y) && p.y <= Math.Max(a.y, b.y);

    internal static bool Triangulate(List<Vector2> p, double epsilon, out List<int> triangles)
    {
        triangles = new List<int>();
        var remaining = new List<int>();
        for (int i = 0; i < p.Count; i++) remaining.Add(i);
        // Collinear boundary points still define walls, but need not create zero-area top triangles.
        bool removed;
        do
        {
            removed = false;
            for (int i = 0; i < remaining.Count && remaining.Count > 3; i++)
            {
                int a = remaining[(i + remaining.Count - 1) % remaining.Count], b = remaining[i], c = remaining[(i + 1) % remaining.Count];
                if (Math.Abs(Cross(p[a], p[b], p[c])) > epsilon) continue;
                remaining.RemoveAt(i); removed = true; break;
            }
        } while (removed);
        while (remaining.Count > 3)
        {
            bool found = false;
            for (int i = 0; i < remaining.Count; i++)
            {
                int a = remaining[(i + remaining.Count - 1) % remaining.Count], b = remaining[i], c = remaining[(i + 1) % remaining.Count];
                if (Cross(p[a], p[b], p[c]) <= epsilon) continue;
                bool contains = false;
                foreach (int other in remaining)
                {
                    if (other == a || other == b || other == c) continue;
                    if (Cross(p[a], p[b], p[other]) >= -epsilon && Cross(p[b], p[c], p[other]) >= -epsilon &&
                        Cross(p[c], p[a], p[other]) >= -epsilon) { contains = true; break; }
                }
                if (contains) continue;
                triangles.AddRange(new[] { a, c, b }); // X/Z CCW becomes +Y with reversed triangle winding.
                remaining.RemoveAt(i); found = true; break;
            }
            if (!found) return false;
        }
        if (remaining.Count != 3 || Cross(p[remaining[0]], p[remaining[1]], p[remaining[2]]) <= epsilon) return false;
        triangles.AddRange(new[] { remaining[0], remaining[2], remaining[1] });
        return true;
    }
}

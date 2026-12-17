using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[DisallowMultipleComponent]
public sealed class ChapterBorder : MonoBehaviour
{
    [Header("Completion paint")]
    public Renderer worldModel;
    [Tooltip("World point centered on screen during the gold reveal. Defaults to this chapter.")]
    public Transform completionCameraTarget;
    [Min(-1)] public int chapterNumber = -1;
    [Min(0)] public int chapterPartNumber;
    [Min(0.1f)] public float paintDuration = 1.8f;

    [Header("Outgoing paths")]
    [Tooltip("World map chapter markers reached from this chapter, including locked destinations.")]
    public List<Transform> destinations = new();

    [Header("Outline")]
    public Transform mapPlane;
    public Material material;
    [Min(0.001f)] public float width = 0.09f;
    [Min(0.005f)] public float sampleSpacing = 0.035f;
    [Min(0)] public float lift = 0.012f;
    [Tooltip("World X/Z offsets from the chapter marker, independent of its rotation and scale.")]
    public List<Vector2> points = new();

    private Mesh ribbon;
    private Texture2D selectionMask;
    private float selectionRadius;
    private MaterialPropertyBlock properties;

    public void Circle(int count, float radius)
    {
        points.Clear();
        for (int i = 0; i < count; i++)
        {
            float a = i * 2f * Mathf.PI / count;
            points.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius);
        }
    }

    private void Reset() => Circle(12, 1f);
    private void Start() => Rebuild();

    internal void BindSelection()
    {
        if (!selectionMask)
            selectionMask = ChapterPaint.CreateSelectionMask(this, out selectionRadius);
        Vector3 center = transform.position;
        Shader.SetGlobalTexture("_ChapterSelectionMask", selectionMask);
        Shader.SetGlobalVector("_ChapterSelectionRegion",
            new Vector4(center.x, center.z, 0.5f / selectionRadius, 0f));
    }

    public void Draw(float blend, bool selected = false)
    {
        if (blend <= 0 || !material || !ribbon) return;
        properties ??= new MaterialPropertyBlock();
        Color color = material.GetColor("_Color");
        if (selected) color = new Color(1f, 1f, 1f, color.a);
        properties.SetColor("_Color", color);
        properties.SetFloat("_Opacity", blend * material.GetFloat("_Opacity"));
        Graphics.DrawMesh(ribbon, Matrix4x4.identity, material, 0, null, 0, properties,
            ShadowCastingMode.Off, false, null, LightProbeUsage.Off);
    }

    private void OnDestroy()
    {
        if (selectionMask) Destroy(selectionMask);
        if (!ribbon) return;
        if (Application.isPlaying) Destroy(ribbon);
        else DestroyImmediate(ribbon);
    }

    public Mesh Rebuild()
    {
        if (ribbon) ribbon.Clear();
        if (!mapPlane || points.Count < 3) return null;
        var path = new List<Vector2>();
        int n = points.Count;
        for (int i = 0; i < n; i++)
        {
            Vector2 start = points[i], end = points[(i+1)%n];
            if (start == end) continue;
            int steps = Mathf.Clamp(Mathf.CeilToInt(Vector2.Distance(start, end) / sampleSpacing), 2, 512);
            // Subdivide only for ground projection. Each edge depends on its two endpoints.
            for (int j = 0; j < steps; j++)
                path.Add(Vector2.Lerp(start, end, (float)j / steps));
        }
        if (path.Count < 3) return null;

        const int columns = 5;
        var vertices = new Vector3[path.Count * columns];
        var uv = new Vector2[vertices.Length];
        var indices = new List<int>();
        for (int i = 0; i < path.Count; i++)
        {
            int next = (i+1)%path.Count;
            Vector2 incoming = (path[i] - path[(i+path.Count-1)%path.Count]).normalized;
            Vector2 outgoing = (path[next] - path[i]).normalized;
            Vector2 tangent = (incoming + outgoing).normalized;
            Vector2 normal = new(-tangent.y, tangent.x);
            // Keep the ribbon edges parallel and limit spikes at tight corners.
            normal /= Mathf.Max(0.5f, Vector2.Dot(tangent, outgoing));
            for (int k = 0; k < columns; k++)
            {
                int v = i*columns+k;
                float u = (float)k/(columns-1);
                Vector2 p = path[i] + normal * ((u-0.5f)*width);
                vertices[v] = transform.position + new Vector3(p.x, 0, p.y);
                uv[v] = new Vector2(u, 0);
                if (k == 0) continue;
                int w = next*columns+k;
                indices.Add(v-1); indices.Add(w-1); indices.Add(v);
                indices.Add(v); indices.Add(w-1); indices.Add(w);
            }
        }
        Project(vertices);
        if (!ribbon) ribbon = new Mesh { name = "Chapter border", hideFlags = HideFlags.HideAndDontSave };
        ribbon.indexFormat = vertices.Length > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
        ribbon.vertices = vertices;
        ribbon.uv = uv;
        ribbon.SetTriangles(indices, 0);
        return ribbon;
    }

    internal void Project(Vector3[] vertices)
    {
        float surfaceY = mapPlane.position.y + lift;
        for (int i = 0; i < vertices.Length; i++)
            vertices[i].y = surfaceY;
    }
}

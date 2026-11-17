using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

/// <summary>Filled placement disc colored by local overlap, independently at each point.</summary>
public sealed class PlacementFootprintCircle : MonoBehaviour
{
    private const int Resolution = 32;
    private const int Cells = Resolution * Resolution;
    private readonly Color[] colors = new Color[Cells * 4];
    private readonly Vector3[] vertices = new Vector3[Cells * 4];
    private readonly Vector3[] sampleOffsets = new Vector3[Cells];
    private readonly bool[] blocked = new bool[Cells];
    private GameObject unit;
    private Mesh mesh;
    private float nextRefresh;
    private float lastRadius;

    public void Initialize(GameObject target)
    {
        unit = target;
        mesh = new Mesh { name = "Placement footprint overlap map" };
        mesh.MarkDynamic();
        gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = gameObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = Resources.Load<Material>("PlacementFootprintCircle");
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.lightProbeUsage = LightProbeUsage.Off;
        renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        int[] triangles = new int[Cells * 6];
        Vector2[] uv = new Vector2[Cells * 4];
        for (int i = 0; i < Cells; i++)
        {
            int v = i * 4, t = i * 6;
            float x = -1f + (i % Resolution) * 2f / Resolution;
            float z = -1f + (i / Resolution) * 2f / Resolution;
            float step = 2f / Resolution;
            uv[v] = new Vector2(x, z); uv[v + 1] = new Vector2(x + step, z);
            uv[v + 2] = new Vector2(x + step, z + step); uv[v + 3] = new Vector2(x, z + step);
            triangles[t] = v; triangles[t + 1] = v + 1; triangles[t + 2] = v + 2;
            triangles[t + 3] = v; triangles[t + 4] = v + 2; triangles[t + 5] = v + 3;
        }
        mesh.vertices = vertices;
        mesh.uv = uv;
        mesh.triangles = triangles;
        TacticalMarkerRendering.ConfigureMarker(gameObject);
        Refresh();
    }

    public void Refresh()
    {
        if (unit == null || mesh == null) return;
        Vector3 position = unit.transform.position;
        var selectable = unit.GetComponent<Selectable>();
        var agent = unit.GetComponent<NavMeshAgent>();
        float radius = selectable != null && selectable.SelectionMarkerRadius > 0f
            ? selectable.SelectionMarkerRadius : agent != null ? agent.radius : .5f;
        transform.SetPositionAndRotation(position + Vector3.up * .035f, Quaternion.identity);
        Vector3 scale = transform.parent.lossyScale;
        transform.localScale = new Vector3(1f / Mathf.Max(.0001f, Mathf.Abs(scale.x)),
            1f / Mathf.Max(.0001f, Mathf.Abs(scale.y)), 1f / Mathf.Max(.0001f, Mathf.Abs(scale.z)));
        // Movement stays immediate; the overlap map updates at a bounded rate.
        if (lastRadius == radius && Time.unscaledTime < nextRefresh) return;
        nextRefresh = Time.unscaledTime + .05f;
        lastRadius = radius;
        float cellSize = radius * 2f / Resolution;
        for (int i = 0; i < Cells; i++)
        {
            float x = -radius + (i % Resolution) * cellSize;
            float z = -radius + (i / Resolution) * cellSize;
            int v = i * 4;
            vertices[v] = new Vector3(x, 0f, z);
            vertices[v + 1] = new Vector3(x + cellSize, 0f, z);
            vertices[v + 2] = new Vector3(x + cellSize, 0f, z + cellSize);
            vertices[v + 3] = new Vector3(x, 0f, z + cellSize);
            sampleOffsets[i] = new Vector3(x + cellSize * .5f, 0f, z + cellSize * .5f);
        }
        SkeletonPlacementValidation.GetBlockedPoints(unit, position, sampleOffsets, cellSize * .5f, radius, blocked);
        for (int i = 0; i < Cells; i++)
        {
            Color color = blocked[i] ? new Color(1f, .08f, .05f, .95f) : new Color(.15f, 1f, .25f, .95f);
            for (int j = 0; j < 4; j++) colors[i * 4 + j] = color;
        }
        mesh.vertices = vertices;
        mesh.colors = colors;
        mesh.RecalculateBounds();
    }

    private void OnDestroy() { if (mesh != null) Destroy(mesh); }
}

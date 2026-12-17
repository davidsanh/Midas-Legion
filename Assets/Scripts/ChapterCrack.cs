using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[System.Serializable]
public sealed class ChapterCrack
{
    [SerializeField, Min(0.01f)] private float duration = 0.75f;
    [SerializeField, Min(0.01f)] private float fadeDuration = 0.3f;
    [SerializeField, Min(0.001f)] private float width = 0.038f;

    private sealed class Paths
    {
        public Mesh mesh;
        public bool completed;
        public float progress, opacity;
    }

    private readonly Dictionary<ChapterBorder, Paths> cache = new();
    private MaterialPropertyBlock properties;
    private ChapterBorder selected;

    public void Clear()
    {
        foreach (var paths in cache.Values)
            if (paths.mesh) Object.Destroy(paths.mesh);
        cache.Clear();
        selected = null;
    }

    public void ShowCompleted(ChapterBorder border)
    {
        if (!border.isActiveAndEnabled || !border.material || !border.mapPlane) return;
        cache[border] = new Paths
        {
            mesh = Build(border), completed = true, progress = 1f, opacity = 1f
        };
    }

    public void Draw(ChapterBorder focus)
    {
        if (!focus || !focus.isActiveAndEnabled || !focus.material || !focus.mapPlane ||
            focus.destinations.Count == 0)
            focus = null;

        if (focus && focus != selected)
        {
            if (!cache.TryGetValue(focus, out var paths))
            {
                paths = new Paths { mesh = Build(focus) };
                cache.Add(focus, paths);
            }
            if (!paths.completed)
            {
                paths.progress = 0;
                paths.opacity = 1;
            }
        }
        selected = focus;

        // A direct switch can reveal new routes while the previous ones fade.
        foreach (var entry in cache)
        {
            var source = entry.Key;
            var paths = entry.Value;
            if (!source || !source.material || !paths.mesh || paths.opacity <= 0) continue;
            if (!source.isActiveAndEnabled) continue;
            if (!paths.completed)
            {
                if (source == focus)
                    paths.progress = Mathf.Min(1, paths.progress + Time.unscaledDeltaTime / duration);
                else
                    paths.opacity = Mathf.Max(0, paths.opacity - Time.unscaledDeltaTime / fadeDuration);
            }

            properties ??= new MaterialPropertyBlock();
            properties.SetFloat("_Opacity", paths.opacity);
            properties.SetVector("_Crack", new Vector4(1, paths.progress * 1.04f, 0, 0));
            Graphics.DrawMesh(paths.mesh, Matrix4x4.identity, source.material, 0, null, 0, properties,
                ShadowCastingMode.Off, false, null, LightProbeUsage.Off);
        }
    }

    private Mesh Build(ChapterBorder start)
    {
        var vertices = new List<Vector3>();
        var uv = new List<Vector3>();
        var indices = new List<int>();
        var random = new System.Random(471);
        float Noise() => (float)random.NextDouble() * 2 - 1;
        Vector3 a = start.transform.position;

        // UV stores cross-section, trunk position and extra travel time along a fork.
        void Strip(Vector3[] path, float scale, float junction = -1)
        {
            for (int i = 0; i < path.Length; i++)
            {
                float t = (float)i / (path.Length - 1);
                Vector3 tangent = path[Mathf.Min(i+1, path.Length-1)] - path[Mathf.Max(0, i-1)];
                Vector3 normal = Vector3.Cross(Vector3.up, tangent).normalized;
                float taper = junction < 0 ? Mathf.Clamp01(0.2f + 6 * Mathf.Min(t, 1-t)) : 1-t;
                float radius = width * scale * taper * (0.5f + Noise() * 0.15f);
                int v = vertices.Count;
                for (int k = 0; k < 3; k++)
                {
                    vertices.Add(path[i] + normal * ((k-1) * radius));
                    uv.Add(new Vector3(k * 0.5f, junction < 0 ? t : junction, junction < 0 ? 0 : t * Mathf.Min(0.13f, 1f - junction)));
                    if (i == 0 || k == 0) continue;
                    int j = v + k;
                    indices.Add(j-4); indices.Add(j-1); indices.Add(j);
                    indices.Add(j-4); indices.Add(j); indices.Add(j-3);
                }
            }
        }

        // All routes share one terrain projection and the same reveal clock.
        var seen = new HashSet<Transform>();
        foreach (var destination in start.destinations)
        {
            if (!destination || !seen.Add(destination)) continue;
            Vector3 b = destination.position;
            if (a == b) continue;
            Vector3 forward = (b - a).normalized;
            Vector3 side = Vector3.Cross(Vector3.up, forward).normalized;
            float length = Vector3.Distance(a, b);
            int steps = Mathf.Clamp(Mathf.CeilToInt(length / 0.03f), 32, 256);
            var trunk = new Vector3[steps + 1];
            for (int i = 0; i <= steps; i++)
            {
                float t = (float)i / steps;
                float offset = Mathf.Sin(t * Mathf.PI) * (0.058f + Mathf.Min(0.026f, 0.026f / length) * Noise());
                trunk[i] = Vector3.Lerp(a, b, t) + side * (length * offset);
            }
            Strip(trunk, 1);
            for (int i = 6; i <= steps - 6; i += 5)
            {
                var fork = new Vector3[6];
                fork[0] = trunk[i];
                Vector3 direction = side * (i % 2 == 0 ? 1 : -1) + forward * Noise();
                for (int j = 1; j < fork.Length; j++)
                    fork[j] = fork[j-1] + Mathf.Min(length, 1f) * 0.021f * (direction + forward * Noise() * 0.75f);
                Strip(fork, 0.55f, (float)i / steps);
            }
        }
        if (vertices.Count == 0) return null;

        var surface = vertices.ToArray();
        start.Project(surface);
        var result = new Mesh { name = "Gold chapter crack", vertices = surface };
        result.SetUVs(0, uv);
        result.SetTriangles(indices, 0);
        return result;
    }
}

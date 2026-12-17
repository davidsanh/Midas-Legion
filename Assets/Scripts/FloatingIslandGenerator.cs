using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
#if UNITY_EDITOR
using UnityEditor;
#endif

[DisallowMultipleComponent]
public class FloatingIslandGenerator : MonoBehaviour
{
    [Header("Mask")]
    [SerializeField] private Texture2D mask;
    [SerializeField] private bool invertMask;
    [Range(0.01f, 0.99f)][SerializeField] private float maskThreshold = 0.5f;
    [Range(8, 1024)][SerializeField] private int resolution = 256;
    [SerializeField] private Vector2 worldSize = new Vector2(200f, 100f);

    [Header("Top Edge")]
    [SerializeField] private Texture2D heightMap;
    [Min(0f)][SerializeField] private float heightScale = 10f;
    [SerializeField] private float heightOffset;
    [Min(0.01f)][SerializeField] private float heightPower = 1f;

    [Header("Cliff Shape")]
    [Min(0.01f)][SerializeField] private float wallDepth = 25f;
    [Range(2, 64)][SerializeField] private int verticalSubdivisions = 16;
    [Min(0.001f)][SerializeField] private float rockFaceWidth = 3f;
    [Range(16, 4096)][SerializeField] private int maxRingVertices = 1024;
    [Range(0f, 0.45f)][SerializeField] private float horizontalIrregularity = 0.3f;
    [Range(0f, 0.45f)][SerializeField] private float verticalIrregularity = 0.25f;
    [Range(0f, 0.4f)][SerializeField] private float ringCountVariation = 0.2f;

    [Header("Local Taper Centers")]
    [Range(1, 12)][SerializeField] private int centerCount = 6;
    [Range(1, 40)][SerializeField] private int centerIterations = 15;
    [Range(1f, 8f)][SerializeField] private float centerInfluence = 4f;
    [SerializeField] private Vector2 centerOffset;
    [Range(0f, 1f)][SerializeField] private float bottomInset = 0.95f;
    [SerializeField] private AnimationCurve taperCurve = AnimationCurve.Linear(0f, 0f, 1f, 1f);

    [Header("Hanging Spikes")]
    [SerializeField] private bool generateSpikes = true;
    [Min(0f)][SerializeField] private float spikeDepth = 15f;
    [Range(0f, 0.95f)][SerializeField] private float spikeDepthVariation = 0.4f;
    [Range(0f, 0.95f)][SerializeField] private float spikeStart = 0.4f;
    [Range(0.25f, 8f)][SerializeField] private float spikeSharpness = 2f;
    [Range(0.5f, 5f)][SerializeField] private float spikePullPower = 1.5f;

    [Header("Small Underside Spikes")]
    [Tooltip("Fraction of downward-facing triangles along the bottom edge that grow small spikes.")]
    [Range(0f, 1f)][SerializeField] private float smallSpikeChance = 0.18f;
    [Tooltip("Maximum length of a small spike in local units. Set to zero to disable.")]
    [Min(0f)][SerializeField] private float smallSpikeDepth = 2.5f;

    [Header("Rounded Border")]
    [Min(0f)][SerializeField] private float borderWidth = 3f;
    [Range(0.01f, 0.6f)][SerializeField] private float borderDepth = 0.15f;
    [Range(1f, 4f)][SerializeField] private float borderRoundness = 2f;

    [Header("Rock Noise")]
    [SerializeField] private int seed = 12345;
    [Min(0f)][SerializeField] private float horizontalNoise = 3f;
    [Min(0f)][SerializeField] private float verticalNoise = 1f;
    [Min(0f)][SerializeField] private float outwardNoise;
    [Min(0.001f)][SerializeField] private float outwardNoiseFrequency = 12f;
    [Tooltip("Smooths outward rock ridges across nearby points. Zero keeps the original noise.")]
    [Range(0f, 1f)][SerializeField] private float outwardNoiseSmoothing = 0.6f;
    [Min(0.001f)][SerializeField] private float noiseFrequency = 0.08f;
    [Range(0f, 1f)][SerializeField] private float detailStrength = 0.15f;
    [SerializeField]
    private AnimationCurve noiseProfile = new AnimationCurve(
        new Keyframe(0f, 0f), new Keyframe(0.2f, 1f),
        new Keyframe(0.8f, 1f), new Keyframe(1f, 0f));

    [Header("Selected Face Bevels")]
    [Range(0f, 1f)][SerializeField] private float beveledFaceChance = 0.12f;
    [Range(0.01f, 0.4f)][SerializeField] private float bevelInset = 0.12f;
    [Min(0f)][SerializeField] private float bevelHeight = 0.15f;

    [Header("Output")]
    [SerializeField] private Material wallMaterial;
    [SerializeField] private bool flatShading = true;
    [Min(0.01f)][SerializeField] private float textureSize = 10f;
    [SerializeField] private bool addMeshCollider;
    [SerializeField] private bool generateOnPlay;
    [SerializeField, HideInInspector] private GameObject previewObject;
    [SerializeField, HideInInspector] private Mesh previewMesh;
    private Mesh runtimeMesh;

    private void Awake()
    {
        if (!generateOnPlay || (previewObject != null && previewMesh != null) || !Validate())
            return;

        runtimeMesh = BuildMesh();
        if (runtimeMesh != null)
            CreateCliffs("Floating Island Cliffs", runtimeMesh);
    }

    private void OnDestroy()
    {
        if (runtimeMesh != null)
            Destroy(runtimeMesh);
    }

    private GameObject CreateCliffs(string objectName, Mesh mesh)
    {
        var cliffs = new GameObject(objectName);
        cliffs.layer = gameObject.layer;
        cliffs.transform.SetParent(transform, false);
        cliffs.AddComponent<MeshFilter>().sharedMesh = mesh;
        cliffs.AddComponent<MeshRenderer>().sharedMaterial = wallMaterial;
        if (addMeshCollider)
            cliffs.AddComponent<MeshCollider>().sharedMesh = mesh;
        return cliffs;
    }

    private struct Sample { public int id; public Vector2 uv; public float value; public Sample(int i, Vector2 u, float v) { id = i; uv = u; value = v; } }
    private struct Edge { public int a, b, count; public Edge(int x, int y) { a = x; b = y; count = 1; } }
    private struct Center { public Vector2 p; public float spike; public Center(Vector2 p, float s) { this.p = p; spike = s; } }
    private struct Pull { public Vector2 p; public float spike; }
    private class Ring { public readonly List<int> ids = new List<int>(); public readonly List<float> t = new List<float>(); }
    private class Outline
    {
        public readonly List<Vector3> points = new List<Vector3>();
        public float[] distance; public Vector3[] normal; public float length;
        public void Init()
        {
            int n = points.Count; distance = new float[n + 1]; normal = new Vector3[n];
            for (int i = 0; i < n; i++) { Vector3 e = points[(i + 1) % n] - points[i]; e.y = 0; distance[i + 1] = distance[i] + e.magnitude; Vector3 no = Vector3.Cross(e, Vector3.up); normal[i] += no; normal[(i + 1) % n] += no; }
            length = distance[n]; for (int i = 0; i < n; i++) normal[i].Normalize();
        }
        public void At(float t, out Vector3 p, out Vector3 no)
        {
            float d = Mathf.Clamp01(t) * length; int lo = 0, hi = points.Count - 1;
            while (lo < hi) { int m = (lo + hi) / 2; if (distance[m + 1] < d) lo = m + 1; else hi = m; }
            int next = (lo + 1) % points.Count; float len = distance[lo + 1] - distance[lo]; float f = len > 0 ? (d - distance[lo]) / len : 0;
            p = Vector3.Lerp(points[lo], points[next], f); no = Vector3.Lerp(normal[lo], normal[next], f).normalized;
        }
    }
    private static ulong Key(int a, int b) => ((ulong)(uint)Mathf.Min(a, b) << 32) | (uint)Mathf.Max(a, b);

    private static Vector3Int PositionKey(Vector3 position, float tolerance)
    {
        return new Vector3Int(
            Mathf.RoundToInt(position.x / tolerance),
            Mathf.RoundToInt(position.y / tolerance),
            Mathf.RoundToInt(position.z / tolerance)
        );
    }

    private bool Validate()
    {
        if (mask == null || !mask.isReadable) { Debug.LogError("Assign a mask with Read/Write enabled.", this); return false; }
        if (heightMap != null && !heightMap.isReadable) { Debug.LogError("Enable Read/Write on the heightmap.", this); return false; }
        if (worldSize.x <= 0 || worldSize.y <= 0) { Debug.LogError("World Size must be positive.", this); return false; }
        return true;
    }
    private Vector3 Top(Vector2 uv)
    {
        float h = heightMap != null ? heightMap.GetPixelBilinear(uv.x, uv.y).grayscale : 0f;
        h = Mathf.Pow(Mathf.Clamp01(h), Mathf.Max(0.01f, heightPower));
        return new Vector3((uv.x - .5f) * worldSize.x, heightOffset + h * Mathf.Max(0, heightScale), (uv.y - .5f) * worldSize.y);
    }
    private List<Outline> ExtractOutlines()
    {
        int cells = Mathf.Clamp(resolution, 8, 1024), stride = cells + 1; float threshold = Mathf.Clamp(maskThreshold, .01f, .99f);
        var samples = new Sample[stride * stride];
        for (int z = 0; z <= cells; z++) for (int x = 0; x <= cells; x++) { int id = z * stride + x; Vector2 uv = new Vector2(x / (float)cells, z / (float)cells); float v = mask.GetPixelBilinear(uv.x, uv.y).grayscale; samples[id] = new Sample(id, uv, invertMask ? 1 - v : v); }
        var positions = new List<Vector3>(); var lookup = new Dictionary<ulong, int>(); var edges = new Dictionary<ulong, Edge>(); var polygon = new List<int>(4);
        int Vertex(ulong key, Vector2 uv) { if (lookup.TryGetValue(key, out int old)) return old; int i = positions.Count; positions.Add(Top(uv)); lookup.Add(key, i); return i; }
        int Original(Sample s) => Vertex(Key(s.id, s.id), s.uv);
        int Intersect(Sample a, Sample b) { float t = Mathf.Clamp01((threshold - a.value) / (b.value - a.value)); if (t <= 0) return Original(a); if (t >= 1) return Original(b); return Vertex(Key(a.id, b.id), Vector2.Lerp(a.uv, b.uv, t)); }
        void Register(int a, int b) { ulong k = Key(a, b); if (edges.TryGetValue(k, out Edge e)) { e.count++; edges[k] = e; } else edges.Add(k, new Edge(a, b)); }
        void Tri(int a, int b, int c) { if (a == b || b == c || c == a) return; if (Vector3.Cross(positions[b] - positions[a], positions[c] - positions[a]).sqrMagnitude == 0) return; Register(a, b); Register(b, c); Register(c, a); }
        void Clip(Sample a, Sample b, Sample c)
        {
            polygon.Clear(); void E(Sample s, Sample e) { bool si = s.value >= threshold, ei = e.value >= threshold; if (si != ei) polygon.Add(Intersect(s, e)); if (ei) polygon.Add(Original(e)); }
            E(a, b); E(b, c); E(c, a); for (int i = 1; i < polygon.Count - 1; i++) Tri(polygon[0], polygon[i], polygon[i + 1]);
        }
        for (int z = 0; z < cells; z++) for (int x = 0; x < cells; x++) { int a = z * stride + x, b = a + 1, c = a + stride, d = c + 1; Clip(samples[a], samples[c], samples[d]); Clip(samples[a], samples[d], samples[b]); }
        var boundary = new List<Edge>(); var outgoing = new Dictionary<int, List<int>>();
        foreach (Edge e in edges.Values) if (e.count == 1) { int i = boundary.Count; boundary.Add(e); if (!outgoing.TryGetValue(e.a, out var list)) { list = new List<int>(); outgoing.Add(e.a, list); } list.Add(i); }
        var result = new List<Outline>(); var visited = new bool[boundary.Count];
        for (int start = 0; start < boundary.Count; start++)
        {
            if (visited[start]) continue; var outline = new Outline(); int first = boundary[start].a, current = start; bool closed = false;
            for (int step = 0; step < boundary.Count; step++) { if (visited[current]) break; Edge e = boundary[current]; visited[current] = true; outline.points.Add(positions[e.a]); if (e.b == first) { closed = true; break; } if (!outgoing.TryGetValue(e.b, out var candidates)) break; int next = -1; foreach (int candidate in candidates) if (!visited[candidate]) { next = candidate; break; } if (next < 0) break; current = next; }
            if (!closed || outline.points.Count < 3) { Debug.LogWarning("Skipped an invalid mask boundary; adjust threshold or resolution.", this); continue; }
            outline.Init(); if (outline.length > 0) result.Add(outline);
        }
        return result;
    }
    private List<Center> FindCenters(List<Outline> outlines)
    {
        var points = new List<Vector2>(); foreach (var o in outlines) { int n = Mathf.Clamp(Mathf.CeilToInt(o.length / Mathf.Max(.001f, rockFaceWidth)), 3, 4096); for (int i = 0; i < n; i++) { o.At(i / (float)n, out Vector3 p, out _); points.Add(new Vector2(p.x, p.z)); } }
        var pos = new List<Vector2>(); var result = new List<Center>(); if (points.Count == 0) return result;
        Vector2 avg = Vector2.zero; foreach (var p in points) avg += p; avg /= points.Count; int first = 0; float best = float.PositiveInfinity;
        for (int i = 0; i < points.Count; i++) { float d = (points[i] - avg).sqrMagnitude; if (d < best) { best = d; first = i; } }
        pos.Add(points[first]); int target = Mathf.Clamp(centerCount, 1, points.Count);
        while (pos.Count < target) { int far = -1; float fd = 0; for (int i = 0; i < points.Count; i++) { float near = float.PositiveInfinity; foreach (var c in pos) near = Mathf.Min(near, (points[i] - c).sqrMagnitude); if (near > fd) { fd = near; far = i; } } if (far < 0) break; pos.Add(points[far]); }
        var sums = new Vector2[pos.Count]; var counts = new int[pos.Count];
        for (int it = 0; it < Mathf.Clamp(centerIterations, 1, 40); it++) { Array.Clear(sums, 0, sums.Length); Array.Clear(counts, 0, counts.Length); foreach (var p in points) { int near = 0; float dmin = float.PositiveInfinity; for (int i = 0; i < pos.Count; i++) { float d = (p - pos[i]).sqrMagnitude; if (d < dmin) { dmin = d; near = i; } } sums[near] += p; counts[near]++; } for (int i = 0; i < pos.Count; i++) if (counts[i] > 0) pos[i] = sums[i] / counts[i]; }
        var rng = new System.Random(unchecked(seed ^ 928371));
        var depthRanks = new int[pos.Count];
        for (int i = 0; i < depthRanks.Length; i++)
            depthRanks[i] = i;
        for (int i = depthRanks.Length - 1; i > 0; i--)
        {
            int other = rng.Next(i + 1);
            (depthRanks[i], depthRanks[other]) = (depthRanks[other], depthRanks[i]);
        }

        for (int i = 0; i < pos.Count; i++)
        {
            float variation = pos.Count > 1 ? 2f * depthRanks[i] / (pos.Count - 1) - 1f : 0f;
            float spike = Mathf.Max(0, spikeDepth) * (1f + variation * Mathf.Clamp(spikeDepthVariation, 0, .95f));
            result.Add(new Center(pos[i] + centerOffset, spike));
        }
        return result;
    }
    private Pull GetPull(Vector3 top, List<Center> centers)
    {
        Vector2 point = new Vector2(top.x, top.z); if (centers.Count == 0) return new Pull { p = point }; float nearest = float.PositiveInfinity; foreach (var c in centers) nearest = Mathf.Min(nearest, Vector2.Distance(point, c.p));
        float smooth = Mathf.Max(.001f, Mathf.Max(worldSize.x, worldSize.y) * .001f); Vector2 sum = Vector2.zero; float spike = 0, total = 0, squares = 0;
        foreach (var c in centers) { float d = Vector2.Distance(point, c.p); float w = Mathf.Pow((nearest + smooth) / (d + smooth), Mathf.Clamp(centerInfluence, 1, 8)); sum += c.p * w; spike += c.spike * w; total += w; squares += w * w; }
        total = Mathf.Max(total, .000001f); float concentration = Mathf.Clamp01(squares / (total * total)); return new Pull { p = sum / total, spike = generateSpikes ? spike / total * Mathf.Pow(concentration, Mathf.Clamp(spikeSharpness, .25f, 8f)) : 0 };
    }
    private float Noise(Vector3 p, float offset)
    {
        p *= Mathf.Max(.001f, noiseFrequency); float s = seed * .0137f + offset;
        float N(Vector3 q) { float a = Mathf.PerlinNoise(q.x + s, q.y + s + 17.3f), b = Mathf.PerlinNoise(q.y + s + 43.7f, q.z + s + 91.1f), c = Mathf.PerlinNoise(q.z + s + 137.5f, q.x + s + 211.9f); return (a + b + c) / 3 * 2 - 1; }
        float detail = Mathf.Clamp01(detailStrength); return (N(p) + N(p * 3.1f) * detail) / (1 + detail);
    }

    private static float SampleOutwardRidge(Vector3 sample, float phase)
    {
        float broad = Mathf.PerlinNoise(sample.x + sample.z * .71f + phase, sample.y + 37.1f);
        float detail = Mathf.PerlinNoise(sample.z * 2.7f + sample.x + 17.3f, sample.y * 3.4f + phase);
        float ridge = Mathf.Clamp01(broad * .8f + detail * .4f - .2f);
        return ridge * ridge;
    }

    private Vector3 Wall(Vector3 top, Vector3 outward, Pull pull, float depth)
    {
        if (depth <= 0) return top; float rim = Mathf.Clamp(borderDepth, .01f, .6f), rp = Mathf.Clamp01(depth / rim); float tp = Mathf.Clamp01((depth - rim) / (1 - rim));
        float taper = taperCurve != null ? Mathf.Clamp01(taperCurve.Evaluate(tp)) : tp; if (tp <= 0) taper = 0; if (depth >= 1) taper = 1; float inset = taper * Mathf.Clamp01(bottomInset);
        float flare = Mathf.Sin(rp * Mathf.PI * .5f) * Mathf.Max(0, borderWidth) * (1 - taper); float vp = depth;
        if (depth < rim) { float rounded = Mathf.Pow(rp, Mathf.Clamp(borderRoundness, 1, 4)); float blend = rp * rp * (3 - 2 * rp); vp = rim * Mathf.Lerp(rounded, rp, blend); }
        float start = Mathf.Max(rim, Mathf.Clamp(spikeStart, 0, .95f)); float sp = Mathf.Clamp01((depth - start) / (1 - start)); sp = Mathf.Pow(Mathf.SmoothStep(0, 1, sp), Mathf.Clamp(spikePullPower, .5f, 5f));
        Vector3 p = new Vector3(Mathf.Lerp(top.x, pull.p.x, inset), Mathf.Lerp(top.y, heightOffset - Mathf.Max(.01f, wallDepth), vp) - pull.spike * sp, Mathf.Lerp(top.z, pull.p.y, inset));
        if (outwardNoise > 0f)
        {
            Vector3 sample = p * outwardNoiseFrequency;
            float phase = seed * .0137f;
            float ridge = SampleOutwardRidge(sample, phase);
            if (outwardNoiseSmoothing > 0f)
            {
                // Average nearby displacements along the cliff face before moving the vertex.
                Vector3 along = Vector3.Cross(Vector3.up, outward) * .5f;
                Vector3 up = Vector3.up * .5f;
                float average = (ridge * 2f
                    + SampleOutwardRidge(sample + along, phase)
                    + SampleOutwardRidge(sample - along, phase)
                    + SampleOutwardRidge(sample + up, phase)
                    + SampleOutwardRidge(sample - up, phase)) / 6f;
                ridge = Mathf.Lerp(ridge, average, outwardNoiseSmoothing);
            }
            float seamFade = Mathf.SmoothStep(0f, 1f, depth / rim);
            flare += outwardNoise * ridge * seamFade;
        }
        p += outward * flare;
        if (depth >= 1) return p;
        float strength = noiseProfile != null ? Mathf.Max(0, noiseProfile.Evaluate(depth)) : Mathf.Sin(depth * Mathf.PI); strength *= Mathf.SmoothStep(0, 1, Mathf.Clamp01(depth * 8)); strength *= Mathf.SmoothStep(0, 1, Mathf.Clamp01((1 - depth) * 8)); strength *= Mathf.Lerp(.2f, 1, Mathf.SmoothStep(0, 1, rp)); Vector3 r = p;
        p.x += Noise(r, 0) * Mathf.Max(0, horizontalNoise) * strength; p.y += Noise(r, 317.3f) * Mathf.Max(0, verticalNoise) * strength; p.z += Noise(r, 673.9f) * Mathf.Max(0, horizontalNoise) * strength; return p;
    }
    private Mesh BuildMesh()
    {
        List<Outline> outlines = ExtractOutlines(); if (outlines.Count == 0) { Debug.LogError("No valid mask boundaries found.", this); return null; }
        List<Center> centers = FindCenters(outlines);
        var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>(); var depths = new List<float>(); var rng = new System.Random(seed);
        float Signed() => (float)rng.NextDouble() * 2 - 1;
        int Add(Vector3 p, Vector2 uv, float d) { int i = verts.Count; verts.Add(p); uvs.Add(uv); depths.Add(d); return i; }
        void Tri(int a, int b, int c) { if (a == b || b == c || c == a) return; if (Vector3.Cross(verts[b] - verts[a], verts[c] - verts[a]).sqrMagnitude == 0) return; tris.Add(a); tris.Add(b); tris.Add(c); }
        void Connect(Ring upper, Ring lower) { int u = 0, l = 0, un = upper.ids.Count, ln = lower.ids.Count; while (u < un || l < ln) { float ut = u < un ? (u + 1 == un ? 1 : upper.t[u + 1]) : float.PositiveInfinity; float lt = l < ln ? (l + 1 == ln ? 1 : lower.t[l + 1]) : float.PositiveInfinity; int a = upper.ids[u % un], b = lower.ids[l % ln]; if (ut <= lt) { Tri(a, b, upper.ids[(u + 1) % un]); u++; } else { Tri(a, b, lower.ids[(l + 1) % ln]); l++; } } }
        int rows = Mathf.Clamp(verticalSubdivisions, 2, 64); float uvScale = Mathf.Max(.01f, textureSize);
        foreach (var outline in outlines)
        {
            var upper = new Ring(); for (int i = 0; i < outline.points.Count; i++) { Vector3 p = outline.points[i]; upper.t.Add(outline.distance[i] / outline.length); upper.ids.Add(Add(p, new Vector2((p.x + p.z) / uvScale, p.y / uvScale), 0)); }
            float[] rowDepth = new float[rows + 1]; rowDepth[rows] = 1; for (int r = 1; r < rows; r++) rowDepth[r] = (r + Signed() * Mathf.Clamp(verticalIrregularity, 0, .45f)) / rows;
            int baseCount = Mathf.Max(3, Mathf.CeilToInt(outline.length / Mathf.Max(.001f, rockFaceWidth)));
            for (int row = 1; row <= rows; row++)
            {
                float variation = 1 + Signed() * Mathf.Clamp(ringCountVariation, 0, .4f); int count = Mathf.Clamp(Mathf.RoundToInt(baseCount * variation), 3, Mathf.Clamp(maxRingVertices, 16, 4096)); var lower = new Ring();
                var ringFractions = new float[count];
                ringFractions[0] = 0f;
                for (int i = 1; i < count; i++)
                {
                    float stagger = row % 2 == 0 ? -.2f : .2f;
                    float jitter = Signed() * Mathf.Clamp(horizontalIrregularity, 0, .45f);
                    ringFractions[i] = Mathf.Clamp(
                        (i + stagger + jitter) / count,
                        0.0001f,
                        0.9999f
                    );
                }
                Array.Sort(ringFractions, 1, count - 1);

                for (int i = 0; i < count; i++)
                {
                    float t = ringFractions[i];
                    outline.At(t, out Vector3 top, out Vector3 outward); float d = rowDepth[row]; if (row < rows) { float gap = Mathf.Min(rowDepth[row] - rowDepth[row - 1], rowDepth[row + 1] - rowDepth[row]); d += Signed() * gap * Mathf.Clamp(verticalIrregularity, 0, .45f); }
                    Vector3 p = Wall(top, outward, GetPull(top, centers), d); lower.t.Add(t); lower.ids.Add(Add(p, new Vector2((top.x + top.z) / uvScale, p.y / uvScale), d));
                }
                Connect(upper, lower); upper = lower;
            }
        }
        if (beveledFaceChance > 0 && bevelHeight > 0)
        {
            int[] old = tris.ToArray(); tris.Clear(); for (int i = 0; i < old.Length; i += 3)
            {
                int a = old[i], b = old[i + 1], c = old[i + 2]; bool rim = depths[a] <= borderDepth || depths[b] <= borderDepth || depths[c] <= borderDepth; bool bottom = depths[a] >= 1 || depths[b] >= 1 || depths[c] >= 1;
                if (rim || bottom || rng.NextDouble() >= Mathf.Clamp01(beveledFaceChance)) { Tri(a, b, c); continue; }
                Vector3 pa = verts[a], pb = verts[b], pc = verts[c], normal = Vector3.Cross(pb - pa, pc - pa).normalized, center = (pa + pb + pc) / 3; Vector2 centerUV = (uvs[a] + uvs[b] + uvs[c]) / 3; float shortest = Mathf.Min(Vector3.Distance(pa, pb), Mathf.Min(Vector3.Distance(pb, pc), Vector3.Distance(pc, pa))); float h = Mathf.Min(bevelHeight, shortest * .15f), inset = Mathf.Clamp(bevelInset, .01f, .4f), dep = (depths[a] + depths[b] + depths[c]) / 3;
                int ia = Add(Vector3.Lerp(pa, center, inset) + normal * h, Vector2.Lerp(uvs[a], centerUV, inset), dep), ib = Add(Vector3.Lerp(pb, center, inset) + normal * h, Vector2.Lerp(uvs[b], centerUV, inset), dep), ic = Add(Vector3.Lerp(pc, center, inset) + normal * h, Vector2.Lerp(uvs[c], centerUV, inset), dep);
                Tri(ia, ib, ic); Tri(a, b, ib); Tri(a, ib, ia); Tri(b, c, ic); Tri(b, ic, ib); Tri(c, a, ia); Tri(c, ia, ic);
            }
        }
        if (tris.Count == 0) { Debug.LogError("No wall triangles generated.", this); return null; }
        if (generateSpikes && smallSpikeChance > 0f && smallSpikeDepth > 0f)
        {
            var spikeRng = new System.Random(seed ^ 735391);
            int originalIndexCount = tris.Count;
            for (int i = 0; i < originalIndexCount; i += 3)
            {
                int a = tris[i], b = tris[i + 1], c = tris[i + 2];
                if (depths[a] < 1f && depths[b] < 1f && depths[c] < 1f)
                    continue;

                Vector3 pa = verts[a], pb = verts[b], pc = verts[c];
                Vector3 normal = Vector3.Cross(pb - pa, pc - pa).normalized;
                if (normal.y > -0.25f || spikeRng.NextDouble() >= smallSpikeChance)
                    continue;

                float shortestEdge = Mathf.Min((pb - pa).magnitude, (pc - pb).magnitude, (pa - pc).magnitude);
                float length = Mathf.Min(smallSpikeDepth, shortestEdge * 1.5f);
                length *= Mathf.Lerp(0.55f, 1f, (float)spikeRng.NextDouble());

                // Inset the base so the spike blends into the face without opening the cliff mesh.
                Vector3 center = (pa + pb + pc) / 3f;
                Vector2 centerUV = (uvs[a] + uvs[b] + uvs[c]) / 3f;
                const float inset = 0.35f;
                int ia = Add(Vector3.Lerp(pa, center, inset), Vector2.Lerp(uvs[a], centerUV, inset), 1f);
                int ib = Add(Vector3.Lerp(pb, center, inset), Vector2.Lerp(uvs[b], centerUV, inset), 1f);
                int ic = Add(Vector3.Lerp(pc, center, inset), Vector2.Lerp(uvs[c], centerUV, inset), 1f);
                int tip = Add(center + Vector3.down * length, centerUV + Vector2.down * (length / uvScale), 1f);

                tris[i] = ia;
                tris[i + 1] = ib;
                tris[i + 2] = tip;
                Tri(ib, ic, tip);
                Tri(ic, ia, tip);
                Tri(a, b, ib);
                Tri(a, ib, ia);
                Tri(b, c, ic);
                Tri(b, ic, ib);
                Tri(c, a, ia);
                Tri(c, ia, ic);
            }
        }
        if (flatShading) { var fv = new List<Vector3>(tris.Count); var fu = new List<Vector2>(tris.Count); var ft = new List<int>(tris.Count); for (int i = 0; i < tris.Count; i++) { fv.Add(verts[tris[i]]); fu.Add(uvs[tris[i]]); ft.Add(i); } verts = fv; uvs = fu; tris = ft; }
        var mesh = new Mesh { name = "Floating Island Cliffs", indexFormat = verts.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; mesh.SetVertices(verts); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0); mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds(); return mesh;
    }

    [ContextMenu("Generate Preview")]
    public void GeneratePreview()
    {
#if UNITY_EDITOR
        if (Application.isPlaying || !Validate())
            return;

        Mesh built = BuildMesh();
        if (built == null)
            return;

        ClearPreview();
        previewMesh = built;
        previewObject = CreateCliffs("Floating Island Cliffs Preview", previewMesh);
        EditorUtility.SetDirty(this);
        SceneView.RepaintAll();
#endif
    }
    [ContextMenu("Clear Preview")]
    public void ClearPreview()
    {
#if UNITY_EDITOR
        if (Application.isPlaying) return; if (previewObject != null) DestroyImmediate(previewObject); if (previewMesh != null && !AssetDatabase.Contains(previewMesh)) DestroyImmediate(previewMesh); previewObject = null; previewMesh = null; EditorUtility.SetDirty(this);
#endif
    }
    [ContextMenu("Save Mesh And Prefab")]
    public void SaveMeshAndPrefab()
    {
#if UNITY_EDITOR
        if (Application.isPlaying) return; ClearPreview(); GeneratePreview(); if (previewMesh == null) return; string chosen = EditorUtility.SaveFilePanelInProject("Save Floating Island Cliffs", "FloatingIslandCliffs", "prefab", "Choose where to save the cliffs."); if (string.IsNullOrEmpty(chosen)) return;
        string prefabPath = AssetDatabase.GenerateUniqueAssetPath(chosen), meshPath = AssetDatabase.GenerateUniqueAssetPath(Path.ChangeExtension(prefabPath, ".asset")); Mesh saved = Instantiate(previewMesh); saved.name = Path.GetFileNameWithoutExtension(meshPath); AssetDatabase.CreateAsset(saved, meshPath); GameObject baked = new GameObject(Path.GetFileNameWithoutExtension(prefabPath));
        try { baked.AddComponent<MeshFilter>().sharedMesh = saved; baked.AddComponent<MeshRenderer>().sharedMaterial = wallMaterial; if (addMeshCollider) baked.AddComponent<MeshCollider>().sharedMesh = saved; GameObject prefab = PrefabUtility.SaveAsPrefabAsset(baked, prefabPath, out bool success); AssetDatabase.SaveAssets(); if (!success) { Debug.LogError("Mesh saved, but prefab saving failed.", this); return; } EditorGUIUtility.PingObject(prefab); Debug.Log("Saved cliffs:\n" + prefabPath + "\n" + meshPath, this); } finally { DestroyImmediate(baked); }
#endif
    }

    [ContextMenu("Export OBJ")]
    public void ExportOBJ()
    {
#if UNITY_EDITOR
        if (Application.isPlaying) return; if (!Validate()) return; ClearPreview(); GeneratePreview(); if (previewMesh == null) return;
        string path = EditorUtility.SaveFilePanel("Export Floating Island OBJ", Application.dataPath, "FloatingIslandCliffs", "obj"); if (string.IsNullOrEmpty(path)) return;
        try { WriteOBJ(previewMesh, path); AssetDatabase.Refresh(); EditorUtility.RevealInFinder(path); Debug.Log("Exported OBJ:\n" + path, this); } catch (Exception e) { Debug.LogError("OBJ export failed: " + e.Message, this); }
#endif
    }
    private static void WriteOBJ(Mesh mesh, string path)
    {
        CultureInfo culture = CultureInfo.InvariantCulture; string F(float v) => v.ToString("R", culture); Vector3[] vertices = mesh.vertices, normals = mesh.normals; Vector2[] uv = mesh.uv; bool hasUV = uv.Length == vertices.Length, hasNormals = normals.Length == vertices.Length;
        const float weldTolerance = 0.00001f;
        var weldedIndices = new int[vertices.Length];
        var weldedPositions = new List<Vector3>();
        var spatialHash = new Dictionary<Vector3Int, List<int>>();
        float toleranceSquared = weldTolerance * weldTolerance;
        for (int i = 0; i < vertices.Length; i++)
        {
            Vector3Int cell = PositionKey(vertices[i], weldTolerance);
            int found = -1;
            for (int x = -1; x <= 1 && found < 0; x++)
                for (int y = -1; y <= 1 && found < 0; y++)
                    for (int z = -1; z <= 1 && found < 0; z++)
                    {
                        Vector3Int neighbor = cell + new Vector3Int(x, y, z);
                        if (!spatialHash.TryGetValue(neighbor, out List<int> candidates)) continue;
                        foreach (int candidate in candidates)
                        {
                            if ((weldedPositions[candidate] - vertices[i]).sqrMagnitude <= toleranceSquared)
                            { found = candidate; break; }
                        }
                    }
            if (found < 0)
            {
                found = weldedPositions.Count;
                weldedPositions.Add(vertices[i]);
                if (!spatialHash.TryGetValue(cell, out List<int> bucket))
                { bucket = new List<int>(); spatialHash.Add(cell, bucket); }
                bucket.Add(found);
            }
            weldedIndices[i] = found;
        }
        using (var w = new StreamWriter(path, false, new UTF8Encoding(false)))
        {
            w.WriteLine("# Floating Island Generator OBJ; matching positions welded for editing"); w.WriteLine("o FloatingIslandCliffs");
            // Mirror X when exporting and reverse face order to preserve handedness.
            foreach (Vector3 v in weldedPositions) w.WriteLine("v " + F(-v.x) + " " + F(v.y) + " " + F(v.z));
            if (hasUV) foreach (Vector2 t in uv) w.WriteLine("vt " + F(t.x) + " " + F(t.y));
            if (hasNormals) foreach (Vector3 n in normals) w.WriteLine("vn " + F(-n.x) + " " + F(n.y) + " " + F(n.z));
            string Ref(int i) { string v = (weldedIndices[i] + 1).ToString(culture), n = (i + 1).ToString(culture); if (hasUV && hasNormals) return v + "/" + n + "/" + n; if (hasUV) return v + "/" + n; if (hasNormals) return v + "//" + n; return v; }
            for (int s = 0; s < mesh.subMeshCount; s++) { w.WriteLine("g Surface_" + s); int[] tri = mesh.GetTriangles(s); for (int i = 0; i < tri.Length; i += 3) w.WriteLine("f " + Ref(tri[i]) + " " + Ref(tri[i + 2]) + " " + Ref(tri[i + 1])); }
        }
    }
}

#if UNITY_EDITOR
[CustomEditor(typeof(FloatingIslandGenerator))]
public class FloatingIslandGeneratorEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector(); var generator = (FloatingIslandGenerator)target; EditorGUILayout.Space(); using (new EditorGUI.DisabledScope(Application.isPlaying))
        {
            if (GUILayout.Button("Generate Preview")) generator.GeneratePreview();
            if (GUILayout.Button("Save Mesh And Prefab")) generator.SaveMeshAndPrefab();
            if (GUILayout.Button("Export OBJ")) generator.ExportOBJ();
            if (GUILayout.Button("Clear Preview")) generator.ClearPreview();
        }
    }
}
#endif

using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Builds a flat top, irregular bevel, two faceted wall bands and a tapered base.</summary>
internal static class GroundrockRockGeometry
{
    private struct Sample
    {
        public Vector2 position, outward;
        public float chip;
    }

    internal static bool Build(GroundrockPlatform p, List<Vector2> outline, Mesh mesh, out string error)
    {
        error = null;
        foreach (float value in new[] { p.bevelWidth, p.bevelDepth, p.bevelVariation, p.facetSize,
            p.edgeRoughness, p.sideRoughness, p.bottomInset, p.sideTextureScale })
            if (float.IsNaN(value) || float.IsInfinity(value) || value < 0)
            { error = "Rock border settings must be finite, nonnegative values."; return false; }
        if (p.facetSize < 0.05f || p.sideTextureScale < 0.01f)
        { error = "Facet Size must be at least 0.05 and Side Texture Scale at least 0.01."; return false; }

        float perimeter = 0;
        for (int i = 0; i < outline.Count; i++) perimeter += Vector2.Distance(outline[i], outline[(i + 1) % outline.Count]);
        float spacing = Mathf.Max(p.facetSize, perimeter / 512f);
        var samples = new List<Sample>();
        for (int i = 0; i < outline.Count; i++)
        {
            Vector2 a = outline[i], b = outline[(i + 1) % outline.Count];
            Vector2 outwardA = Miter(outline[(i + outline.Count - 1) % outline.Count], a, b);
            Vector2 outwardB = Miter(a, b, outline[(i + 2) % outline.Count]);
            int segments = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, b) / spacing));
            for (int j = 0; j < segments; j++)
            {
                float t = (float)j / segments;
                samples.Add(new Sample
                {
                    position = Vector2.Lerp(a, b, t),
                    outward = Vector2.Lerp(outwardA, outwardB, t),
                    // Authored control points remain on the flat top's exact boundary.
                    chip = Mathf.Sin(t * Mathf.PI) * Mathf.Min(p.edgeRoughness, Vector2.Distance(a,b) / segments * 0.2f)
                });
            }
        }

        var rings = new Vector3[4][];
        for (int r = 0; r < 4; r++) rings[r] = new Vector3[samples.Count];
        var topOutline = new List<Vector2>();
        var baseOutline = new List<Vector2>();
        List<int> topTriangles = null, baseTriangles = null;
        // Tight notches can make polygon offsets overlap. Reduce offsets until all rings
        // are simple and their connecting faces point outward, rather than breaking the mesh.
        bool valid = false;
        for (int attempt = 0; attempt <= 9; attempt++)
        {
            float amount = attempt == 9 ? 0 : Mathf.Pow(0.5f, attempt);
            FillRings(p, samples, rings, amount);
            valid = true;
            for (int r = 0; r < 4; r++)
            {
                var projected = new List<Vector2>();
                foreach (Vector3 v in rings[r]) projected.Add(new Vector2(v.x, v.z));
                if (!GroundrockPlatform.ValidateOutline(projected, out _, out _, 1024)) { valid = false; break; }
                if (r == 0) topOutline = projected;
                if (r == 3) baseOutline = projected;
            }
            if (!valid || !FacesPointOutward(rings, samples)) continue;
            valid = GroundrockPlatform.ValidateOutline(topOutline, out double topEpsilon, out _, 1024) &&
                    GroundrockPlatform.Triangulate(topOutline, topEpsilon, out topTriangles) &&
                    GroundrockPlatform.ValidateOutline(baseOutline, out double baseEpsilon, out _, 1024) &&
                    GroundrockPlatform.Triangulate(baseOutline, baseEpsilon, out baseTriangles);
            if (valid) break;
        }
        if (!valid) { error = "Rock borders could not fit this outline. Increase spacing between narrow boundary features."; return false; }

        var vertices = new List<Vector3>();
        var uv = new List<Vector2>();
        var colors = new List<Color>();
        var topIndices = new List<int>();
        var sideIndices = new List<int>();
        for (int i = 0; i < samples.Count; i++)
        {
            vertices.Add(rings[0][i]); uv.Add(topOutline[i] / p.textureScale); colors.Add(Color.white);
        }
        topIndices.AddRange(topTriangles);
        float distance = 0;
        for (int i = 0; i < samples.Count; i++)
        {
            int next = (i + 1) % samples.Count;
            float end = distance + Vector2.Distance(samples[i].position, samples[next].position) / p.sideTextureScale;
            for (int band = 0; band < 3; band++)
            {
                float tone = band == 0 ? Mathf.Lerp(0.91f, 1f, Noise(i, 41, p.rockSeed)) :
                    Mathf.Lerp(0.72f, 1f, Noise(i, band + 49, p.rockSeed));
                int start = vertices.Count;
                Vector3 a = rings[band][i], b = rings[band][next], c = rings[band + 1][i], d = rings[band + 1][next];
                vertices.AddRange(new[] { a, b, c, d });
                if (band == 0)
                {
                    foreach (Vector3 v in new[] { a, b, c, d }) uv.Add(new Vector2(v.x, v.z) / p.textureScale);
                }
                else
                {
                    uv.Add(new Vector2(distance, (a.y - p.bottomHeight) / p.sideTextureScale));
                    uv.Add(new Vector2(end, (b.y - p.bottomHeight) / p.sideTextureScale));
                    uv.Add(new Vector2(distance, (c.y - p.bottomHeight) / p.sideTextureScale));
                    uv.Add(new Vector2(end, (d.y - p.bottomHeight) / p.sideTextureScale));
                }
                for (int v = 0; v < 4; v++) colors.Add(new Color(tone, tone, tone, 1));
                // Vertices are split between facets, so their normals retain the rocky edges.
                var triangles = band == 0 ? topIndices : sideIndices;
                triangles.AddRange(new[] { start, start + 1, start + 2, start + 1, start + 3, start + 2 });
            }
            distance = end;
        }
        if (p.closeBottom)
        {
            int start = vertices.Count;
            foreach (Vector3 v in rings[3])
            {
                vertices.Add(v); uv.Add(new Vector2(v.x, v.z) / p.sideTextureScale);
                colors.Add(new Color(0.75f,0.75f,0.75f,1));
            }
            for (int i = 0; i < baseTriangles.Count; i += 3)
                sideIndices.AddRange(new[] { start + baseTriangles[i], start + baseTriangles[i + 2], start + baseTriangles[i + 1] });
        }
        mesh.Clear();
        mesh.SetVertices(vertices); mesh.SetUVs(0, uv); mesh.SetColors(colors);
        mesh.subMeshCount = 2;
        mesh.SetTriangles(topIndices, 0); mesh.SetTriangles(sideIndices, 1);
        return true;
    }

    private static void FillRings(GroundrockPlatform p, List<Sample> samples, Vector3[][] rings, float amount)
    {
        float h = p.topHeight - p.bottomHeight;
        float variation = Mathf.Clamp01(p.bevelVariation);
        for (int i = 0; i < samples.Count; i++)
        {
            Sample s = samples[i];
            float n = Noise(i, 11, p.rockSeed) * 2 - 1;
            float bevel = Mathf.Clamp(p.bevelDepth * (1 + n * variation * 0.45f), h * 0.04f, h * 0.42f);
            float chip = s.chip * (Noise(i, 17, p.rockSeed) * 2 - 1);
            float shoulder = p.bevelWidth * (1 + n * variation * 0.55f);
            float waist = p.bevelWidth * 0.35f + p.sideRoughness * (Noise(i, 23, p.rockSeed) * 2 - 1);
            float bottom = -p.bottomInset * (1 + n * variation * 0.3f);
            float[] offsets = { chip, shoulder, waist, bottom };
            float[] heights = { p.topHeight, p.topHeight - bevel,
                p.bottomHeight + h * (0.27f + Noise(i, 31, p.rockSeed) * 0.14f), p.bottomHeight };
            for (int r = 0; r < 4; r++)
            {
                Vector2 xz = s.position + s.outward * (offsets[r] * amount);
                rings[r][i] = new Vector3(xz.x, heights[r], xz.y);
            }
        }
    }

    private static bool FacesPointOutward(Vector3[][] rings, List<Sample> samples)
    {
        for (int r = 0; r < 3; r++)
            for (int i = 0; i < samples.Count; i++)
            {
                int next = (i + 1) % samples.Count;
                Vector2 edge = samples[next].position - samples[i].position;
                Vector3 outward = new Vector3(edge.y, 0, -edge.x);
                Vector3 a = rings[r][i], b = rings[r][next], c = rings[r + 1][i], d = rings[r + 1][next];
                if (Vector3.Dot(Vector3.Cross(b-a,c-a),outward) <= 0 ||
                    Vector3.Dot(Vector3.Cross(d-b,c-b),outward) <= 0) return false;
            }
        return true;
    }

    private static Vector2 Miter(Vector2 prev, Vector2 current, Vector2 next)
    {
        Vector2 a = (current-prev).normalized, b = (next-current).normalized;
        Vector2 n1 = new Vector2(a.y,-a.x), n2 = new Vector2(b.y,-b.x);
        Vector2 miter = (n1+n2) / Mathf.Max(0.05f, 1 + Vector2.Dot(n1,n2));
        return Vector2.ClampMagnitude(miter, 2.5f);
    }

    private static float Noise(int index, int salt, int seed)
    {
        unchecked
        {
            uint h = (uint)seed ^ ((uint)index * 374761393u) ^ ((uint)salt * 668265263u);
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return (h & 0x00ffffffu) / 16777215f;
        }
    }
}

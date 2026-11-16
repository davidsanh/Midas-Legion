using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Retriangulates nearly coplanar heightfield patches. Keeps every patch boundary
/// edge and existing UV, and never moves a vertex. Patches with holes are split;
/// any patch that cannot be safely triangulated is left unchanged.
/// </summary>
public static class FlatTerrainMeshSimplifier
{
    // Bound work per patch, including ear clipping.
    private const int MaxPatchTriangles = 4096;
    private const int MaxBoundaryVertices = 1024;

    public static void Simplify(Mesh mesh, float heightError, float normalAngle)
    {
        if (mesh == null || mesh.subMeshCount != 1) return;
        var positions = new List<Vector3>(mesh.vertexCount);
        var uvs = new List<Vector2>(mesh.vertexCount);
        var normals = new List<Vector3>(mesh.vertexCount);
        var indices = new List<int>((int)mesh.GetIndexCount(0));
        mesh.GetVertices(positions);
        mesh.GetUVs(0, uvs);
        mesh.GetNormals(normals);
        mesh.GetTriangles(indices, 0);
        int triangleCount = indices.Count / 3;
        if (triangleCount < 4 || uvs.Count != positions.Count) return;

        var adjacent = new int[indices.Count];
        for (int i = 0; i < adjacent.Length; i++) adjacent[i] = -1;
        var edges = new Dictionary<ulong, int>();
        for (int t = 0; t < triangleCount; t++)
        {
            for (int e = 0; e < 3; e++)
            {
                int slot = t * 3 + e;
                int a = indices[slot], b = indices[t * 3 + (e + 1) % 3];
                if (a == b) continue;
                ulong key = EdgeKey(a, b);
                if (edges.TryGetValue(key, out int other))
                {
                    // Only join faces whose shared edge has opposite winding.
                    if (indices[other] == b && indices[other / 3 * 3 + (other % 3 + 1) % 3] == a)
                    {
                        adjacent[slot] = other / 3;
                        adjacent[other] = t;
                    }
                    edges.Remove(key);
                }
                else edges.Add(key, slot);
            }
        }
        edges.Clear();

        var owner = new int[triangleCount];
        var patch = new List<int>(MaxPatchTriangles);
        var boundary = new List<int>();
        var next = new Dictionary<int, int>();
        var replacement = new List<int>();
        var output = new List<int>(indices.Count);
        double tolerance = Math.Max(0, heightError) * 0.5;
        double cosAngle = Math.Cos(Math.Max(0, Math.Min(5, normalAngle)) * Math.PI / 180);
        int splitId = 0;

        for (int seed = 0; seed < triangleCount; seed++)
        {
            if (owner[seed] != 0) continue;
            int id = seed + 1;
            patch.Clear(); patch.Add(seed); owner[seed] = id;
            bool valid = Plane.TryCreate(positions, indices, seed, out Plane plane);
            for (int cursor = 0; valid && cursor < patch.Count; cursor++)
            {
                int triangle = patch[cursor];
                for (int edge = 0; edge < 3 && patch.Count < MaxPatchTriangles; edge++)
                {
                    int neighbor = adjacent[triangle * 3 + edge];
                    if (neighbor < 0 || owner[neighbor] != 0 ||
                        !plane.Accepts(positions, normals, indices, neighbor, tolerance, cosAngle)) continue;
                    owner[neighbor] = id;
                    patch.Add(neighbor);
                }
            }

            EmitPatch(patch, positions, indices, adjacent, owner, id, next, boundary,
                replacement, output, ref splitId, 0);
        }

        if (output.Count >= indices.Count) return;
        // Remove unused interior vertices while retaining all original boundary UVs.
        var remap = new int[positions.Count];
        for (int i = 0; i < remap.Length; i++) remap[i] = -1;
        var compactPositions = new List<Vector3>();
        var compactUVs = new List<Vector2>();
        var compactNormals = new List<Vector3>();
        for (int i = 0; i < output.Count; i++)
        {
            int old = output[i];
            if (remap[old] < 0)
            {
                remap[old] = compactPositions.Count;
                compactPositions.Add(positions[old]); compactUVs.Add(uvs[old]);
                if (normals.Count == positions.Count) compactNormals.Add(normals[old]);
            }
            output[i] = remap[old];
        }
        mesh.Clear();
        mesh.indexFormat = compactPositions.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
        mesh.SetVertices(compactPositions);
        mesh.SetUVs(0, compactUVs);
        mesh.SetTriangles(output, 0, false);
        // Preserve the original shading at every retained vertex, especially seams.
        if (compactNormals.Count == compactPositions.Count) mesh.SetNormals(compactNormals);
        else mesh.RecalculateNormals();
        mesh.RecalculateBounds();
    }

    private static void EmitPatch(List<int> patch, List<Vector3> positions, List<int> indices,
        int[] adjacent, int[] owner, int id, Dictionary<int, int> next, List<int> boundary,
        List<int> replacement, List<int> output, ref int splitId, int depth)
    {
        replacement.Clear();
        if (patch.Count >= 4 && GetBoundary(patch, indices, adjacent, owner, id, next, boundary) &&
            boundary.Count - 2 < patch.Count && Triangulate(boundary, positions, replacement))
        {
            output.AddRange(replacement);
            return;
        }
        // A plain can surround a lake or mountain. Split such patches spatially
        // rather than filling their holes or giving up on the entire plain.
        if (patch.Count >= 8 && depth < 8)
        {
            double minX = double.MaxValue, maxX = double.MinValue;
            double minZ = double.MaxValue, maxZ = double.MinValue;
            foreach (int t in patch)
            {
                Vector3 a = positions[indices[t * 3]], b = positions[indices[t * 3 + 1]], c = positions[indices[t * 3 + 2]];
                double x = ((double)a.x + b.x + c.x) / 3, z = ((double)a.z + b.z + c.z) / 3;
                minX = Math.Min(minX, x); maxX = Math.Max(maxX, x);
                minZ = Math.Min(minZ, z); maxZ = Math.Max(maxZ, z);
            }
            bool splitX = maxX - minX >= maxZ - minZ;
            double middle = splitX ? (minX + maxX) * 0.5 : (minZ + maxZ) * 0.5;
            var left = new List<int>(); var right = new List<int>();
            foreach (int t in patch)
            {
                Vector3 a = positions[indices[t * 3]], b = positions[indices[t * 3 + 1]], c = positions[indices[t * 3 + 2]];
                double coordinate = splitX ? ((double)a.x + b.x + c.x) / 3 : ((double)a.z + b.z + c.z) / 3;
                (coordinate < middle ? left : right).Add(t);
            }
            if (left.Count > 0 && right.Count > 0)
            {
                int leftId = --splitId, rightId = --splitId;
                foreach (int t in left) owner[t] = leftId;
                foreach (int t in right) owner[t] = rightId;
                EmitPatch(left, positions, indices, adjacent, owner, leftId, next, boundary, replacement, output, ref splitId, depth + 1);
                EmitPatch(right, positions, indices, adjacent, owner, rightId, next, boundary, replacement, output, ref splitId, depth + 1);
                return;
            }
        }
        foreach (int t in patch)
        {
            output.Add(indices[t * 3]); output.Add(indices[t * 3 + 1]); output.Add(indices[t * 3 + 2]);
        }
    }

    private static ulong EdgeKey(int a, int b) => a < b ? ((ulong)(uint)a << 32) | (uint)b : ((ulong)(uint)b << 32) | (uint)a;

    private static bool GetBoundary(List<int> patch, List<int> indices, int[] adjacent,
        int[] owner, int id, Dictionary<int, int> next, List<int> boundary)
    {
        next.Clear(); boundary.Clear();
        foreach (int t in patch)
            for (int e = 0; e < 3; e++)
            {
                int neighbor = adjacent[t * 3 + e];
                if (neighbor >= 0 && owner[neighbor] == id) continue;
                int a = indices[t * 3 + e], b = indices[t * 3 + (e + 1) % 3];
                if (a == b || next.ContainsKey(a)) return false;
                next.Add(a, b);
            }
        if (next.Count < 3 || next.Count > MaxBoundaryVertices) return false;
        int start = -1;
        foreach (int vertex in next.Keys) { start = vertex; break; }
        int current = start;
        do
        {
            boundary.Add(current);
            if (!next.TryGetValue(current, out current) || boundary.Count > next.Count) return false;
        } while (current != start);
        // More than one loop means a hole: preserve the original patch.
        return boundary.Count == next.Count;
    }

    private static double Cross(Vector3 a, Vector3 b, Vector3 c) =>
        ((double)b.x - a.x) * ((double)c.z - a.z) - ((double)b.z - a.z) * ((double)c.x - a.x);

    private static bool Triangulate(List<int> polygon, List<Vector3> positions, List<int> result)
    {
        double area = 0;
        Vector3 origin = positions[polygon[0]];
        for (int i = 1; i + 1 < polygon.Count; i++)
            area += Cross(origin, positions[polygon[i]], positions[polygon[i + 1]]);
        if (area == 0) return false;
        double sign = area > 0 ? 1 : -1;
        double epsilon = Math.Abs(area) * 1e-12;
        while (polygon.Count > 3)
        {
            bool found = false;
            for (int i = 0; i < polygon.Count; i++)
            {
                int previous = (i + polygon.Count - 1) % polygon.Count, following = (i + 1) % polygon.Count;
                Vector3 a = positions[polygon[previous]], b = positions[polygon[i]], c = positions[polygon[following]];
                if (sign * Cross(a, b, c) <= epsilon) continue;
                bool occupied = false;
                for (int j = 0; j < polygon.Count; j++)
                {
                    if (j == previous || j == i || j == following) continue;
                    Vector3 p = positions[polygon[j]];
                    // Include points on the ear's edges so no boundary vertex is
                    // skipped, even along a straight coastline or patch seam.
                    if (sign * Cross(a, b, p) >= -epsilon && sign * Cross(b, c, p) >= -epsilon &&
                        sign * Cross(c, a, p) >= -epsilon) { occupied = true; break; }
                }
                if (occupied) continue;
                result.Add(polygon[previous]); result.Add(polygon[i]); result.Add(polygon[following]);
                polygon.RemoveAt(i); found = true; break;
            }
            if (!found) return false;
        }
        if (sign * Cross(positions[polygon[0]], positions[polygon[1]], positions[polygon[2]]) <= epsilon) return false;
        result.AddRange(polygon);
        return true;
    }

    private readonly struct Plane
    {
        private readonly Vector3 origin;
        private readonly double slopeX, slopeZ, normalLength;
        private Plane(Vector3 origin, double slopeX, double slopeZ)
        {
            this.origin = origin; this.slopeX = slopeX; this.slopeZ = slopeZ;
            normalLength = Math.Sqrt(slopeX * slopeX + slopeZ * slopeZ + 1);
        }
        public static bool TryCreate(List<Vector3> positions, List<int> indices, int triangle, out Plane plane)
        {
            Vector3 a = positions[indices[triangle * 3]], b = positions[indices[triangle * 3 + 1]], c = positions[indices[triangle * 3 + 2]];
            double determinant = Cross(a, b, c);
            if (Math.Abs(determinant) < 1e-20) { plane = default; return false; }
            double bx = (double)b.x - a.x, bz = (double)b.z - a.z, by = (double)b.y - a.y;
            double cx = (double)c.x - a.x, cz = (double)c.z - a.z, cy = (double)c.y - a.y;
            plane = new Plane(a, (by * cz - cy * bz) / determinant, (bx * cy - cx * by) / determinant);
            return true;
        }
        public bool Accepts(List<Vector3> positions, List<Vector3> normals, List<int> indices, int triangle, double tolerance, double cosAngle)
        {
            if (!TryCreate(positions, indices, triangle, out Plane other)) return false;
            double dot = (slopeX * other.slopeX + slopeZ * other.slopeZ + 1) / (normalLength * other.normalLength);
            if (dot + 1e-12 < cosAngle) return false;
            for (int corner = 0; corner < 3; corner++)
            {
                Vector3 p = positions[indices[triangle * 3 + corner]];
                if (normals.Count == positions.Count)
                {
                    Vector3 n = normals[indices[triangle * 3 + corner]];
                    if ((-slopeX * n.x + n.y - slopeZ * n.z) / normalLength + 1e-12 < cosAngle) return false;
                }
                double predicted = origin.y + slopeX * ((double)p.x - origin.x) + slopeZ * ((double)p.z - origin.z);
                // Both old and replacement triangles stay within half the error
                // of this one fixed plane: their mutual height error is bounded.
                if (Math.Abs(p.y - predicted) > tolerance) return false;
            }
            return true;
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Deletes vertices by retriangulating their neighbors on the heightfield.</summary>
internal static class WorldMapVertexReducer
{
    private const int MaximumPasses = 64;
    private const int MaximumNeighbors = 24;
    private const double CoordinateTolerance = 1e-9;

    public static void Reduce(Mesh mesh, float heightLimit, Predicate<Vector2> preserveVertex = null)
    {
        if (mesh.subMeshCount != 1 || mesh.GetIndexCount(0) < 9)
            return;

        var positions = new List<Vector3>(mesh.vertexCount);
        var textureCoordinates = new List<Vector2>(mesh.vertexCount);
        var normals = new List<Vector3>(mesh.vertexCount);
        var indices = new List<int>((int)mesh.GetIndexCount(0));
        mesh.GetVertices(positions);
        mesh.GetUVs(0, textureCoordinates);
        mesh.GetNormals(normals);
        mesh.GetTriangles(indices, 0);
        if (textureCoordinates.Count != positions.Count)
            return;

        int originalIndexCount = indices.Count;
        var errors = new double[indices.Count / 3];
        var first = new int[positions.Count];
        var blocked = new bool[positions.Count];
        var protectedVertices = new bool[positions.Count];
        if (preserveVertex != null)
        {
            for (int i = 0; i < protectedVertices.Length; i++)
                protectedVertices[i] = preserveVertex(textureCoordinates[i]);
        }
        var next = new Dictionary<int, int>(MaximumNeighbors);
        var incoming = new HashSet<int>();
        var ring = new List<int>(MaximumNeighbors);
        var polygon = new List<int>(MaximumNeighbors);
        var replacement = new List<int>();
        var boundaryVertices = new List<int>();
        var interiorVertices = new List<int>();
        var incident = new int[indices.Count];
        var removed = new bool[errors.Length];

        for (int pass = 0; pass < MaximumPasses && indices.Count >= 9; pass++)
        {
            for (int i = 0; i < first.Length; i++)
                first[i] = -1;
            Array.Clear(blocked, 0, blocked.Length);
            Array.Clear(removed, 0, errors.Length);
            for (int slot = 0; slot < indices.Count; slot++)
            {
                int vertex = indices[slot];
                incident[slot] = first[vertex];
                first[vertex] = slot;
            }

            boundaryVertices.Clear();
            interiorVertices.Clear();
            for (int vertex = 0; vertex < first.Length; vertex++)
            {
                if (!protectedVertices[vertex] && first[vertex] >= 0 && BuildRing(vertex, out bool boundary))
                    (boundary ? boundaryVertices : interiorVertices).Add(vertex);
            }

            var newIndices = new List<int>(indices.Count);
            var newErrors = new List<double>(errors.Length);
            RemoveVertices(boundaryVertices, true);
            RemoveVertices(interiorVertices, false);
            if (newIndices.Count == 0)
                break;

            for (int triangle = 0; triangle < errors.Length; triangle++)
            {
                if (removed[triangle])
                    continue;
                newIndices.Add(indices[triangle * 3]);
                newIndices.Add(indices[triangle * 3 + 1]);
                newIndices.Add(indices[triangle * 3 + 2]);
                newErrors.Add(errors[triangle]);
            }
            indices = newIndices;
            errors = newErrors.ToArray();

            void RemoveVertices(List<int> candidates, bool boundary)
            {
                foreach (int vertex in candidates)
                {
                    if (blocked[vertex] || !BuildRing(vertex, out _) ||
                        (boundary && !OnStraightBoundary(vertex, ring[0], ring[ring.Count - 1], positions, textureCoordinates)))
                        continue;

                    polygon.Clear();
                    polygon.AddRange(ring);
                    replacement.Clear();
                    if (!Triangulate(polygon, positions, replacement))
                        continue;

                    double inheritedError = 0;
                    for (int slot = first[vertex]; slot >= 0; slot = incident[slot])
                        inheritedError = Math.Max(inheritedError, errors[slot / 3]);

                    // The sum stays a bound on error against the original surface across repeated deletions.
                    double availableError = Math.Max(0, heightLimit) - inheritedError;
                    if (!MeasureError(vertex, ring, replacement, positions, textureCoordinates, availableError, out double error))
                        continue;

                    foreach (int neighbor in ring)
                        blocked[neighbor] = true;
                    for (int slot = first[vertex]; slot >= 0; slot = incident[slot])
                        removed[slot / 3] = true;
                    newIndices.AddRange(replacement);
                    for (int i = 0; i < replacement.Count; i += 3)
                        newErrors.Add(inheritedError + error);
                }
            }
        }

        if (indices.Count == originalIndexCount)
            return;

        var remap = new int[positions.Count];
        for (int i = 0; i < remap.Length; i++)
            remap[i] = -1;
        var vertices = new List<Vector3>();
        var uvs = new List<Vector2>();
        var retainedNormals = new List<Vector3>();
        for (int i = 0; i < indices.Count; i++)
        {
            int old = indices[i];
            if (remap[old] < 0)
            {
                remap[old] = vertices.Count;
                vertices.Add(positions[old]);
                uvs.Add(textureCoordinates[old]);
                if (normals.Count == positions.Count)
                    retainedNormals.Add(normals[old]);
            }
            indices[i] = remap[old];
        }

        mesh.Clear();
        mesh.indexFormat = vertices.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(indices, 0, false);
        if (retainedNormals.Count == vertices.Count)
            mesh.SetNormals(retainedNormals);
        else
            mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        bool BuildRing(int vertex, out bool boundary)
        {
            boundary = false;
            next.Clear();
            incoming.Clear();
            ring.Clear();
            int start = -1;
            for (int slot = first[vertex]; slot >= 0; slot = incident[slot])
            {
                int offset = slot % 3;
                int a = indices[slot - offset + (offset + 1) % 3];
                int b = indices[slot - offset + (offset + 2) % 3];
                if (a == b || a == vertex || b == vertex || next.Count >= MaximumNeighbors ||
                    !next.TryAdd(a, b) || !incoming.Add(b))
                    return false;
                start = a;
            }
            foreach (int from in next.Keys)
            {
                if (incoming.Contains(from))
                    continue;
                if (boundary)
                    return false;
                boundary = true;
                start = from;
            }
            int current = start;
            do
            {
                ring.Add(current);
                if (ring.Count > next.Count + 1)
                    return false;
                if (!next.TryGetValue(current, out current))
                    return boundary && ring.Count >= 3 && ring.Count == next.Count + 1;
            } while (current != start);
            return !boundary && ring.Count >= 3 && ring.Count == next.Count;
        }
    }

    private static bool OnStraightBoundary(int vertex, int first, int last, List<Vector3> positions,
        List<Vector2> uvs)
    {
        Vector3 a = positions[first], b = positions[vertex], c = positions[last];
        double dx = (double)c.x - a.x, dz = (double)c.z - a.z;
        double length = dx * dx + dz * dz;
        if (length == 0 || Cross(a, b, c) != 0)
            return false;
        double t = (((double)b.x - a.x) * dx + ((double)b.z - a.z) * dz) / length;
        // Keep coastlines and mask edges identical even when neighboring meshes reduce independently.
        return t > 0 && t < 1 && Math.Abs(b.y - (a.y + t * (c.y - a.y))) <= 1e-7 &&
            (uvs[vertex] - Vector2.LerpUnclamped(uvs[first], uvs[last], (float)t)).sqrMagnitude <= 1e-12f;
    }

    private static bool MeasureError(int vertex, List<int> ring, List<int> triangles, List<Vector3> positions,
        List<Vector2> uvs, double limit, out double error)
    {
        error = 0;
        bool covered = false;
        Vector3 center = positions[vertex];
        for (int i = 0; i < triangles.Count; i += 3)
        {
            int ia = triangles[i], ib = triangles[i + 1], ic = triangles[i + 2];
            Vector3 a = positions[ia], b = positions[ib], c = positions[ic];
            double area = Cross(a, b, c);
            double u = Cross(center, b, c) / area;
            double v = Cross(a, center, c) / area;
            double w = 1 - u - v;
            if (u >= -CoordinateTolerance && v >= -CoordinateTolerance && w >= -CoordinateTolerance)
            {
                covered = true;
                error = Math.Max(error, Math.Abs(center.y - (u * a.y + v * b.y + w * c.y)));
                if (Math.Abs(uvs[vertex].x - (u * uvs[ia].x + v * uvs[ib].x + w * uvs[ic].x)) > 1e-6 ||
                    Math.Abs(uvs[vertex].y - (u * uvs[ia].y + v * uvs[ib].y + w * uvs[ic].y)) > 1e-6)
                    return false;
            }

            // Linear height differences reach their extremes at the old center or a crossing of old and new edges.
            foreach (int neighbor in ring)
            {
                Vector3 end = positions[neighbor];
                error = Math.Max(error, CrossingError(center, end, a, b));
                error = Math.Max(error, CrossingError(center, end, b, c));
                error = Math.Max(error, CrossingError(center, end, c, a));
            }
            if (error > limit)
                return false;
        }
        return covered;
    }

    private static double CrossingError(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        double abX = (double)b.x - a.x, abZ = (double)b.z - a.z;
        double cdX = (double)d.x - c.x, cdZ = (double)d.z - c.z;
        double determinant = abX * cdZ - abZ * cdX;
        if (determinant == 0)
            return 0;
        double x = (double)c.x - a.x, z = (double)c.z - a.z;
        double t = (x * cdZ - z * cdX) / determinant;
        double u = (x * abZ - z * abX) / determinant;
        if (t <= 0 || t >= 1 || u <= 0 || u >= 1)
            return 0;
        return Math.Abs(a.y + t * ((double)b.y - a.y) - c.y - u * ((double)d.y - c.y));
    }

    private static bool Triangulate(List<int> polygon, List<Vector3> positions, List<int> triangles)
    {
        double area = 0;
        Vector3 origin = positions[polygon[0]];
        for (int i = 1; i + 1 < polygon.Count; i++)
            area += Cross(origin, positions[polygon[i]], positions[polygon[i + 1]]);
        if (area == 0)
            return false;
        double sign = Math.Sign(area);
        double epsilon = Math.Abs(area) * 1e-12;
        while (polygon.Count > 3)
        {
            int best = -1;
            double bestShape = 0;
            for (int i = 0; i < polygon.Count; i++)
            {
                int previous = (i + polygon.Count - 1) % polygon.Count, next = (i + 1) % polygon.Count;
                Vector3 a = positions[polygon[previous]], b = positions[polygon[i]], c = positions[polygon[next]];
                double corner = sign * Cross(a, b, c);
                if (corner <= epsilon)
                    continue;
                double shape = corner / ((b - a).sqrMagnitude + (c - b).sqrMagnitude + (a - c).sqrMagnitude);
                if (shape <= bestShape)
                    continue;
                bool occupied = false;
                for (int j = 0; j < polygon.Count; j++)
                {
                    if (j == previous || j == i || j == next)
                        continue;
                    Vector3 point = positions[polygon[j]];
                    if (sign * Cross(a, b, point) >= -epsilon && sign * Cross(b, c, point) >= -epsilon &&
                        sign * Cross(c, a, point) >= -epsilon)
                    {
                        occupied = true;
                        break;
                    }
                }
                if (!occupied)
                {
                    best = i;
                    bestShape = shape;
                }
            }
            if (best < 0)
                return false;
            triangles.Add(polygon[(best + polygon.Count - 1) % polygon.Count]);
            triangles.Add(polygon[best]);
            triangles.Add(polygon[(best + 1) % polygon.Count]);
            polygon.RemoveAt(best);
        }
        if (sign * Cross(positions[polygon[0]], positions[polygon[1]], positions[polygon[2]]) <= epsilon)
            return false;
        triangles.AddRange(polygon);
        return true;
    }

    private static double Cross(Vector3 a, Vector3 b, Vector3 c) =>
        ((double)b.x - a.x) * ((double)c.z - a.z) - ((double)b.z - a.z) * ((double)c.x - a.x);
}

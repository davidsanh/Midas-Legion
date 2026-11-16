using System.Collections.Generic;
using UnityEngine;

public static class GroundSurfaceOutlineUtility
{
    public static bool TryRemove(IReadOnlyList<Vector2> outline, int index, out List<Vector2> result)
    {
        result = new List<Vector2>(outline);
        if (outline.Count <= 3 || index < 0 || index >= outline.Count) return false;
        result.RemoveAt(index);
        // A shortcut across a concave outline can cross other edges. Reject it.
        if (!GroundrockPlatform.ValidateOutline(result, out double epsilon, out _)) return false;
        var triangulationOutline = new List<Vector2>(result);
        double area = 0;
        for (int i = 0; i < result.Count; i++)
        {
            Vector2 a = result[i], b = result[(i + 1) % result.Count];
            area += (double)a.x * b.y - (double)b.x * a.y;
        }
        if (area < 0) triangulationOutline.Reverse();
        return GroundrockPlatform.Triangulate(triangulationOutline, epsilon, out _);
    }

    public static List<Vector2> Reduce(IReadOnlyList<Vector2> outline, int targetCount)
    {
        var result = new List<Vector2>(outline);
        targetCount = Mathf.Clamp(targetCount, 3, Mathf.Max(3, result.Count));
        while (result.Count > targetCount)
        {
            List<Vector2> best = null;
            var candidates = new List<KeyValuePair<int, float>>(result.Count);
            for (int i = 0; i < result.Count; i++)
            {
                Vector2 a = result[(i + result.Count - 1) % result.Count];
                Vector2 b = result[(i + 1) % result.Count];
                Vector2 edge = b - a;
                float t = edge.sqrMagnitude > 0 ? Mathf.Clamp01(Vector2.Dot(result[i] - a, edge) / edge.sqrMagnitude) : 0;
                float error = (result[i] - a - edge * t).sqrMagnitude;
                candidates.Add(new KeyValuePair<int, float>(i, error));
            }
            candidates.Sort((a, b) => a.Value != b.Value ? a.Value.CompareTo(b.Value) : a.Key.CompareTo(b.Key));
            foreach (var candidate in candidates)
                if (TryRemove(result, candidate.Key, out var reduced)) { best = reduced; break; }
            if (best == null) break;
            result = best;
        }
        return result;
    }
}

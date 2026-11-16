using UnityEngine;
using System.Collections.Generic;

/// <summary>Editor bake settings only; no Update, physics collider, or runtime carving.</summary>
[DisallowMultipleComponent]
[AddComponentMenu("Midas Legion/Tree Navigation Footprint")]
public sealed class TreeNavigationFootprint : MonoBehaviour
{
    [Tooltip("Fit the footprint to actual lower-trunk vertices when baking, excluding the canopy and wind-expanded rendering bounds.")]
    public bool autoFitToTrunk = true;
    [Range(0.01f, 0.3f)] public float lowerTrunkFraction = 0.08f;
    [Tooltip("Extra clearance beyond the sampled trunk, in world units. The NavMesh agent radius is added separately by Unity.")]
    [Min(0)] public float padding = 0.025f;
    [Tooltip("Trunk footprint width/depth in world units. Disable Auto Fit to set this manually.")]
    public Vector2 footprintSize = new Vector2(0.4f, 0.4f);
    [Tooltip("Trunk base center in this object's local space.")]
    public Vector3 localBaseCenter;
    [Min(0.01f)] public float heightAboveBase = 1.5f;
    [Min(0.01f)] public float depthBelowBase = 0.25f;

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        Vector3 center = transform.TransformPoint(localBaseCenter) + Vector3.up * (heightAboveBase - depthBelowBase) * 0.5f;
        Gizmos.color = new Color(0.3f, 1f, 0.3f, 0.8f);
        Gizmos.DrawWireCube(center, new Vector3(footprintSize.x, heightAboveBase + depthBelowBase, footprintSize.y));
    }
#endif
}

public static class TreeTrunkBounds
{
    public static bool TryFit(IReadOnlyList<Vector3> points, float lowerFraction, float padding,
        out Vector3 baseCenter, out Vector2 size)
    {
        baseCenter = Vector3.zero;
        size = Vector2.zero;
        if (points == null || points.Count == 0) return false;
        float minY = float.PositiveInfinity, maxY = float.NegativeInfinity;
        for (int i = 0; i < points.Count; i++)
        {
            minY = Mathf.Min(minY, points[i].y); maxY = Mathf.Max(maxY, points[i].y);
        }
        float cutoff = minY + (maxY - minY) * Mathf.Clamp(lowerFraction, 0.01f, 0.3f);
        Vector2 min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
        Vector2 max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
        for (int i = 0; i < points.Count; i++)
            if (points[i].y <= cutoff)
            {
                var xz = new Vector2(points[i].x, points[i].z);
                min = Vector2.Min(min, xz); max = Vector2.Max(max, xz);
            }
        padding = Mathf.Max(0, padding);
        size = new Vector2(Mathf.Max(0.1f, max.x - min.x) + padding * 2,
            Mathf.Max(0.1f, max.y - min.y) + padding * 2);
        baseCenter = new Vector3((min.x + max.x) * 0.5f, minY, (min.y + max.y) * 0.5f);
        return true;
    }
}

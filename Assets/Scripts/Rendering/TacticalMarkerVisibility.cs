using System.Collections.Generic;
using UnityEngine;

// Tracks pooled/selected marker roots without scanning the scene every frame.
[DisallowMultipleComponent]
public sealed class TacticalMarkerVisibility : MonoBehaviour
{
    private static readonly HashSet<TacticalMarkerVisibility> Active = new HashSet<TacticalMarkerVisibility>();
    private static readonly Plane[] Frustum = new Plane[6];
    private Renderer[] renderers;

    public void Initialize(Renderer[] markerRenderers) => renderers = markerRenderers;
    private void OnEnable() => Active.Add(this);
    private void OnDisable() => Active.Remove(this);
    private void OnDestroy() => Active.Remove(this);

    public static bool HasVisibleMarker(Camera camera)
    {
        if (Active.Count == 0 || (camera.cullingMask & (1 << TacticalMarkerRendering.MarkerLayer)) == 0) return false;
        GeometryUtility.CalculateFrustumPlanes(camera, Frustum);
        foreach (var marker in Active)
        {
            if (marker == null || !marker.isActiveAndEnabled || marker.renderers == null) continue;
            foreach (var renderer in marker.renderers)
                if (renderer != null && renderer.enabled && !renderer.forceRenderingOff && renderer.gameObject.activeInHierarchy &&
                    GeometryUtility.TestPlanesAABB(Frustum, renderer.bounds)) return true;
        }
        return false;
    }
}

using UnityEngine;

// Keep physics layers on units intact; only marker renderer objects use a separate layer.
public static class TacticalMarkerRendering
{
    public const int MarkerLayer = 10;
    public const uint UnitRenderingLayer = 1u << 31;

    public static void ConfigureUnit(GameObject unit)
    {
        foreach (Renderer renderer in unit.GetComponentsInChildren<Renderer>(true))
            if (!(renderer is ParticleSystemRenderer) && !(renderer is TrailRenderer)
                && !(renderer is LineRenderer))
                renderer.renderingLayerMask |= UnitRenderingLayer;
    }

    public static void ConfigureMarker(GameObject marker)
    {
        if (marker == null)
            return;

        if (marker.TryGetComponent<TacticalMarkerVisibility>(out _)) return;

        var renderers = marker.GetComponentsInChildren<Renderer>(true);
        foreach (Renderer renderer in renderers)
        {
            renderer.gameObject.layer = MarkerLayer;
            renderer.renderingLayerMask &= ~UnitRenderingLayer;
        }
        marker.AddComponent<TacticalMarkerVisibility>().Initialize(renderers);
    }
}

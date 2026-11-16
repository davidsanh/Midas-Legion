using UnityEngine;

/// <summary>Settings for static navigation footprints; no runtime updates or carving.</summary>
[DisallowMultipleComponent]
[AddComponentMenu("Midas Legion/Baked Environment Obstacle")]
public sealed class BakedEnvironmentObstacle : MonoBehaviour
{
    [Tooltip("Fit a solid navigation footprint during Bake Level Navigation. Disable after the first bake to edit the child Navigation Obstacle volume manually.")]
    public bool autoFit = true;
    [Tooltip("Extra horizontal space beyond the visible geometry. Unity adds the agent radius separately.")]
    [Min(0)] public float padding = 0.025f;
    [Tooltip("Extend the footprint below the object's base so slightly raised fences/buildings still block the floor.")]
    [Min(0)] public float depthBelowBase = 0.5f;
    [Tooltip("Minimum thickness for thin rope/fence geometry.")]
    [Min(0.01f)] public float minimumThickness = 0.08f;
}

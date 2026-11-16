using UnityEngine;

[CreateAssetMenu(menuName = "Midas Legion/Footstep VFX Settings")]
public sealed class FootstepVFXSettings : ScriptableObject
{
    public bool enableFootsteps = true;
    public Material material;
    [Header("Army-wide Budgets")]
    [Min(1)] public int unitsSampledPerFrame = 256;
    [Min(1)] public int raycastsPerFrame = 16;
    [Min(1)] public int footstepsPerFrame = 16;
    [Min(1)] public float footstepsPerSecond = 200;
    [Min(1)] public int maximumParticles = 1024;
    [Min(1)] public float maximumCameraDistance = 70;
    [Header("Ground Marks")]
    [Min(0.1f)] public float lifetime = 2.5f;
    public Color color = new Color(0.18f, 0.12f, 0.07f, 0.28f);
    [Tooltip("Include platform/terrain collider layers. Units and triggers are ignored.")]
    public LayerMask groundLayers = (1 << 0) | (1 << 3);
    [Min(0.01f)] public float rayStartHeight = 0.5f;
    [Min(0.01f)] public float groundReach = 1f;
    [Range(0.1f, 1)] public float minimumGroundNormalY = 0.5f;
    [Min(0.001f)] public float groundOffset = 0.02f;
    [Tooltip("Bigger position jumps reset the stride, preventing teleport trails.")]
    [Min(0.1f)] public float teleportDistance = 8f;
}

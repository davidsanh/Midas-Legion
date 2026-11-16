using UnityEngine;

[CreateAssetMenu(menuName = "Midas Legion/Blood VFX Settings")]
public sealed class BloodVFXSettings : ScriptableObject
{
    public bool enableBlood = true;
    public Material sprayMaterial;
    public Material stainMaterial;
    public ShaderVariantCollection shaderVariants;
    [Header("Shared Budgets")]
    [Min(1)] public int maximumSprayParticles = 512;
    [Range(1, 256)] public int maximumStains = 192;
    [Min(1)] public int hitsPerFrame = 8;
    [Min(1)] public float hitsPerSecond = 40;
    [Min(1)] public int stainsPerFrame = 12;
    [Min(1)] public int surfaceQueriesPerFrame = 16;
    [Min(1)] public float maximumCameraDistance = 80;
    [Header("Directional Spray")]
    [Range(1, 40)] public int dropletsPerHit = 14;
    public Vector2 speedRange = new Vector2(2.5f, 5f);
    public Vector2 particleSizeRange = new Vector2(0.035f, 0.09f);
    [Range(0, 1)] public float coneSpread = 0.35f;
    [Min(0.1f)] public float sprayLifetime = 0.9f;
    [Tooltip("Reflect incoming force off the wound normal so blood exits the body.")]
    public bool reflectOffWound = true;
    public Color sprayColor = new Color(0.65f, 0.01f, 0.015f, 1);
    [Header("Surface Stains")]
    public LayerMask surfaceLayers = (1 << 0) | (1 << 3);
    public Color stainColor = new Color(0.35f, 0.005f, 0.01f, 0.85f);
    public Vector2 stainSizeRange = new Vector2(0.2f, 0.6f);
    [Min(0.01f)] public float stainDepth = 0.3f;
    [Min(0.1f)] public float stainLifetime = 45;
    [Min(0.01f)] public float stainFadeDuration = 8;
}

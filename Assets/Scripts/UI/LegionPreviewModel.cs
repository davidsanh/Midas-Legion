using UnityEngine;

[CreateAssetMenu(menuName = "UI/Legion Preview Model")]
public sealed class LegionPreviewModel : ScriptableObject
{
    public string displayName;
    [Tooltip("Visual-only model or FBX, without gameplay components.")]
    public GameObject model;
    public Avatar avatar;
    public AnimationClip idle;
    public float facingAngle = 15f;
    [Range(0.5f, 1f)] public float framing = 0.84f;
}

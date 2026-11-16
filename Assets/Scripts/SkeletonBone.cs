using System;
using UnityEngine;

// An inactive mesh attached to an armature bone until the skeleton dies.
public class SkeletonBone : MonoBehaviour
{
    private SkinnedMeshRenderer source;
    private MeshRenderer visual;
    private MeshFilter meshFilter;
    public bool IsReleased { get; private set; }
    public Rigidbody Body { get; private set; }
    public Collider BoneCollider { get; private set; }

    public static SkeletonBone CreateHidden(SkinnedMeshRenderer source, Transform attachment)
    {
        if (source == null || source.sharedMesh == null || attachment == null)
            return null;

        // A skin bind pose maps the original mesh into its armature bone's
        // local space. Reuse that mesh and transform directly, without baking.
        Transform[] bones = source.bones;
        Matrix4x4[] bindPoses = source.sharedMesh.bindposes;
        int index = Array.IndexOf(bones, attachment);
        if (index < 0)
        {
            index = Array.IndexOf(bones, source.rootBone);
            if (index < 0 && bones.Length > 0) index = 0;
        }
        if (index < 0 || index >= bindPoses.Length || bones[index] == null)
        {
            Debug.LogWarning("Cannot prepare death bone for " + source.name +
                ": no matching armature bind pose.", source);
            return null;
        }

        GameObject root = new GameObject(source.name + "_HiddenDeathBone");
        root.SetActive(false);
        root.layer = LayerMask.NameToLayer("Ignore Raycast");
        root.transform.SetParent(bones[index], false);
        var piece = root.AddComponent<SkeletonBone>();
        piece.source = source;

        GameObject meshObject = new GameObject("Mesh");
        meshObject.layer = root.layer;
        meshObject.transform.SetParent(root.transform, false);
        Matrix4x4 bindPose = bindPoses[index];
        meshObject.transform.localPosition = bindPose.GetColumn(3);
        meshObject.transform.localRotation = bindPose.rotation;
        meshObject.transform.localScale = bindPose.lossyScale;
        piece.meshFilter = meshObject.AddComponent<MeshFilter>();
        piece.meshFilter.sharedMesh = source.sharedMesh;
        piece.visual = meshObject.AddComponent<MeshRenderer>();
        piece.visual.sharedMaterials = source.sharedMaterials;
        piece.visual.shadowCastingMode = source.shadowCastingMode;
        piece.visual.receiveShadows = source.receiveShadows;
        piece.visual.renderingLayerMask = source.renderingLayerMask;
        return piece;
    }

    public void ApplyDeathImpact(Vector3 point, Vector3 direction, float impulse,
        float torque, float falloffDistance, float spread, float lift)
    {
        if (!IsReleased)
            return;
        ApplyImpact(Body, BoneCollider, point, direction, impulse, torque,
            falloffDistance, spread, lift);
    }

    public static void ApplyImpact(Rigidbody body, Collider collider, Vector3 point,
        Vector3 direction, float impulse, float torque, float falloffDistance, float spread, float lift)
    {
        if (body == null || collider == null)
            return;
        Vector3 center = collider.bounds.center;
        Vector3 fromImpact = center - point;
        float strength = 1f / (1f + fromImpact.magnitude / Mathf.Max(falloffDistance, 0.01f));
        Vector3 push = direction.normalized + fromImpact.normalized * spread + Vector3.up * lift;
        if (push.sqrMagnitude < 0.0001f)
            push = Vector3.up;
        push.Normalize();

        // Nearby parts receive a stronger impulse. Applying it at the nearest
        // contact also produces a physical twist instead of a center-only push.
        Vector3 contact = collider.ClosestPoint(point);
        body.AddForceAtPosition(push * (impulse * strength), contact, ForceMode.Impulse);
        Vector3 spinAxis = Vector3.Cross(point - center, push);
        if (spinAxis.sqrMagnitude < 0.0001f)
            spinAxis = Vector3.Cross(fromImpact, Vector3.up);
        if (spinAxis.sqrMagnitude < 0.0001f)
            spinAxis = body.transform.right;
        body.AddTorque(spinAxis.normalized * (torque * strength), ForceMode.Impulse);
    }

    public bool Release(Vector3 skeletonPosition, float crumbleSpeed, float tumbleSpeed)
    {
        if (IsReleased || source == null || !source.enabled ||
            !source.gameObject.activeInHierarchy)
            return false;
        IsReleased = true;

        // Preserve the hidden mesh's world pose while normalizing the physics
        // root to scale one. Imported scale stays on the visual child only.
        Transform meshTransform = visual.transform;
        meshTransform.SetParent(null, true);
        transform.SetParent(null, true);
        transform.localScale = Vector3.one;
        meshTransform.SetParent(transform, true);
        var properties = new MaterialPropertyBlock();
        source.GetPropertyBlock(properties);
        visual.SetPropertyBlock(properties);
        source.enabled = false;

        Bounds meshBounds = meshFilter.sharedMesh.bounds;
        Matrix4x4 toRoot = transform.worldToLocalMatrix * meshTransform.localToWorldMatrix;
        Bounds bounds = new Bounds(toRoot.MultiplyPoint3x4(meshBounds.center), Vector3.zero);
        for (int i = 0; i < 8; i++)
        {
            Vector3 corner = meshBounds.center + Vector3.Scale(meshBounds.extents,
                new Vector3((i & 1) == 0 ? -1f : 1f,
                    (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
            bounds.Encapsulate(toRoot.MultiplyPoint3x4(corner));
        }
        BoxCollider collider = gameObject.AddComponent<BoxCollider>();
        collider.center = bounds.center;
        collider.size = Vector3.Max(bounds.size, Vector3.one * 0.03f);
        collider.excludeLayers = LayerMask.GetMask("Unit", "Ignore Raycast");
        BoneCollider = collider;

        Body = gameObject.AddComponent<Rigidbody>();
        Body.mass = 0.25f;
        Body.interpolation = RigidbodyInterpolation.Interpolate;
        Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        gameObject.name = source.name + "_SkeletonBone";
        gameObject.SetActive(true);
        Vector3 outward = transform.TransformPoint(bounds.center) - skeletonPosition;
        outward.y = 0f;
        Body.linearVelocity = outward.normalized * crumbleSpeed;
        Body.angularVelocity = UnityEngine.Random.insideUnitSphere * tumbleSpeed;
        return true;
    }
}

using System.Collections.Generic;
using UnityEngine;

public static class DeathEquipmentDrop
{
    public static void Drop(UnitBehavior unit, IEnumerable<Transform> additionalEquipment,
        Vector3? impactPoint, Vector3 impactDirection)
    {
        if (unit == null || unit.IsPlacementGhost)
            return;
        var candidates = new HashSet<Transform>();
        foreach (OffensiveAttachment weapon in unit.GetComponentsInChildren<OffensiveAttachment>())
            if (weapon.AttachmentType == CombatAttachmentType.Weapon)
                candidates.Add(weapon.transform);
        foreach (ShieldAttachment shield in unit.GetComponentsInChildren<ShieldAttachment>())
            if (!shield.IsDestroyed)
                candidates.Add(shield.transform);
        foreach (DefensiveAttachment shield in unit.GetComponentsInChildren<DefensiveAttachment>())
            if (shield.AttachmentType == CombatAttachmentType.Shield)
                candidates.Add(shield.transform);

        if (unit.Faction == Faction.Enemy)
        {
            foreach (Transform slot in unit.GetComponentsInChildren<Transform>())
            {
                if (slot.name != "Hats" && slot.name != "Tools")
                    continue;
                foreach (Transform item in slot)
                    if (item.gameObject.activeInHierarchy)
                        candidates.Add(item);
            }
        }
        if (additionalEquipment != null)
            foreach (Transform item in additionalEquipment)
                if (item != null && item != unit.transform && item.IsChildOf(unit.transform))
                    candidates.Add(item);

        // Never detach both a container and an item already contained in it.
        var roots = new List<Transform>();
        foreach (Transform item in candidates)
        {
            if (item == unit.transform || !item.gameObject.activeInHierarchy)
                continue;
            bool nested = false;
            for (Transform parent = item.parent; parent != null && parent != unit.transform;
                parent = parent.parent)
                if (candidates.Contains(parent)) { nested = true; break; }
            if (!nested) roots.Add(item);
        }
        foreach (Transform item in roots)
            DropItem(unit, item, impactPoint, impactDirection);
    }

    private static void DropItem(UnitBehavior unit, Transform item,
        Vector3? impactPoint, Vector3 impactDirection)
    {
        // Only the currently visible shield stage or equipment variant contributes.
        MeshRenderer[] renderers = item.GetComponentsInChildren<MeshRenderer>();
        bool foundMesh = false;
        MeshRenderer mainRenderer = null;
        Bounds bounds = default;
        foreach (MeshRenderer renderer in renderers)
        {
            if (!renderer.enabled)
                continue;
            MeshFilter filter = renderer.GetComponent<MeshFilter>();
            if (filter == null || filter.sharedMesh == null)
                continue;
            if (!foundMesh) { bounds = renderer.bounds; mainRenderer = renderer; }
            else bounds.Encapsulate(renderer.bounds);
            foundMesh = true;
        }
        if (!foundMesh)
            return;

        bool isShield = item.GetComponentInChildren<ShieldAttachment>() != null;
        bool isSpear = false;
        foreach (DefensiveAttachment attachment in item.GetComponentsInChildren<DefensiveAttachment>())
            isShield |= attachment.AttachmentType == CombatAttachmentType.Shield;
        foreach (OffensiveAttachment weapon in item.GetComponentsInChildren<OffensiveAttachment>())
            isSpear |= weapon.AttachmentType == CombatAttachmentType.Weapon &&
                (weapon.name.IndexOf("spear", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                 weapon.Identity.IndexOf("spear", System.StringComparison.OrdinalIgnoreCase) >= 0);
        bool launch = isShield || isSpear;
        // Identify hats before detaching them from their equipment slot.
        for (Transform parent = item; parent != null && parent != unit.transform; parent = parent.parent)
            if (parent.name == "Hats")
                launch = true;
        launch |= item.name.IndexOf("hat", System.StringComparison.OrdinalIgnoreCase) >= 0;

        // Preserve existing materials, scale and shield damage stage. Combat and
        // shard scripts must no longer control an item after it has been dropped.
        foreach (OffensiveAttachment weapon in item.GetComponentsInChildren<OffensiveAttachment>(true))
            weapon.DisableDamage();
        foreach (MonoBehaviour behaviour in item.GetComponentsInChildren<MonoBehaviour>(true))
            behaviour.enabled = false;
        foreach (Collider oldCollider in item.GetComponentsInChildren<Collider>(true))
        {
            oldCollider.enabled = false;
            Object.Destroy(oldCollider);
        }
        foreach (Rigidbody oldBody in item.GetComponentsInChildren<Rigidbody>(true))
        {
            oldBody.isKinematic = true;
            oldBody.detectCollisions = false;
            Object.Destroy(oldBody);
        }
        foreach (ParticleSystem particles in item.GetComponentsInChildren<ParticleSystem>(true))
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        GameObject dropped = new GameObject(item.name + "_Dropped");
        dropped.transform.position = bounds.center;
        dropped.transform.rotation = mainRenderer.transform.rotation;
        int layer = LayerMask.NameToLayer("Ignore Raycast");
        dropped.layer = layer;
        item.SetParent(dropped.transform, true);
        foreach (Transform child in item.GetComponentsInChildren<Transform>(true))
            child.gameObject.layer = layer;

        // Fit in mesh-aligned space rather than enclosing the rotated item in
        // a world-axis box, which creates broad invisible balancing surfaces.
        Bounds localBounds = new Bounds();
        bool firstCorner = true;
        foreach (MeshRenderer renderer in renderers)
        {
            MeshFilter filter = renderer.GetComponent<MeshFilter>();
            if (!renderer.enabled || filter == null || filter.sharedMesh == null)
                continue;
            Bounds meshBounds = filter.sharedMesh.bounds;
            Matrix4x4 toBody = dropped.transform.worldToLocalMatrix * renderer.localToWorldMatrix;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = meshBounds.center + Vector3.Scale(meshBounds.extents,
                    new Vector3((i & 1) == 0 ? -1f : 1f,
                        (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                Vector3 point = toBody.MultiplyPoint3x4(corner);
                if (firstCorner) { localBounds = new Bounds(point, Vector3.zero); firstCorner = false; }
                else localBounds.Encapsulate(point);
            }
        }
        Vector3 size = Vector3.Max(localBounds.size, Vector3.one * 0.015f);
        int longest = size.x > size.y && size.x > size.z ? 0 : size.z > size.y ? 2 : 1;
        int shortest = size.x < size.y && size.x < size.z ? 0 : size.z < size.y ? 2 : 1;
        Collider collider;
        if (isSpear)
        {
            CapsuleCollider capsule = dropped.AddComponent<CapsuleCollider>();
            capsule.center = localBounds.center;
            capsule.direction = longest;
            capsule.radius = Mathf.Max(size[(longest + 1) % 3], size[(longest + 2) % 3]) * 0.5f;
            capsule.height = Mathf.Max(size[longest], capsule.radius * 2f);
            collider = capsule;
        }
        else
        {
            BoxCollider box = dropped.AddComponent<BoxCollider>();
            box.center = localBounds.center;
            box.size = size;
            collider = box;
        }
        collider.excludeLayers = LayerMask.GetMask("Unit", "Ignore Raycast");
        Rigidbody body = dropped.AddComponent<Rigidbody>();
        body.mass = 0.5f;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        SkeletonBoneManager.RegisterDroppedEquipment(dropped, body, collider,
            unit.transform.position, impactPoint, impactDirection, launch,
            isSpear ? longest : isShield ? shortest : -1, isShield);
    }
}

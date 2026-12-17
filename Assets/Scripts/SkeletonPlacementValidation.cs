using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public static class SkeletonPlacementValidation
{
    public static bool TryGetPosition(GameObject unit, Vector3 desired, out Vector3 position,
        IReadOnlyCollection<UnitMovement> movingGroup = null)
    {
        position = desired;
        NavMeshAgent agent = unit.GetComponent<NavMeshAgent>();
        if (agent == null)
            return false;
        NavMeshQueryFilter filter = new NavMeshQueryFilter
        {
            agentTypeID = agent.agentTypeID,
            areaMask = agent.areaMask
        };
        if (!NavMesh.SamplePosition(desired, out NavMeshHit hit, 2f, filter))
            return false;
        position = hit.position;
        return IsClear(unit, position, movingGroup);
    }

    public static bool IsClear(GameObject unit, Vector3 position,
        IReadOnlyCollection<UnitMovement> movingGroup = null)
    {
        NavMeshAgent agent = unit.GetComponent<NavMeshAgent>();
        if (agent == null)
            return false;
        Vector3 scale = unit.transform.lossyScale;
        float radius = Mathf.Max(0.05f, agent.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z)));
        float height = Mathf.Max(radius * 2f, agent.height * Mathf.Abs(scale.y));
        float bottom = position.y + agent.baseOffset;
        Vector3 lower = new Vector3(position.x, bottom + radius + 0.01f, position.z);
        Vector3 upper = new Vector3(position.x, bottom + height - radius + 0.01f, position.z);
        Physics.SyncTransforms();
        int obstacles = ~LayerMask.GetMask("Ground");
        foreach (Collider collider in Physics.OverlapCapsule(lower, upper, radius,
                     obstacles, QueryTriggerInteraction.Ignore))
        {
            if (collider.transform.IsChildOf(unit.transform))
                continue;
            UnitBehavior owner = collider.GetComponentInParent<UnitBehavior>();
            if (IsInMovingGroup(owner as UnitMovement, movingGroup))
                continue;
            if (owner != null && IsShieldCollider(collider))
                continue;
            return false;
        }

        // Units still occupy space when their body colliders are triggers or disabled.
        if (UnitManager.Instance != null)
        {
            foreach (UnitBehavior other in UnitManager.Instance.AllUnits)
            {
                if (other == null || other.gameObject == unit || other.IsPlacementGhost ||
                    !other.gameObject.activeInHierarchy)
                    continue;
                if (IsInMovingGroup(other as UnitMovement, movingGroup))
                    continue;
                NavMeshAgent otherAgent = other.GetComponent<NavMeshAgent>();
                if (otherAgent == null)
                    continue;
                Vector3 otherScale = other.transform.lossyScale;
                float otherRadius = otherAgent.radius * Mathf.Max(Mathf.Abs(otherScale.x), Mathf.Abs(otherScale.z));
                float otherBottom = other.transform.position.y;
                float otherHeight = Mathf.Max(otherRadius * 2f, otherAgent.height * Mathf.Abs(otherScale.y));
                if (bottom >= otherBottom + otherHeight || bottom + height <= otherBottom)
                    continue;
                Vector2 delta = new Vector2(position.x - other.transform.position.x,
                    position.z - other.transform.position.z);
                if (delta.sqrMagnitude < (radius + otherRadius) * (radius + otherRadius))
                    return false;
            }
        }
        return true;
    }

    private static bool IsShieldCollider(Collider collider)
    {
        DefensiveAttachment attachment = collider.GetComponentInParent<DefensiveAttachment>();
        return (attachment != null && attachment.AttachmentType == CombatAttachmentType.Shield) ||
            collider.GetComponentInParent<ShieldAttachment>() != null;
    }

    private static bool IsInMovingGroup(UnitMovement unit, IReadOnlyCollection<UnitMovement> group)
    {
        if (unit == null || group == null)
            return false;
        foreach (UnitMovement member in group)
            if (member == unit)
                return true;
        return false;
    }
}

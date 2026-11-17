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
            if (IsInMovingGroup(collider.GetComponentInParent<UnitMovement>(), movingGroup))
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
    /// <summary>Color only occupied points of the display disc, without projecting from its center.</summary>
    public static void GetBlockedPoints(GameObject unit, Vector3 position, Vector3[] offsets,
        float probeRadius, float displayRadius, bool[] blocked)
    {
        var agent = unit.GetComponent<NavMeshAgent>();
        if (agent == null) { System.Array.Fill(blocked, true); return; }
        Vector3 scale = unit.transform.lossyScale;
        float radius = Mathf.Max(.05f, agent.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z)));
        float height = Mathf.Max(radius * 2f, agent.height * Mathf.Abs(scale.y));
        float bottom = position.y + agent.baseOffset;
        var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
        Physics.SyncTransforms();
        int obstacles = ~LayerMask.GetMask("Ground");
        // Skip per-cell physics checks when the entire display disc is clear.
        bool physicsNearby = Physics.CheckCapsule(
            new Vector3(position.x, bottom + probeRadius + .01f, position.z),
            new Vector3(position.x, bottom + height - probeRadius + .01f, position.z),
            displayRadius + probeRadius, obstacles, QueryTriggerInteraction.Ignore);
        float discLimit = (displayRadius + probeRadius) * (displayRadius + probeRadius);
        for (int i = 0; i < offsets.Length; i++)
        {
            blocked[i] = false;
            if (offsets[i].sqrMagnitude > discLimit) continue;
            Vector3 point = position + offsets[i];
            bool onNavMesh = NavMesh.SamplePosition(point, out NavMeshHit hit, .2f, filter);
            Vector2 navOffset = new Vector2(hit.position.x - point.x, hit.position.z - point.z);
            blocked[i] = !onNavMesh || navOffset.sqrMagnitude > probeRadius * probeRadius;
            if (physicsNearby && !blocked[i])
                blocked[i] = Physics.CheckCapsule(
                    new Vector3(point.x, bottom + probeRadius + .01f, point.z),
                    new Vector3(point.x, bottom + height - probeRadius + .01f, point.z),
                    probeRadius, obstacles, QueryTriggerInteraction.Ignore);
        }

        // Units can have trigger/disabled colliders; their occupied discs still block placement.
        if (UnitManager.Instance == null) return;
        foreach (var other in UnitManager.Instance.AllUnits)
        {
            if (other == null || other.gameObject == unit || other.IsPlacementGhost || !other.gameObject.activeInHierarchy) continue;
            var otherAgent = other.GetComponent<NavMeshAgent>();
            if (otherAgent == null) continue;
            Vector3 otherScale = other.transform.lossyScale;
            float otherRadius = otherAgent.radius * Mathf.Max(Mathf.Abs(otherScale.x), Mathf.Abs(otherScale.z));
            float otherBottom = other.transform.position.y;
            float otherHeight = Mathf.Max(otherRadius * 2f, otherAgent.height * Mathf.Abs(otherScale.y));
            if (bottom >= otherBottom + otherHeight || bottom + height <= otherBottom) continue;
            Vector2 delta = new Vector2(other.transform.position.x - position.x, other.transform.position.z - position.z);
            if (delta.sqrMagnitude >= (displayRadius + otherRadius) * (displayRadius + otherRadius)) continue;
            for (int i = 0; i < offsets.Length; i++)
            {
                if (blocked[i]) continue;
                Vector2 point = new Vector2(offsets[i].x, offsets[i].z);
                blocked[i] = (delta - point).sqrMagnitude < (otherRadius + probeRadius) * (otherRadius + probeRadius);
            }
        }
    }
    private static bool IsInMovingGroup(UnitMovement unit, IReadOnlyCollection<UnitMovement> group)
    {
        if (unit == null || group == null)
            return false;
        foreach (UnitMovement member in group)
            if (member == unit)
                return true;
        return false;
    }}

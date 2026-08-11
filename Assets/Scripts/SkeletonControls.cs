using UnityEngine;
using UnityEngine.AI;

public abstract class SkeletonControls : Unit
{
    [Header("Visuals")]
    [SerializeField] protected SkeletonVisuals visuals;

    private Vector3 objectivePosition;
    private bool hasObjective;

    protected override void Awake()
    {
        base.Awake();

        if (visuals == null)
            visuals = GetComponentInChildren<SkeletonVisuals>();
    }

    #region Preparation

    public override void SetPreparationMode(bool enabled)
    {
        if (CurrentState == UnitState.Dead)
            return;

        visuals?.SetPregameVisuals(enabled);

        if (enabled)
        {
            DisableAgent();
            SetState(UnitState.Pregame);
        }
        else
        {
            visuals?.Awaken();
        }
    }

    public void FinishAwakening()
    {
        EnableAgent();
        EnableAI();
        SetState(UnitState.Idle);

        if (hasObjective)
            MoveToObjective(objectivePosition);
    }

    public virtual void TeleportDuringPreparation(
        Vector3 position,
        Quaternion rotation)
    {
        if (CurrentState == UnitState.Dead)
            return;

        transform.SetPositionAndRotation(position, rotation);

        SetState(UnitState.Pregame);
    }

    #endregion

    #region Navigation

    private void DisableAgent()
    {
        if (agent != null && agent.enabled)
            agent.enabled = false;
    }

    private void EnableAgent()
    {
        if (agent == null || agent.enabled)
            return;

        agent.enabled = true;

        if (NavMesh.SamplePosition(
            transform.position,
            out NavMeshHit hit,
            2f,
            NavMesh.AllAreas))
        {
            agent.Warp(hit.position);
        }
    }

    #endregion

    #region AI

    protected override void FindTarget()
    {
        Unit closest = null;
        float closestDistance = acquisitionRange;

        foreach (Unit unit in UnitManager.Instance.AllUnits)
        {
            if (unit == this)
                continue;

            if (unit.CurrentState == UnitState.Dead)
                continue;

            if (unit.Faction == Faction)
                continue;

            float distance = Vector3.Distance(
                transform.position,
                unit.transform.position);

            if (distance > acquisitionRange)
                continue;

            if (closest == null || distance < closestDistance)
            {
                closest = unit;
                closestDistance = distance;
            }
        }

        if (closest == null)
            return;

        SetTarget(closest);

        SetState(UnitState.Moving);
    }

    public override void MoveToObjective(Vector3 destination)
    {
        if (CurrentState == UnitState.Dead)
            return;

        objectivePosition = destination;
        hasObjective = true;

        base.MoveToObjective(destination);
    }

    protected override void UpdateMoving()
    {
        base.UpdateMoving();

        if (CurrentState == UnitState.Idle && hasObjective)
        {
            MoveToObjective(objectivePosition);
        }
    }

    #endregion

    #region Death

    protected override void Die()
    {
        if (CurrentState == UnitState.Dead)
            return;

        base.Die();

        SpawnBoneRagdoll();
    }

    protected virtual void SpawnBoneRagdoll()
    {

    }

    protected virtual void OnDestroy()
    {
        UnitManager.Instance?.UnregisterUnit(this);
    }

    #endregion
}
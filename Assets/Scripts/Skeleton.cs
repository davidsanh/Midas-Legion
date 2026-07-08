using UnityEngine;
using UnityEngine.AI;


public enum SkeletonState
{
    Idle,
    Preparing,
    Moving,
    Attacking,
    Dead
}


public abstract class Skeleton : Selectable
{
    [Header("Attributes")]
    public int currentHealth;
    public int maximumHealth;
    public int attack;
    public int defense;

    public float movementSpeed = 5f;
    public float attackSpeed = 1f;

    [Header("Preparation")]
    [SerializeField] private GameObject unitVisual;
    [SerializeField] private GameObject placementGhost;

    protected NavMeshAgent agent;


    public SkeletonState CurrentState { get; protected set; }



    protected override void Awake()
    {
        base.Awake();


        agent = GetComponent<NavMeshAgent>();


        agent.speed = movementSpeed;
        agent.acceleration = 25f;
        agent.angularSpeed = 720f;
        agent.stoppingDistance = 0.1f;
        agent.autoBraking = true;


        CurrentState = SkeletonState.Idle;


        SkeletonManager.Instance?.RegisterSkeleton(this);
    }

    public override void SetPreparationMode(bool enabled)
    {
        if (unitVisual != null)
            unitVisual.SetActive(!enabled);


        if (placementGhost != null)
            placementGhost.SetActive(enabled);


        if (agent != null)
        {
            if (enabled)
            {
                agent.enabled = false;
            }
            else
            {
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
        }


        CurrentState = enabled
            ? SkeletonState.Preparing
            : SkeletonState.Idle;
    }

    protected virtual void OnDestroy()
    {
        SkeletonManager.Instance?.UnregisterSkeleton(this);
    }



    public virtual void TickAI()
    {
        switch (CurrentState)
        {
            case SkeletonState.Idle:
                UpdateIdle();
                break;


            case SkeletonState.Moving:
                UpdateMoving();
                break;


            case SkeletonState.Attacking:
                UpdateAttacking();
                break;


            case SkeletonState.Dead:
                break;
        }
    }



    #region Movement


    public virtual void MoveToObjective(Vector3 position)
    {
        if (CurrentState == SkeletonState.Dead)
            return;


        agent.isStopped = false;

        agent.SetDestination(position);


        CurrentState = SkeletonState.Moving;
    }



    public virtual void TeleportDuringPreparation(Vector3 position, Quaternion rotation)
    {
        if (CurrentState == SkeletonState.Dead)
            return;


        if (!agent.enabled)
        {
            transform.position = position;
            transform.rotation = rotation;
        }
        else
        {
            agent.isStopped = true;
            agent.Warp(position);
            transform.rotation = rotation;
        }


        CurrentState = SkeletonState.Preparing;
    }



    protected virtual void UpdateMoving()
    {
        if (!agent.enabled || !agent.isOnNavMesh)
            return;


        if (agent.pathPending)
            return;


        if (agent.remainingDistance <= agent.stoppingDistance)
        {
            CurrentState = SkeletonState.Idle;
        }
    }


    #endregion



    #region States


    protected virtual void UpdateIdle()
    {

    }



    protected virtual void UpdateAttacking()
    {

    }



    #endregion



    #region Combat


    public virtual void TakeDamage(int damage)
    {
        damage = Mathf.Max(1, damage - defense);


        currentHealth -= damage;


        if (currentHealth <= 0)
        {
            Die();
        }
    }



    protected virtual void Die()
    {
        CurrentState = SkeletonState.Dead;


        agent.isStopped = true;


        Debug.Log($"{name} died.");
    }


    #endregion
}
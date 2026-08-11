using UnityEngine;
using UnityEngine.AI;
using System;


public enum Faction
{
    Player,
    Enemy,
    Neutral
}


public enum UnitState
{
    Pregame,
    Awakening,
    Idle,
    Moving,
    MovingToObjective,
    Attacking,
    Dead
}




public abstract class Unit : Selectable
{


    [SerializeField]
    private Faction faction;

    public Faction Faction => faction;

    [SerializeField]
    public UnitState currentState = UnitState.Idle;

    public UnitState CurrentState => currentState;

    public event Action<UnitState> OnStateChanged;

    [SerializeField]
    protected Unit currentTarget;


    [Header("Attributes")]
    public int currentHealth;
    public int maximumHealth;

    public int currentMana;
    public int maximumMana;

    public int attack;


    [Range(0, 100)]
    public float defense;


    public float movementSpeed;

    public float attackSpeed;


    public float attackRange;

    public float acquisitionRange;




    protected NavMeshAgent agent;



    protected UnitState previousState;


    protected Vector3 objectivePosition;

    protected bool hasObjective;



    protected bool canAcquireTargets;



    private float attackCooldownTimer;

    protected bool isPerformingAttack;

    protected float attackAnimationTimer;


    protected override void Awake()
    {
        base.Awake();


        agent = GetComponent<NavMeshAgent>();


        if (agent != null)
        {
            agent.speed = movementSpeed;
            agent.acceleration = 25f;
            agent.angularSpeed = 720f;
            agent.stoppingDistance = attackRange * 0.8f;
            agent.autoBraking = true;
        }

        SetState(UnitState.Idle);
    }



    protected virtual void Start()
    {
        if (!gameObject.activeInHierarchy)
            return;

        UnitManager.Instance.RegisterUnit(this);
    }





    public virtual void SetState(UnitState newState)
    {
        if (currentState == newState)
            return;


        if (newState == UnitState.Pregame ||
            newState == UnitState.Awakening)
        {
            previousState = UnitState.Idle;
        }


        currentState = newState;


        OnStateChanged?.Invoke(currentState);
    }


    protected virtual bool IsEnemy(Unit other)
    {
        if (other == null)
            return false;


        bool enemy =
            (Faction == Faction.Player &&
             other.Faction == Faction.Enemy)
            ||
            (Faction == Faction.Enemy &&
             other.Faction == Faction.Player);


        return enemy;
    }



    public virtual void EnableAI()
    {
        canAcquireTargets = true;
    }


    protected virtual void OnEnable()
    {
        GameStateManager.OnGameStateChanged += HandleGameStateChanged;
    }


    protected virtual void OnDisable()
    {
        GameStateManager.OnGameStateChanged -= HandleGameStateChanged;
    }


    protected virtual void HandleGameStateChanged(GameState state)
    {
        switch (state)
        {
            case GameState.Preparation:
                DisableAI();
                SetState(UnitState.Pregame);
                break;


            case GameState.Battle:
                if (faction == Faction.Enemy)
                {
                    EnableAI();
                    SetState(UnitState.Awakening);
                }
                break;
        }
    }

    public virtual void DisableAI()
    {
        canAcquireTargets = false;


        ClearTarget();

        StopMoving();

        SetState(UnitState.Idle);
    }







    public virtual void TickAI()
    {

        if (CurrentState != UnitState.Dead &&
           CurrentState != UnitState.Pregame &&
           CurrentState != UnitState.Awakening)
        {
            CheckForTargets();
        }



        switch (CurrentState)
        {
            case UnitState.Idle:
                UpdateIdle();
                break;


            case UnitState.Moving:
            case UnitState.MovingToObjective:
                UpdateMoving();
                break;


            case UnitState.Attacking:
                UpdateAttacking();
                break;
        }

    }





    protected virtual void UpdateIdle()
    {

    }







    protected virtual void CheckForTargets()
    {

        if (!canAcquireTargets)
            return;


        if (HasTarget())
            return;


        FindTarget();
    }







    protected virtual void FindTarget()
    {
        if (UnitManager.Instance == null)
            return;


        Unit closest = null;

        float closestDistance = acquisitionRange;


        foreach (Unit unit in UnitManager.Instance.AllUnits)
        {

            if (unit == null)
                continue;


            if (unit == this)
                continue;


            if (unit.CurrentState == UnitState.Dead ||
                unit.CurrentState == UnitState.Pregame ||
                unit.CurrentState == UnitState.Awakening)
                continue;


            if (!IsEnemy(unit))
                continue;


            float distance =
                Vector3.Distance(
                    transform.position,
                    unit.transform.position);


            if (distance > acquisitionRange)
                continue;


            if (distance < closestDistance)
            {
                closest = unit;
                closestDistance = distance;
            }
        }


        if (closest == null)
            return;


        previousState = CurrentState;


        SetTarget(closest);


        SetState(UnitState.Moving);
    }








    protected virtual void UpdateMoving()
    {
        if (!HasTarget())
            return;


        float distance =
            Vector3.Distance(
                transform.position,
                currentTarget.transform.position);



        // We reached attack distance
        if (distance <= attackRange)
        {
            StopMoving();

            FaceTarget();

            SetState(UnitState.Attacking);

            return;
        }



        if (agent != null && agent.enabled)
        {
            agent.isStopped = false;

            agent.SetDestination(
                currentTarget.transform.position);
        }
    }







    protected virtual void UpdateAttacking()
    {

        if (!HasTarget())
        {
            ResumePreviousOrder();
            return;
        }



        float distance =
            Vector3.Distance(
                transform.position,
                currentTarget.transform.position);



        // Target escaped
        if (distance > acquisitionRange)
        {
            ClearTarget();

            ResumePreviousOrder();

            return;
        }



        // Currently swinging weapon
        if (isPerformingAttack)
        {
            attackAnimationTimer -= Time.deltaTime;


            if (attackAnimationTimer <= 0)
            {
                FinishAttack();
            }


            return;
        }




        // Enemy moved away after previous attack
        if (distance > attackRange)
        {
            SetState(UnitState.Moving);
            return;
        }




        StopMoving();

        FaceTarget();



        attackCooldownTimer -= Time.deltaTime;



        if (attackCooldownTimer <= 0)
        {
            BeginAttack();
        }

    }

    protected virtual void BeginAttack()
    {
        isPerformingAttack = true;


        attackAnimationTimer = 0.8f;


        // TODO:
        // Animator.SetTrigger("Attack")


    }

    public void FinishAttack()
    {
        if (!HasTarget())
        {
            ResumePreviousOrder();
            return;
        }


        float distance =
            Vector3.Distance(
                transform.position,
                currentTarget.transform.position);



        if (distance <= attackRange)
        {
            SetState(UnitState.Attacking);
        }
        else
        {
            SetState(UnitState.Moving);
        }
    }

    protected virtual void FaceTarget()
    {
        if (currentTarget == null)
            return;


        Vector3 direction =
            currentTarget.transform.position -
            transform.position;


        direction.y = 0;


        if (direction == Vector3.zero)
            return;


        transform.rotation =
            Quaternion.Slerp(
                transform.rotation,
                Quaternion.LookRotation(direction),
                Time.deltaTime * 10f);
    }

    protected virtual void Attack()
    {
        if (currentTarget == null)
            return;


        currentTarget.TakeDamage(attack);
    }









    protected virtual void ResumePreviousOrder()
    {

        if (hasObjective)
        {
            MoveToObjective(objectivePosition);
            return;
        }



        SetState(UnitState.Idle);

    }







    public virtual bool HasTarget()
    {

        if (currentTarget == null)
            return false;



        if (currentTarget.CurrentState == UnitState.Dead)
        {
            ClearTarget();

            ResumePreviousOrder();

            return false;
        }



        return true;

    }









    #region Movement


    public virtual void MoveTo(Vector3 destination)
    {

        if (CurrentState == UnitState.Dead)
            return;



        if (agent == null || !agent.enabled)
            return;



        agent.isStopped = false;

        agent.SetDestination(destination);


        SetState(UnitState.Moving);

    }





    public virtual void MoveToObjective(Vector3 destination)
    {

        if (CurrentState == UnitState.Dead)
            return;



        objectivePosition = destination;

        hasObjective = true;



        if (agent == null || !agent.enabled)
            return;



        agent.isStopped = false;

        agent.SetDestination(destination);


        SetState(UnitState.MovingToObjective);

    }






    public virtual void StopMoving()
    {

        if (agent == null || !agent.enabled)
            return;


        agent.isStopped = true;

    }


    #endregion







    #region Combat


    public virtual void SetTarget(Unit target)
    {
        currentTarget = target;
    }




    public virtual void ClearTarget()
    {
        currentTarget = null;
    }






    public virtual void TakeDamage(int damage)
    {

        if (CurrentState == UnitState.Dead)
            return;



        float multiplier =
            1f - (defense / 100f);



        damage =
            Mathf.RoundToInt(
                damage * multiplier);



        damage =
            Mathf.Max(1, damage);



        currentHealth -= damage;



        if (currentHealth <= 0)
        {
            Die();
        }

    }






    protected virtual void Die()
    {

        SetState(UnitState.Dead);


        StopMoving();


        ClearTarget();



        OnDeath();



        UnitManager.Instance?.UnregisterUnit(this);



        gameObject.SetActive(false);

    }






    protected virtual void OnDeath()
    {
        // Override for special death behavior
        // Loot
        // VFX
        // Bones
        // Gold
    }





    protected virtual void OnDestroy()
    {
        UnitManager.Instance?.UnregisterUnit(this);
    }


    #endregion

}
using UnityEngine;
using System;
using System.Collections;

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

public abstract class UnitBehavior : Selectable
{
    // ============================================================
    // FACTION
    // ============================================================

    [SerializeField]
    private Faction faction;

    public Faction Faction => faction;


    // ============================================================
    // STATE
    // ============================================================

    [SerializeField]
    public UnitState currentState = UnitState.Idle;

    public UnitState CurrentState => currentState;

    public event Action<UnitState> OnStateChanged;

    protected UnitState previousState;


    // ============================================================
    // TARGET
    // ============================================================

    [SerializeField]
    protected UnitBehavior currentTarget;

    protected virtual float CombatRange => 0f;
    public UnitBehavior CurrentTarget => currentTarget;

    protected virtual bool IsPerformingAttack => false;

    // ============================================================
    // SMART TARGETING
    // ============================================================

    [Header("Smart Targeting")]

    [Tooltip(
        "When already moving toward a target, another enemy must " +
        "be inside this percentage of acquisition range to become " +
        "the new target."
    )]
    [Range(0.1f, 1f)]
    [SerializeField]
    protected float movingRetargetRangeMultiplier = 0.65f;


    [Tooltip(
        "How often moving units check for a closer alternative target."
    )]
    [Min(0.02f)]
    [SerializeField]
    protected float movingRetargetInterval = 0.2f;


    protected float movingRetargetTimer;

    // ============================================================
    // ATTRIBUTES
    // ============================================================

    [Header("Attributes")]

    public int currentHealth;
    public int maximumHealth;

    public float healthBarHeight = 2.2f;

    public int currentMana;
    public int maximumMana;

    public bool IsPlacementGhost { get; private set; }


    public void SetAsPlacementGhost()
    {
        IsPlacementGhost = true;
    }


    // ============================================================
    // MOVEMENT DATA
    // ============================================================

    public float movementSpeed;


    // ============================================================
    // KNOCKBACK STATE
    // ============================================================

    protected bool isBeingKnockedBack;

    public bool IsBeingKnockedBack =>
        isBeingKnockedBack;

    public bool IsActionLocked =>
        isBeingKnockedBack ||
        CurrentState == UnitState.Dead;

    public event Action<bool> OnKnockbackChanged;


    // ============================================================
    // UNITY
    // ============================================================

    protected override void Awake()
    {
        base.Awake();

        SetState(UnitState.Idle);
    }


    protected virtual void Start()
    {
        if (!gameObject.activeInHierarchy)
            return;

        if (IsPlacementGhost)
            return;

        UnitManager.Instance.RegisterUnit(this);

        if (HealthBarManager.Instance != null)
        {
            HealthBarManager.Instance.RegisterUnit(this);
        }
    }

    public virtual void FinishAttack()
    {
    }

    // ============================================================
    // STATE
    // ============================================================

    public virtual void SetState(UnitState newState)
    {
        if (currentState == newState)
            return;


        if (newState == UnitState.Pregame ||
            newState == UnitState.Awakening)
        {
            previousState = UnitState.Idle;
        }
        else
        {
            previousState = currentState;
        }


        currentState = newState;


        OnStateChanged?.Invoke(
            currentState);
    }


    // ============================================================
    // FACTION
    // ============================================================

    protected virtual bool IsEnemy(
        UnitBehavior other)
    {
        if (other == null)
            return false;

        return
            (Faction == Faction.Player &&
             other.Faction == Faction.Enemy)
            ||
            (Faction == Faction.Enemy &&
             other.Faction == Faction.Player);
    }


    // ============================================================
    // AI CONTROL
    // ============================================================

    public virtual void EnableAI()
    {
        canAcquireTargets = true;
    }


    protected bool canAcquireTargets;


    protected virtual void OnEnable()
    {
        GameStateManager.OnGameStateChanged +=
            HandleGameStateChanged;
    }


    protected virtual void OnDisable()
    {
        GameStateManager.OnGameStateChanged -=
            HandleGameStateChanged;

        StopKnockback();
    }


    protected virtual void HandleGameStateChanged(
        GameState state)
    {
        switch (state)
        {
            case GameState.Preparation:

                DisableAI();

                SetState(
                    UnitState.Pregame);

                break;


            case GameState.Battle:

                if (faction == Faction.Enemy)
                {
                    EnableAI();

                    SetState(
                        UnitState.Awakening);
                }

                break;
        }
    }


    public virtual void DisableAI()
    {
        canAcquireTargets = false;

        ClearTarget();

        ResetAttackAnimation();

        StopKnockback();

        SetState(
            UnitState.Idle);
    }


    // ============================================================
    // AI TICK
    // ============================================================

    public virtual void TickAI()
    {
        if (isBeingKnockedBack)
            return;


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


    // ============================================================
    // IDLE AI
    // ============================================================

    protected virtual void UpdateIdle()
    {
        if (HasTarget())
        {
            SetState(
                UnitState.Moving);
        }
    }


    // ============================================================
    // TARGET ACQUISITION
    // ============================================================

    protected virtual void CheckForTargets()
    {
        if (!canAcquireTargets)
            return;


        if (!HasTarget())
        {
            FindTarget();

            return;
        }


        if (CurrentState == UnitState.Moving)
        {
            movingRetargetTimer -=
                Time.deltaTime;


            if (movingRetargetTimer <= 0f)
            {
                movingRetargetTimer =
                    movingRetargetInterval;

                CheckForBetterMovingTarget();
            }
        }
    }


    protected virtual void FindTarget()
    {
        if (UnitManager.Instance == null)
            return;


        UnitBehavior closest = null;

        float closestDistance =
            GetAcquisitionRange();


        foreach (UnitBehavior unit in
                 UnitManager.Instance.AllUnits)
        {
            if (!IsValidTarget(unit))
                continue;


            float distance =
                Vector3.Distance(
                    transform.position,
                    unit.transform.position);


            if (distance > GetAcquisitionRange())
                continue;


            if (distance < closestDistance)
            {
                closest = unit;
                closestDistance = distance;
            }
        }


        if (closest == null)
            return;


        SetTarget(closest);

        SetState(
            UnitState.Moving);
    }


    protected virtual void CheckForBetterMovingTarget()
    {
        if (!HasTarget())
            return;


        if (UnitManager.Instance == null)
            return;


        float focusedRange =
            GetAcquisitionRange() *
            movingRetargetRangeMultiplier;


        UnitBehavior betterTarget = null;

        float betterDistance =
            Vector3.Distance(
                transform.position,
                currentTarget.transform.position);


        foreach (UnitBehavior unit in
                 UnitManager.Instance.AllUnits)
        {
            if (!IsValidTarget(unit))
                continue;


            if (unit == currentTarget)
                continue;


            float distance =
                Vector3.Distance(
                    transform.position,
                    unit.transform.position);


            if (distance > focusedRange)
                continue;


            if (distance >= betterDistance)
                continue;


            betterTarget = unit;
            betterDistance = distance;
        }


        if (betterTarget == null)
            return;


        SetTarget(
            betterTarget);
    }


    protected virtual bool IsValidTarget(
        UnitBehavior unit)
    {
        if (unit == null)
            return false;

        if (unit == this)
            return false;

        if (unit.CurrentState == UnitState.Dead ||
            unit.CurrentState == UnitState.Pregame ||
            unit.CurrentState == UnitState.Awakening)
            return false;

        if (!IsEnemy(unit))
            return false;

        return true;
    }


    // ============================================================
    // COMBAT DATA ACCESS
    // ============================================================

    protected virtual float GetAcquisitionRange()
    {
        return 0f;
    }


    protected virtual float GetAttackRange()
    {
        return 0f;
    }


    // ============================================================
    // MOVING AI DECISION
    // ============================================================

    protected virtual void UpdateMoving()
    {
        if (isBeingKnockedBack)
            return;


        if (!HasTarget())
            return;


        float distance =
            Vector3.Distance(
                transform.position,
                currentTarget.transform.position);


        if (distance <= GetAttackRange())
        {
            SetState(
                UnitState.Attacking);
        }
    }


    // ============================================================
    // ATTACKING AI DECISION
    // ============================================================

    protected virtual void UpdateAttacking()
    {
        if (isBeingKnockedBack)
            return;


        if (!HasTarget())
        {
            ResetAttackAnimation();

            ResumePreviousOrder();

            return;
        }


        float distance =
            Vector3.Distance(
                transform.position,
                currentTarget.transform.position);


        if (distance >
            GetAttackRange() +
            GetMovementOuterBuffer())
        {
            SetState(
                UnitState.Moving);

            return;
        }


        if (IsAttackInProgress())
            return;


        if (!CanAttack())
            return;


        if (distance > GetAttackRange())
            return;


        if (!IsTargetInsideAttackCone())
            return;


        BeginAttack();
    }


    // ============================================================
    // COMBAT HOOKS
    // ============================================================

    protected virtual bool IsAttackInProgress()
    {
        return false;
    }


    protected virtual bool CanAttack()
    {
        return false;
    }


    protected virtual bool IsTargetInsideAttackCone()
    {
        return false;
    }


    protected virtual void BeginAttack()
    {
    }


    public virtual void ResetAttackAnimation()
    {
    }


    // ============================================================
    // MOVEMENT BUFFER HOOK
    // ============================================================

    protected virtual float GetMovementOuterBuffer()
    {
        return 0f;
    }


    // ============================================================
    // RESUME ORDER
    // ============================================================

    protected virtual void ResumePreviousOrder()
    {
        if (hasObjective)
        {
            SetState(
                UnitState.MovingToObjective);

            return;
        }


        SetState(
            UnitState.Idle);
    }


    // ============================================================
    // TARGET
    // ============================================================

    public virtual bool HasTarget()
    {
        if (currentTarget == null)
            return false;


        if (currentTarget.CurrentState ==
            UnitState.Dead)
        {
            ClearTarget();

            return false;
        }


        return true;
    }


    public virtual void SetTarget(
        UnitBehavior target)
    {
        currentTarget =
            target;

        movingRetargetTimer =
            movingRetargetInterval;
    }


    public virtual void ClearTarget()
    {
        currentTarget = null;
    }


    // ============================================================
    // OBJECTIVE DATA
    // ============================================================

    protected Vector3 objectivePosition;

    protected bool hasObjective;


    public Vector3 ObjectivePosition =>
        objectivePosition;

    public bool HasObjective =>
        hasObjective;


    public virtual void SetObjective(
        Vector3 destination)
    {
        objectivePosition =
            destination;

        hasObjective = true;
    }


    public virtual void ClearObjective()
    {
        hasObjective = false;
    }


    // ============================================================
    // RECEIVE HIT
    // ============================================================

    public virtual void ReceiveHit(
        CombatHit hit)
    {
        if (CurrentState == UnitState.Dead)
            return;

        if (hit.Attacker == null)
            return;

        if (hit.Target != this)
            return;

        if (!IsEnemy(hit.Attacker))
            return;


        if (!hit.IsDefensiveAttachmentHit &&
            CurrentState == UnitState.Moving &&
            hit.Attacker != currentTarget)
        {
            SetTarget(
                hit.Attacker);

            SetState(
                UnitState.Moving);
        }


        if (hit.IsDefensiveAttachmentHit)
        {
            OnDefensiveHit(hit);
            return;
        }


        int damage =
            hit.Damage;

        float defense =
            GetDefense();

        float multiplier =
            1f -
            (defense / 100f);

        int finalDamage =
            Mathf.Max(
                1,
                Mathf.RoundToInt(
                    damage * multiplier));

        damage =
            Mathf.RoundToInt(
                damage *
                multiplier);


        damage =
            Mathf.Max(
                1,
                damage);


        currentHealth -=
            damage;


        OnHit(
            hit,
            damage);


        HealthBarManager.Instance?.
            RefreshHealthBar(this);


        if (currentHealth <= 0)
        {
            Die();
        }
    }


    // ============================================================
    // ATTRIBUTE ACCESS
    // ============================================================

    protected virtual float GetDefense()
    {
        return 0f;
    }


    // ============================================================
    // HIT RESPONSE
    // ============================================================

    protected virtual void OnHit(
        CombatHit hit,
        int finalDamage)
    {
        DamageTextManager.Instance?.
            ShowDamage(
                hit.HitPoint,
                hit.HitDirection,
                finalDamage);
    }


    protected virtual void OnDefensiveHit(
        CombatHit hit)
    {
        CancelAttackAnimation();


        ApplyKnockback(
            hit.KnockbackDirection,
            hit.KnockbackDistance,
            hit.KnockbackDuration);
    }


    // ============================================================
    // ATTACK CANCEL HOOK
    // ============================================================

    protected virtual void CancelAttackAnimation()
    {
    }


    // ============================================================
    // KNOCKBACK
    // ============================================================

    protected Coroutine knockbackCoroutine;


    protected virtual void ApplyKnockback(
        Vector3 direction,
        float distance,
        float duration)
    {
        if (CurrentState == UnitState.Dead)
            return;

        if (distance <= 0f)
            return;

        if (duration <= 0f)
            return;

        if (direction.sqrMagnitude <= 0.0001f)
            return;

        direction.y = 0f;

        if (direction.sqrMagnitude <= 0.0001f)
            return;

        direction.Normalize();

        // ========================================================
        // HARD OVERRIDE
        // ========================================================

        // Kill whatever animation is currently playing.
        CancelAttackAnimation();

        // Stop any existing knockback.
        StopKnockback();

        // Lock the unit immediately.
        isBeingKnockedBack = true;

        OnKnockbackChanged?.Invoke(true);

        knockbackCoroutine =
            StartCoroutine(
                KnockbackRoutine(
                    direction,
                    distance,
                    duration));
    }


    protected virtual IEnumerator KnockbackRoutine(
        Vector3 direction,
        float distance,
        float duration)
    {

        UnitState stateBeforeKnockback =
            CurrentState;


        UnitBehavior targetBeforeKnockback =
            currentTarget;


        Vector3 objectiveBeforeKnockback =
            objectivePosition;


        bool hadObjectiveBeforeKnockback =
            hasObjective;


        float savedAttackCooldown =
            GetAttackCooldownValue();


        CancelAttackAnimation();


        float elapsed = 0f;


        while (elapsed < duration)
        {
            if (CurrentState ==
                UnitState.Dead)
                break;


            elapsed +=
                Time.deltaTime;


            ApplyKnockbackMovement(
                direction,
                distance,
                duration,
                elapsed);


            yield return null;
        }


        SetAttackCooldownValue(
            savedAttackCooldown);


        bool wasKnockedBack =
            isBeingKnockedBack;


        isBeingKnockedBack = false;

        knockbackCoroutine = null;


        if (wasKnockedBack)
        {
            OnKnockbackChanged?.Invoke(false);
        }


        BeginKnockbackRecovery();


        if (CurrentState ==
            UnitState.Dead)
            yield break;


        if (targetBeforeKnockback != null &&
            targetBeforeKnockback.CurrentState !=
            UnitState.Dead)
        {
            currentTarget =
                targetBeforeKnockback;
        }


        if (hadObjectiveBeforeKnockback)
        {
            objectivePosition =
                objectiveBeforeKnockback;

            hasObjective = true;


            SetState(
                UnitState.MovingToObjective);

            yield break;
        }


        if (targetBeforeKnockback != null &&
            targetBeforeKnockback.CurrentState !=
            UnitState.Dead)
        {
            float distanceToTarget =
                Vector3.Distance(
                    transform.position,
                    targetBeforeKnockback.transform.position);


            if (distanceToTarget <=
                GetAttackRange() +
                GetMovementOuterBuffer())
            {
                SetState(
                    UnitState.Attacking);

                yield break;
            }


            SetState(
                UnitState.Moving);

            yield break;
        }


        if (stateBeforeKnockback ==
            UnitState.Attacking &&
            HasTarget())
        {
            SetState(
                UnitState.Attacking);

            yield break;
        }


        SetState(
            UnitState.Idle);
    }


    // ============================================================
    // COMBAT STATE ACCESS
    // ============================================================

    protected virtual float GetAttackCooldownValue()
    {
        return 0f;
    }


    protected virtual void SetAttackCooldownValue(
        float value)
    {
    }


    // ============================================================
    // KNOCKBACK MOVEMENT HOOK
    // ============================================================

    protected virtual void ApplyKnockbackMovement(
        Vector3 direction,
        float distance,
        float duration,
        float elapsed)
    {
        // Movement implementation lives in UnitMovement.
    }


    protected virtual void BeginKnockbackRecovery()
    {
    }


    protected virtual void StopKnockback()
    {
        bool wasKnockedBack =
            isBeingKnockedBack;


        if (knockbackCoroutine != null)
        {
            StopCoroutine(
                knockbackCoroutine);

            knockbackCoroutine = null;
        }


        isBeingKnockedBack = false;


        if (wasKnockedBack)
        {
            OnKnockbackChanged?.Invoke(false);
        }
    }


    // ============================================================
    // LEGACY DAMAGE
    // ============================================================

    [Obsolete(
        "Use ReceiveHit(CombatHit) for combat damage."
    )]
    public virtual void TakeDamage(
        int damage)
    {
        if (CurrentState == UnitState.Dead)
            return;


        int finalDamage =
            Mathf.RoundToInt(
                damage *
                (1f -
                 GetDefense() / 100f));


        finalDamage =
            Mathf.Max(
                1,
                finalDamage);


        currentHealth -=
            finalDamage;


        HealthBarManager.Instance?.
            RefreshHealthBar(this);


        if (currentHealth <= 0)
        {
            Die();
        }
    }


    // ============================================================
    // DEATH
    // ============================================================

    protected virtual void Die()
    {
        SetState(
            UnitState.Dead);


        ClearTarget();

        ResetAttackAnimation();

        StopKnockback();


        OnDeath();


        UnitManager.Instance?.
            UnregisterUnit(this);


        HealthBarManager.Instance?.
            UnregisterUnit(this);


        gameObject.SetActive(false);
    }


    protected virtual void OnDeath()
    {
    }


    protected virtual void OnDestroy()
    {
        StopKnockback();

        UnitManager.Instance?.
            UnregisterUnit(this);
    }
}
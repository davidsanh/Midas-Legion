using Unity.AI.Assistant.Agents;
using UnityEngine;
using UnityEngine.AI;
using System;

public enum StrafeDirection
{
    None,
    Left,
    Right
}

public abstract class UnitMovement : UnitBehavior
{
    // ============================================================
    // NAVIGATION
    // ============================================================

    [Header("Navigation Acceleration")]

    [Tooltip(
        "Normal acceleration used while the unit is traveling."
    )]
    [Min(0f)]
    [SerializeField]
    protected float movementAcceleration = 8f;


    [Tooltip(
        "Acceleration used when the unit needs to slow down."
    )]
    [Min(0f)]
    [SerializeField]
    protected float brakingAcceleration = 20f;


    [Tooltip(
        "Distance from the destination where braking begins."
    )]
    [Min(0f)]
    [SerializeField]
    protected float brakingDistance = 2.5f;


    [Tooltip(
        "Automatically increase braking distance for faster units."
    )]
    [SerializeField]
    protected bool dynamicBrakingDistance = true;


    protected NavMeshAgent agent;


    // ============================================================
    // ROTATION
    // ============================================================

    [Header("Rotation")]

    [Tooltip(
        "How quickly the unit rotates toward its target."
    )]
    [Min(0f)]
    [SerializeField]
    protected float turnRate = 360f;


    // ============================================================
    // STRAFING
    // ============================================================

    [Header("Strafing")]

    [Tooltip(
        "Percentage of attack range the unit attempts to maintain "
        + "while strafing."
    )]
    [Range(0.1f, 1f)]
    [SerializeField]
    protected float strafeRangePercent = 0.85f;


    [Tooltip(
        "Minimum speed used while strafing."
    )]
    [Min(0f)]
    [SerializeField]
    protected float minStrafeSpeed = 1.5f;


    [Tooltip(
        "Maximum speed used while strafing."
    )]
    [Min(0f)]
    [SerializeField]
    protected float maxStrafeSpeed = 2.5f;


    [Tooltip(
        "Chance that the unit begins strafing after an attack "
        + "finishes."
    )]
    [Range(0f, 1f)]
    [SerializeField]
    protected float strafeChance = 0.25f;


    [Tooltip(
        "Maximum distance beyond attack range allowed while "
        + "positioning."
    )]
    [Min(0f)]
    [SerializeField]
    protected float strafeOuterBuffer = 0.35f;


    [Tooltip(
        "Distance inside desired range where the unit moves away."
    )]
    [Min(0f)]
    [SerializeField]
    protected float strafeInnerBuffer = 0.2f;


    protected StrafeDirection currentStrafeDirection =
        StrafeDirection.None;

    public StrafeDirection CurrentStrafeDirection =>
        currentStrafeDirection;

    public event Action<StrafeDirection> OnStrafeChanged;


    protected float currentStrafeSpeed;

    protected bool isStrafing;


    // ============================================================
    // KNOCKBACK RECOVERY
    // ============================================================

    [Header("Knockback Recovery")]

    [Tooltip(
        "How long the unit remains sluggish after knockback."
    )]
    [Min(0f)]
    [SerializeField]
    protected float recoveryTime = 0.5f;


    [Tooltip(
        "Acceleration multiplier immediately after knockback."
    )]
    [Range(0f, 1f)]
    [SerializeField]
    protected float recoveryAccelerationMultiplier = 0.25f;


    [Tooltip(
        "Curve used to restore acceleration during recovery."
    )]
    [SerializeField]
    protected AnimationCurve recoveryAccelerationCurve =
        AnimationCurve.EaseInOut(
            0f,
            0f,
            1f,
            1f);


    protected float recoveryTimer;


    protected bool IsRecoveringFromKnockback =>
        recoveryTimer > 0f;


    // ============================================================
    // KNOCKBACK MOVEMENT LOCK
    // ============================================================

    // This is owned entirely by UnitMovement.
    //
    // UnitBehavior owns isBeingKnockedBack and its lifecycle.
    // UnitMovement detects that lifecycle and temporarily removes
    // the NavMeshAgent from the equation.
    protected bool knockbackMovementLocked;


    // ============================================================
    // MOVEMENT SPEED
    // ============================================================

    public float CurrentMovementSpeed
    {
        get
        {
            if (agent == null ||
                !agent.enabled ||
                !agent.isOnNavMesh)
                return 0f;

            return agent.velocity.magnitude;
        }
    }


    // ============================================================
    // AWAKE
    // ============================================================

    protected override void Awake()
    {
        base.Awake();


        agent =
            GetComponent<NavMeshAgent>();


        if (agent != null)
        {
            agent.speed =
                movementSpeed;

            agent.angularSpeed =
                turnRate;

            agent.stoppingDistance =
                CombatRange * 0.8f;

            agent.autoBraking = true;

            agent.obstacleAvoidanceType =
                ObstacleAvoidanceType.HighQualityObstacleAvoidance;

            agent.avoidancePriority = 50;

            agent.updateRotation = true;

            agent.acceleration =
                movementAcceleration;
        }


        OnStateChanged +=
            HandleMovementStateChanged;
    }


    // ============================================================
    // DESTROY
    // ============================================================

    protected override void OnDestroy()
    {
        OnStateChanged -=
            HandleMovementStateChanged;

        base.OnDestroy();
    }


    // ============================================================
    // UPDATE
    // ============================================================

    protected virtual void Update()
    {
        UpdateKnockbackMovementLock();

        UpdateKnockbackRecovery();

        UpdateMovementState();
    }


    // ============================================================
    // STATE NOTIFICATION
    // ============================================================
    //
    // UnitBehavior tells us WHAT STATE the unit entered.
    //
    // UnitMovement decides how the physical movement system should
    // respond.
    // ============================================================

    protected virtual void HandleMovementStateChanged(
        UnitState state)
    {
        switch (state)
        {
            case UnitState.Pregame:

                StopMoving();

                DisableAgent();

                StopStrafing();

                break;


            case UnitState.Awakening:

                StopMoving();

                StopStrafing();

                break;


            case UnitState.Idle:

                StopMoving();

                StopStrafing();

                break;


            case UnitState.Moving:

                StopStrafing();

                EnableAgent();

                break;


            case UnitState.MovingToObjective:

                StopStrafing();

                EnableAgent();

                break;


            case UnitState.Attacking:

                StopMoving();

                LaunchStrafe();

                break;


            case UnitState.Dead:

                StopMoving();

                StopStrafing();

                DisableAgent();

                break;
        }
    }


    // ============================================================
    // MOVEMENT STATE UPDATE
    // ============================================================

    protected virtual void UpdateMovementState()
    {
        if (CurrentState == UnitState.Dead ||
            CurrentState == UnitState.Pregame ||
            CurrentState == UnitState.Awakening)
            return;


        // Knockback completely overrides normal movement.
        if (isBeingKnockedBack ||
            knockbackMovementLocked)
            return;


        switch (CurrentState)
        {
            case UnitState.Moving:

                UpdateTargetMovement();

                break;


            case UnitState.MovingToObjective:

                UpdateObjectiveMovement();

                break;


            case UnitState.Attacking:

                UpdateAttackPositioning();

                break;
        }


        UpdateNavigationAcceleration();
    }


    // ============================================================
    // TARGET MOVEMENT
    // ============================================================

    protected virtual void UpdateTargetMovement()
    {
        if (!HasTarget())
        {
            StopMoving();
            return;
        }


        if (agent == null ||
            !agent.enabled ||
            !agent.isOnNavMesh)
            return;


        agent.updateRotation = true;

        agent.isStopped = false;


        agent.SetDestination(
            currentTarget.transform.position);
    }


    // ============================================================
    // OBJECTIVE MOVEMENT
    // ============================================================

    protected virtual void UpdateObjectiveMovement()
    {
        if (!hasObjective)
        {
            StopMoving();
            return;
        }


        if (agent == null ||
            !agent.enabled ||
            !agent.isOnNavMesh)
            return;


        agent.updateRotation = true;

        agent.isStopped = false;


        agent.SetDestination(
            objectivePosition);
    }


    // ============================================================
    // ATTACK POSITIONING
    // ============================================================
    //
    // IMPORTANT:
    //
    // This does NOT decide whether the unit attacks.
    //
    // UnitBehavior does that.
    //
    // This only handles physical positioning while in the
    // Attacking state.
    // ============================================================

    protected virtual void UpdateAttackPositioning()
    {
        if (!HasTarget())
        {
            StopStrafing();
            StopMoving();
            return;
        }


        if (agent == null ||
            !agent.enabled ||
            !agent.isOnNavMesh)
            return;


        agent.updateRotation = false;


        float distance =
            Vector3.Distance(
                transform.position,
                currentTarget.transform.position);


        if (distance >
            CombatRange +
            strafeOuterBuffer)
        {
            StopStrafing();

            agent.updateRotation = true;

            SetState(
                UnitState.Moving);

            return;
        }


        if (IsPerformingAttack)
        {
            StopMoving();

            RotateTowardsTarget();

            return;
        }


        if (isStrafing)
        {
            UpdateStrafing();
        }
        else
        {
            StopMoving();
            RotateTowardsTarget();
        }
    }


    // ============================================================
    // PREPARATION
    // ============================================================

    public virtual void SetPreparationMode(
        bool enabled)
    {
        if (CurrentState == UnitState.Dead)
            return;


        if (enabled)
        {
            DisableAgent();

            SetState(
                UnitState.Pregame);
        }
        else
        {
            EnableMovement();
        }
    }


    // ============================================================
    // AWAKENING
    // ============================================================

    public virtual void EnableMovement()
    {
        EnableAgent();

        EnableAI();

        SetState(UnitState.Idle);

        if (hasObjective)
        {
            SetState(UnitState.MovingToObjective);
        }

        OnMovementEnabled();
    }

    protected virtual void OnMovementEnabled()
    {
    }


    public virtual void TeleportDuringPreparation(
        Vector3 position,
        Quaternion rotation)
    {
        if (CurrentState == UnitState.Dead)
            return;


        bool wasEnabled =
            agent != null &&
            agent.enabled;


        if (agent != null &&
            agent.enabled)
        {
            agent.enabled = false;
        }


        transform.SetPositionAndRotation(
            position,
            rotation);


        if (wasEnabled)
        {
            EnableAgent();
        }


        SetState(
            UnitState.Pregame);
    }


    // ============================================================
    // NAVIGATION ENABLE / DISABLE
    // ============================================================

    protected virtual void DisableAgent()
    {
        if (agent != null &&
            agent.enabled)
        {
            agent.enabled = false;
        }
    }


    protected virtual void EnableAgent()
    {
        if (agent == null)
            return;


        if (!agent.enabled)
        {
            agent.enabled = true;


            if (NavMesh.SamplePosition(
                transform.position,
                out NavMeshHit hit,
                2f,
                NavMesh.AllAreas))
            {
                agent.Warp(
                    hit.position);
            }
        }


        agent.speed =
            movementSpeed;

        agent.angularSpeed =
            turnRate;

        agent.acceleration =
            movementAcceleration;

        agent.autoBraking = true;

        agent.stoppingDistance =
            CombatRange * 0.8f;
    }


    // ============================================================
    // MOVEMENT COMMANDS
    // ============================================================

    public virtual void MoveTo(
        Vector3 destination)
    {
        if (CurrentState == UnitState.Dead)
            return;

        if (isBeingKnockedBack ||
            knockbackMovementLocked)
            return;


        SetTargetMovementDestination(
            destination);


        ResetAttackAnimation();


        SetState(
            UnitState.Moving);
    }


    public virtual void MoveToObjective(
        Vector3 destination)
    {
        if (CurrentState == UnitState.Dead)
            return;

        if (isBeingKnockedBack ||
            knockbackMovementLocked)
            return;


        objectivePosition =
            destination;

        hasObjective = true;


        ResetAttackAnimation();


        SetState(
            UnitState.MovingToObjective);
    }


    protected virtual void SetTargetMovementDestination(
        Vector3 destination)
    {
        if (isBeingKnockedBack ||
            knockbackMovementLocked)
            return;


        EnableAgent();


        if (agent == null ||
            !agent.enabled ||
            !agent.isOnNavMesh)
            return;


        agent.isStopped = false;

        agent.SetDestination(
            destination);
    }


    public virtual void StopMoving()
    {
        if (agent == null ||
            !agent.enabled)
            return;


        SetBrakingAcceleration();

        agent.isStopped = true;
    }


    // ============================================================
    // ACCELERATION
    // ============================================================

    protected virtual float GetRecoveryAcceleration()
    {
        if (!IsRecoveringFromKnockback)
            return movementAcceleration;


        if (recoveryTime <= 0f)
            return movementAcceleration;


        float normalizedTime =
            1f -
            (recoveryTimer /
             recoveryTime);


        normalizedTime =
            Mathf.Clamp01(
                normalizedTime);


        float curveValue =
            recoveryAccelerationCurve.Evaluate(
                normalizedTime);


        float startingAcceleration =
            movementAcceleration *
            recoveryAccelerationMultiplier;


        return Mathf.Lerp(
            startingAcceleration,
            movementAcceleration,
            curveValue);
    }


    protected virtual void SetMovementAcceleration()
    {
        if (agent == null ||
            !agent.enabled)
            return;


        agent.acceleration =
            GetRecoveryAcceleration();
    }


    protected virtual void SetBrakingAcceleration()
    {
        if (agent == null ||
            !agent.enabled)
            return;


        agent.acceleration =
            brakingAcceleration;
    }


    // ============================================================
    // BRAKING
    // ============================================================

    protected virtual float GetDynamicBrakingDistance()
    {
        float distance =
            brakingDistance;


        if (!dynamicBrakingDistance)
            return distance;


        if (agent == null ||
            !agent.enabled)
            return distance;


        float speed =
            agent.velocity.magnitude;


        if (speed <= 0.01f)
            return distance;


        float deceleration =
            Mathf.Max(
                0.01f,
                brakingAcceleration);


        float requiredStoppingDistance =
            (speed * speed) /
            (2f * deceleration);


        return Mathf.Max(
            distance,
            requiredStoppingDistance);
    }


    protected virtual void UpdateNavigationAcceleration()
    {
        if (isBeingKnockedBack ||
            knockbackMovementLocked)
            return;


        if (agent == null ||
            !agent.enabled ||
            !agent.isOnNavMesh)
            return;


        if (agent.isStopped)
        {
            SetBrakingAcceleration();
            return;
        }


        if (!agent.hasPath)
        {
            SetMovementAcceleration();
            return;
        }


        float remainingDistance =
            agent.remainingDistance;


        float stoppingThreshold =
            GetDynamicBrakingDistance();


        if (remainingDistance <=
            stoppingThreshold)
        {
            SetBrakingAcceleration();
        }
        else
        {
            SetMovementAcceleration();
        }
    }


    // ============================================================
    // ROTATION
    // ============================================================

    protected virtual void RotateTowardsTarget()
    {
        if (isBeingKnockedBack ||
            knockbackMovementLocked)
            return;


        if (currentTarget == null)
            return;


        Vector3 direction =
            currentTarget.transform.position -
            transform.position;

        direction.y = 0f;


        if (direction.sqrMagnitude <=
            0.001f)
            return;


        direction.Normalize();


        Quaternion targetRotation =
            Quaternion.LookRotation(
                direction);


        transform.rotation =
            Quaternion.RotateTowards(
                transform.rotation,
                targetRotation,
                turnRate *
                Time.deltaTime);
    }


    // ============================================================
    // STRAFE
    // ============================================================

    protected virtual void LaunchStrafe()
    {
        StopStrafing();


        if (isBeingKnockedBack ||
            knockbackMovementLocked)
            return;


        if (!HasTarget())
            return;


        if (UnityEngine.Random.value >=
            strafeChance)
            return;


        StrafeDirection direction =
            UnityEngine.Random.value < 0.5f
                ? StrafeDirection.Left
                : StrafeDirection.Right;


        float minimum =
            Mathf.Min(
                minStrafeSpeed,
                maxStrafeSpeed);


        float maximum =
            Mathf.Max(
                minStrafeSpeed,
                maxStrafeSpeed);


        currentStrafeSpeed =
            UnityEngine.Random.Range(
                minimum,
                maximum);


        isStrafing = true;

        SetStrafeDirection(
            direction);
    }


    protected virtual void StopStrafing()
    {
        bool wasStrafing =
            isStrafing ||
            currentStrafeDirection !=
            StrafeDirection.None;


        isStrafing = false;

        currentStrafeSpeed = 0f;


        if (wasStrafing)
        {
            SetStrafeDirection(
                StrafeDirection.None);
        }
    }


    protected virtual void SetStrafeDirection(
        StrafeDirection direction)
    {
        if (currentStrafeDirection ==
            direction)
            return;


        currentStrafeDirection =
            direction;


        OnStrafeChanged?.Invoke(
            currentStrafeDirection);
    }


    protected virtual void UpdateStrafing()
    {
        if (!isStrafing)
            return;

        if (isBeingKnockedBack ||
            knockbackMovementLocked)
            return;

        if (!HasTarget())
        {
            StopStrafing();
            return;
        }

        if (agent == null ||
            !agent.enabled ||
            !agent.isOnNavMesh)
            return;


        agent.updateRotation = false;


        Vector3 toTarget =
            currentTarget.transform.position -
            transform.position;

        toTarget.y = 0f;


        float distance =
            toTarget.magnitude;


        if (distance <= 0.001f)
            return;


        Vector3 radial =
            toTarget.normalized;


        Vector3 tangent;


        if (currentStrafeDirection ==
            StrafeDirection.Left)
        {
            tangent =
                new Vector3(
                    -radial.z,
                    0f,
                    radial.x);
        }
        else
        {
            tangent =
                new Vector3(
                    radial.z,
                    0f,
                    -radial.x);
        }


        tangent.Normalize();


        float desiredDistance =
            CombatRange *
            strafeRangePercent;


        float minimumDistance =
            desiredDistance -
            strafeInnerBuffer;


        float maximumDistance =
            CombatRange +
            strafeOuterBuffer;


        Vector3 movementDirection;


        if (distance > maximumDistance)
        {
            movementDirection =
                (radial * 0.75f) +
                (tangent * 0.25f);
        }
        else if (distance < minimumDistance)
        {
            movementDirection =
                (-radial * 0.75f) +
                (tangent * 0.25f);
        }
        else
        {
            movementDirection =
                tangent;
        }


        if (movementDirection.sqrMagnitude <=
            0.0001f)
            return;


        movementDirection.Normalize();


        Vector3 movement =
            movementDirection *
            currentStrafeSpeed *
            Time.deltaTime;


        agent.Move(
            movement);


        RotateTowardsTarget();
    }


    // ============================================================
    // KNOCKBACK MOVEMENT LOCK
    // ============================================================
    //
    // UnitBehavior owns isBeingKnockedBack.
    //
    // UnitMovement watches that flag and temporarily disables
    // navigation so the NavMeshAgent cannot fight the knockback.
    // ============================================================

    protected virtual void UpdateKnockbackMovementLock()
    {
        // --------------------------------------------------------
        // KNOCKBACK STARTED
        // --------------------------------------------------------

        if (isBeingKnockedBack &&
            !knockbackMovementLocked)
        {
            BeginKnockbackMovementLock();
        }


        // --------------------------------------------------------
        // KNOCKBACK FINISHED
        // --------------------------------------------------------

        else if (!isBeingKnockedBack &&
                 knockbackMovementLocked)
        {
            EndKnockbackMovementLock();
        }
    }


    protected virtual void BeginKnockbackMovementLock()
    {
        knockbackMovementLocked = true;


        // Knockback immediately cancels strafing.
        StopStrafing();


        if (agent == null)
            return;


        if (agent.enabled)
        {
            // Stop the agent before removing it from the NavMesh.
            agent.isStopped = true;

            agent.ResetPath();

            agent.velocity =
                Vector3.zero;

            agent.updateRotation = false;

            agent.enabled = false;
        }
    }


    protected virtual void EndKnockbackMovementLock()
    {
        knockbackMovementLocked = false;


        if (agent == null)
            return;


        // --------------------------------------------------------
        // Reconnect the unit to the NavMesh.
        // --------------------------------------------------------

        if (!agent.enabled)
        {
            agent.enabled = true;


            if (NavMesh.SamplePosition(
                transform.position,
                out NavMeshHit hit,
                2f,
                NavMesh.AllAreas))
            {
                agent.Warp(
                    hit.position);
            }
        }


        agent.speed =
            movementSpeed;

        agent.angularSpeed =
            turnRate;

        agent.acceleration =
            GetRecoveryAcceleration();

        agent.autoBraking = true;

        agent.stoppingDistance =
            CombatRange * 0.8f;

        agent.updateRotation = true;

        agent.isStopped = false;


        // Begin the existing sluggish recovery.
        BeginKnockbackRecovery();
    }


    // ============================================================
    // KNOCKBACK RECOVERY
    // ============================================================

    protected virtual void BeginKnockbackRecovery()
    {
        if (recoveryTime <= 0f)
        {
            recoveryTimer = 0f;
            return;
        }


        recoveryTimer =
            recoveryTime;
    }


    protected virtual void UpdateKnockbackRecovery()
    {
        if (recoveryTimer <= 0f)
            return;


        recoveryTimer -=
            Time.deltaTime;


        if (recoveryTimer < 0f)
            recoveryTimer = 0f;


        if (agent == null ||
            !agent.enabled)
            return;


        agent.acceleration =
            GetRecoveryAcceleration();
    }


    // ============================================================
    // KNOCKBACK MOVEMENT
    // ============================================================
    //
    // UnitBehavior owns the coroutine/lifecycle.
    //
    // UnitMovement owns the actual displacement.
    //
    // During knockback the NavMeshAgent is disabled, so we move
    // the transform directly.
    // ============================================================

    protected override void ApplyKnockbackMovement(
        Vector3 direction,
        float distance,
        float duration,
        float elapsed)
    {
        if (duration <= 0f)
            return;


        float speed =
            distance / duration;


        float movement =
            speed *
            Time.deltaTime;


        // During knockback we deliberately bypass NavMeshAgent.
        //
        // This prevents navigation, pathfinding and obstacle
        // avoidance from fighting the forced displacement.

        transform.position +=
            direction *
            movement;
    }


    // ============================================================
    // MOVEMENT BUFFER
    // ============================================================

    protected override float GetMovementOuterBuffer()
    {
        return strafeOuterBuffer;
    }
}
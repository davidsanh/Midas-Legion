using UnityEngine;
using UnityEngine.AI;

public abstract class UnitMovement : UnitBehavior
{
    // NavMeshAgent requires a finite acceleration; this reaches full speed in one frame.
    private const float InstantMovementAcceleration = 1000000f;

    // ============================================================
    // NAVIGATION
    // ============================================================

    protected NavMeshAgent agent;
    private const float FogBoundaryY = -.5f;
    private Vector3 lastDryPosition;
    private bool hasDryPosition;
    private float fogPathRetryTime;

    [Header("Crowd Spacing")]
    [Tooltip("Extra avoidance radius around each unit. A value of 0.2 requests a 0.4-unit gap between two units' original navigation boundaries. Crowd avoidance cannot guarantee this gap in tight spaces.")]
    [SerializeField, Min(0f)] private float crowdSpacingPadding = 0.2f;

    // Stopped agents still participate in avoidance, but cannot move the unit.
    private bool stationaryPositionLocked;
    [SerializeField, Min(0.05f)] private float chaseRepathInterval = 0.2f;
    private float nextChaseRepathTime;
    private UnitBehavior lastChaseTarget;
    private Vector3 lastChaseDestination;
    private float chaseRepathDelay;
    private bool chaseDestinationAccepted;
    private Animator unitAnimator;

    [Header("Move Arrival")]
    [SerializeField, Min(0.05f)] private float arrivalTolerance = 0.25f;

    // Shared by one command, so arrival checks do not scan the other units.
    public sealed class GroupMoveOrder
    {
        private Vector3 settledPositionSum;
        private int settledCount;
        private readonly float maximumRadius;
        private readonly float spacing;

        public GroupMoveOrder(int unitCount, float unitRadius)
        {
            spacing = Mathf.Max(0.5f, unitRadius * 2f + 0.15f);
            maximumRadius = Mathf.Max(spacing, Mathf.Sqrt(unitCount) * spacing * 0.75f);
        }

        public bool IsNearSettledGroup(Vector3 position, float remainingDistance)
        {
            if (settledCount == 0)
                return false;
            float radius = Mathf.Min(maximumRadius, Mathf.Sqrt(settledCount + 1) * spacing);
            // Path distance prevents joining through walls or from another floor.
            return remainingDistance <= maximumRadius * 2f &&
                (position - settledPositionSum / settledCount).sqrMagnitude <= radius * radius;
        }

        public void AddArrival(Vector3 position) { settledPositionSum += position; settledCount++; }
        public void RemoveArrival(Vector3 position) { settledPositionSum -= position; settledCount--; }
    }

    public float NavigationRadius => agent != null ? agent.radius : 0.3f;
    private GroupMoveOrder groupMoveOrder;
    private bool recordedGroupArrival;
    private Vector3 groupArrivalPosition;

    private void ClearGroupMoveOrder()
    {
        if (recordedGroupArrival && groupMoveOrder != null)
            groupMoveOrder.RemoveArrival(groupArrivalPosition);
        recordedGroupArrival = false;
        groupMoveOrder = null;
    }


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


    [Header("Attack Positioning")]
    [Tooltip("Extra distance tolerated during an active swing. Between attacks, units chase whenever the target is outside attack range.")]
    [Min(0f)]
    [UnityEngine.Serialization.FormerlySerializedAs("strafeOuterBuffer")]
    [SerializeField]
    protected float attackOuterBuffer = 0.35f;


    // ============================================================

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

    private Vector3 previousMovementPosition;
    private float measuredMovementSpeed;

    protected override void OnEnable()
    {
        base.OnEnable();
        AlignEnemyToNavMesh();
        previousMovementPosition = transform.position;
        measuredMovementSpeed = 0f;
    }

    public float CurrentMovementSpeed
    {
        get
        {
            if (agent == null ||
                !agent.enabled ||
                !agent.isOnNavMesh || agent.isStopped || stationaryPositionLocked ||
                isBeingKnockedBack || knockbackMovementLocked)
                return 0f;

            return measuredMovementSpeed;
        }
    }


    // ============================================================
    // AWAKE
    // ============================================================

    protected override void Awake()
    {
        base.Awake();
        chaseRepathDelay = ((uint)GetInstanceID() % 17) * (0.05f / 16f);


        agent =
            GetComponent<NavMeshAgent>();

        // Navigation and scripted knockback own movement, never contact forces.
        if (TryGetComponent(out Rigidbody body))
        {
            body.isKinematic = true;
            body.useGravity = false;
        }

        unitAnimator = GetComponentInChildren<Animator>();
        if (unitAnimator != null)
            unitAnimator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;


        if (agent != null)
        {
            // Keep physical and weapon colliders unchanged; only give crowd
            // avoidance more room around the prefab's navigation footprint.
            agent.radius += crowdSpacingPadding;

            agent.speed =
                EffectiveMovementSpeed;

            agent.angularSpeed =
                turnRate;

            agent.stoppingDistance =
                CombatRange * 0.8f;

            agent.autoBraking = false;

            agent.obstacleAvoidanceType =
                ObstacleAvoidanceType.MedQualityObstacleAvoidance;

            agent.avoidancePriority = 50;

            agent.updateRotation = true;

            agent.acceleration =
                InstantMovementAcceleration;
        }


        OnStateChanged +=
            HandleMovementStateChanged;

        if (CurrentState == UnitState.Idle)
            StopMoving();
    }


    // ============================================================
    // DESTROY
    // ============================================================

    protected override void Start()
    {
        // Scene surfaces have finished enabling by Start, regardless of Awake order.
        AlignEnemyToNavMesh();
        base.Start();
    }

    private void AlignEnemyToNavMesh()
    {
        if (Faction != Faction.Enemy || agent == null || IsPlacementGhost || CurrentState == UnitState.Dead)
            return;
        var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
        if (!NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 2f, filter) ||
            !CanEnterNavigationPosition(hit.position))
            return;

        // Preparation keeps enemies stationary with their agents disabled. Align the
        // transform now instead of deferring the height correction to EnableAgent.
        if (agent.enabled && agent.isOnNavMesh)
            agent.Warp(hit.position);
        else
            transform.position = hit.position;
        if (CanEnterNavigationPosition(transform.position))
        {
            lastDryPosition = transform.position;
            hasDryPosition = true;
        }
    }

    protected override void OnDestroy()
    {
        ClearGroupMoveOrder();
        OnStateChanged -=
            HandleMovementStateChanged;

        base.OnDestroy();
    }


    // ============================================================
    // UPDATE
    // ============================================================

    protected virtual void Update()
    {
        if (Faction == Faction.Enemy && CurrentState != UnitState.Dead)
        {
            KeepEnemyOnDryGround();
            if (currentTarget != null && !CanEnterNavigationPosition(currentTarget.transform.position))
            {
                ClearTarget();
                if (CurrentState == UnitState.Moving || CurrentState == UnitState.Attacking)
                {
                    ResetAttackAnimation();
                    ResumePreviousOrder();
                }
            }
        }

        // Animate actual ground movement, including being blocked by a crowd.
        Vector3 displacement = transform.position - previousMovementPosition;
        displacement.y = 0f;
        measuredMovementSpeed = Time.deltaTime > 0f
            ? displacement.magnitude / Time.deltaTime : 0f;
        previousMovementPosition = transform.position;

        UpdateKnockbackMovementLock();

        UpdateMovementState();

        // Keep the crowd simulation at the held position without moving the Transform.
        if (stationaryPositionLocked && !isBeingKnockedBack &&
            !knockbackMovementLocked && agent != null && agent.enabled && agent.isOnNavMesh)
            agent.nextPosition = transform.position;
    }

    private bool CanEnterNavigationPosition(Vector3 position) =>
        Faction != Faction.Enemy || position.y >= FogBoundaryY;

    private void KeepEnemyOnDryGround()
    {
        if (CanEnterNavigationPosition(transform.position))
        {
            lastDryPosition = transform.position;
            hasDryPosition = true;
            return;
        }

        // The shared NavMesh can route across low ground. Reject that step for enemies.
        if (hasDryPosition)
        {
            if (agent == null || !agent.enabled || !agent.isOnNavMesh || !agent.Warp(lastDryPosition))
                transform.position = lastDryPosition;
        }

        if (agent != null && agent.enabled && agent.isOnNavMesh)
            agent.ResetPath();
        StopMoving();
        fogPathRetryTime = Time.time + .5f;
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
        lastChaseTarget = null;
        // Combat hit detection uses animated attachment transforms even offscreen.
        if (unitAnimator != null)
            unitAnimator.cullingMode = state == UnitState.Moving || state == UnitState.Attacking ||
                state == UnitState.Awakening ? AnimatorCullingMode.AlwaysAnimate :
                AnimatorCullingMode.CullUpdateTransforms;
        if (recordedGroupArrival &&
            (state == UnitState.Moving || state == UnitState.MovingToObjective))
            ClearGroupMoveOrder();
        switch (state)
        {
            case UnitState.Pregame:

                hasDirectAttackOrder = false;
                hasPlayerMoveOrder = false;
                hasHoldPositionOrder = false;

                StopMoving();

                if (Faction == Faction.Player && !IsPlacementGhost)
                    AttachToNavMeshDuringPreparation(transform.position, transform.rotation);
                else
                {
                    AlignEnemyToNavMesh();
                    DisableAgent();
                }

                break;


            case UnitState.Awakening:

                StopMoving();

                break;


            case UnitState.HoldPosition:
            case UnitState.Idle:

                StopMoving();

                break;


            case UnitState.Moving:

                EnableAgent();

                break;


            case UnitState.MovingToObjective:

                EnableAgent();

                break;


            case UnitState.Attacking:

                StopMoving();

                break;


            case UnitState.Dead:

                ClearGroupMoveOrder();
                StopMoving();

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
            knockbackMovementLocked || Time.time < fogPathRetryTime)
            return;


        ConfigureNavigationForDestination();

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

        ResumeAgentMovement();


        bool targetChanged = lastChaseTarget != currentTarget;
        if (!targetChanged && (agent.pathPending || Time.time < nextChaseRepathTime))
            return;

        const float targetMovementThreshold = 0.15f;
        Vector3 destination = currentTarget.transform.position;
        if (!targetChanged && chaseDestinationAccepted && agent.hasPath && !agent.isPathStale &&
            agent.pathStatus == NavMeshPathStatus.PathComplete &&
            (destination - lastChaseDestination).sqrMagnitude < targetMovementThreshold * targetMovementThreshold)
            return;

        chaseDestinationAccepted = agent.SetDestination(destination);
        lastChaseDestination = destination;
        lastChaseTarget = currentTarget;
        nextChaseRepathTime = Time.time + chaseRepathInterval + chaseRepathDelay;
    }


    // ============================================================
    // OBJECTIVE MOVEMENT
    // ============================================================

    protected virtual void UpdateObjectiveMovement()
    {
        if (!hasObjective || !CanEnterNavigationPosition(objectivePosition))
        {
            StopMoving();
            return;
        }


        if (agent == null ||
            !agent.enabled ||
            !agent.isOnNavMesh)
            return;


        agent.updateRotation = true;

        ResumeAgentMovement();


        float tolerance = Mathf.Max(arrivalTolerance, agent.speed * Time.deltaTime);
        if (hasPlayerMoveOrder && !agent.pathPending &&
            (!agent.hasPath || agent.pathStatus == NavMeshPathStatus.PathComplete) &&
            (((!agent.hasPath || agent.remainingDistance <= tolerance) &&
              (transform.position - objectivePosition).sqrMagnitude <= tolerance * tolerance) ||
             (agent.hasPath && groupMoveOrder != null && groupMoveOrder.IsNearSettledGroup(
                 transform.position, agent.remainingDistance))))
        {
            // Stop where we arrived; never snap multiple units onto the clicked point.
            GroupMoveOrder completedGroup = groupMoveOrder;
            agent.velocity = Vector3.zero;
            bool shouldHold = !playerAttackMove;
            hasPlayerMoveOrder = false;
            hasObjective = false;
            agent.ResetPath();
            if (shouldHold)
                HoldPosition();
            else
            {
                canAcquireTargets = true;
                StopMoving();
                SetState(UnitState.Idle);
            }
            groupMoveOrder = completedGroup;
            if (groupMoveOrder != null)
            {
                groupArrivalPosition = transform.position;
                groupMoveOrder.AddArrival(groupArrivalPosition);
                recordedGroupArrival = true;
            }
            return;
        }

        if (!agent.hasPath || (agent.destination - objectivePosition).sqrMagnitude > 0.0001f)
            agent.SetDestination(objectivePosition);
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


        float positioningRange = CombatRange + (IsPerformingAttack ? attackOuterBuffer : 0f);

        if (distance > positioningRange)
        {

            agent.updateRotation = true;

            SetState(
                UnitState.Moving);

            return;
        }


        StopMoving();
        RotateTowardsTarget();
    }


    // ============================================================
    // PREPARATION
    // ============================================================

    public override void SetPreparationMode(
        bool enabled)
    {
        if (enabled)
            hasPlayerMoveOrder = false;

        if (CurrentState == UnitState.Dead)
            return;


        if (enabled)
        {
            SetState(UnitState.Pregame);
            if (Faction == Faction.Player && !IsPlacementGhost)
                AttachToNavMeshDuringPreparation(transform.position, transform.rotation);
            else
            {
                AlignEnemyToNavMesh();
                DisableAgent();
            }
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

        SetState(UnitState.Pregame);
        AttachToNavMeshDuringPreparation(position, rotation);
    }

    internal void TeleportFormationMemberDuringPreparation(Vector3 position, Quaternion rotation,
        System.Collections.Generic.IReadOnlyCollection<UnitMovement> movingGroup)
    {
        if (CurrentState == UnitState.Dead || GameStateManager.Instance == null ||
            GameStateManager.Instance.CurrentState != GameState.Preparation)
            return;
        SetState(UnitState.Pregame);
        AttachToNavMeshDuringPreparation(position, rotation, movingGroup);
    }
    private void AttachToNavMeshDuringPreparation(Vector3 position, Quaternion rotation,
        System.Collections.Generic.IReadOnlyCollection<UnitMovement> movingGroup = null)
    {
        if (agent == null || IsPlacementGhost)
            return;

        NavMeshQueryFilter filter = new NavMeshQueryFilter
        {
            agentTypeID = agent.agentTypeID,
            areaMask = agent.areaMask
        };
        if (!NavMesh.SamplePosition(position, out NavMeshHit hit, 2f, filter))
        {
            // Leave the existing position unchanged when no compatible surface exists.
            return;
        }

        if (!SkeletonPlacementValidation.IsClear(gameObject, hit.position, movingGroup))
            return;

        if (!agent.enabled)
        {
            transform.SetPositionAndRotation(hit.position, rotation);
            agent.enabled = true;
        }
        if (!agent.Warp(hit.position))
            return;

        agent.ResetPath();
        StopMoving();
        agent.updateRotation = false;
        transform.rotation = rotation;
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
                NavMesh.AllAreas) && CanEnterNavigationPosition(hit.position))
            {
                agent.Warp(
                    hit.position);
            }
        }


        agent.speed =
            EffectiveMovementSpeed;

        agent.angularSpeed =
            turnRate;

        agent.acceleration =
            InstantMovementAcceleration;

        ConfigureNavigationForDestination();
    }


    // ============================================================
    // MOVEMENT COMMANDS
    // ============================================================

    private bool hasDirectAttackOrder;
    private UnitBehavior commandedAttackTarget;
    private bool hasPlayerMoveOrder;
    private bool playerAttackMove;
    private bool hasHoldPositionOrder;
    private UnitBehavior holdRetaliationTarget;

    public override void TickAI()
    {
        if (hasDirectAttackOrder && CurrentState != UnitState.Dead &&
            CurrentState != UnitState.Pregame && CurrentState != UnitState.Awakening)
        {
            if (commandedAttackTarget == null || !commandedAttackTarget.gameObject.activeInHierarchy ||
                !IsValidTarget(commandedAttackTarget))
            {
                HoldPosition();
                return;
            }
            SetTarget(commandedAttackTarget);
            if (!isBeingKnockedBack && !knockbackMovementLocked &&
                CurrentState != UnitState.Moving && CurrentState != UnitState.Attacking)
                SetState(UnitState.Moving);
        }

        if (hasHoldPositionOrder && CurrentState != UnitState.Dead &&
            CurrentState != UnitState.Pregame && CurrentState != UnitState.Awakening)
        {
            if (isBeingKnockedBack || knockbackMovementLocked)
                return;
            // Knockback recovery can restore an old target or objective.
            // A hold order only permits the recorded attacker.
            hasObjective = false;
            currentTarget = holdRetaliationTarget;
            if (!HasTarget())
            {
                ResetAttackAnimation();
                SetState(UnitState.HoldPosition);
                StopMoving();
                return;
            }
            if (CurrentState == UnitState.HoldPosition || CurrentState == UnitState.Idle)
                SetState(UnitState.Moving);
        }

        if (hasPlayerMoveOrder && !playerAttackMove &&
            CurrentState != UnitState.Dead && CurrentState != UnitState.Pregame &&
            CurrentState != UnitState.Awakening)
        {
            ClearTarget();
            if (!isBeingKnockedBack && !knockbackMovementLocked)
                SetState(UnitState.MovingToObjective);
            return;
        }

        if (hasPlayerMoveOrder && playerAttackMove && !HasTarget() &&
            CurrentState != UnitState.Dead && CurrentState != UnitState.Pregame &&
            CurrentState != UnitState.Awakening && !isBeingKnockedBack)
            SetState(UnitState.MovingToObjective);

        base.TickAI();
    }

    public virtual void Stop()
    {
        if (Faction != Faction.Player || CurrentState == UnitState.Dead ||
            CurrentState == UnitState.Pregame || CurrentState == UnitState.Awakening ||
            GameStateManager.Instance == null ||
            GameStateManager.Instance.CurrentState != GameState.Battle)
            return;

        ClearGroupMoveOrder();
        hasPlayerMoveOrder = false;
        playerAttackMove = false;
        hasDirectAttackOrder = false;
        commandedAttackTarget = null;
        hasHoldPositionOrder = false;
        holdRetaliationTarget = null;
        ClearObjective();
        ClearTarget();
        ResetAttackAnimation();
        EnableAI();
        if (agent != null && agent.enabled && agent.isOnNavMesh)
            agent.ResetPath();
        StopMoving();
        SetState(UnitState.Idle);
    }

    public virtual void HoldPosition()
    {
        if (Faction != Faction.Player || CurrentState == UnitState.Dead ||
            CurrentState == UnitState.Pregame || CurrentState == UnitState.Awakening ||
            GameStateManager.Instance == null ||
            GameStateManager.Instance.CurrentState != GameState.Battle)
            return;

        ClearGroupMoveOrder();
        hasPlayerMoveOrder = false;
        hasDirectAttackOrder = false;
        hasHoldPositionOrder = true;
        holdRetaliationTarget = null;
        hasObjective = false;
        canAcquireTargets = false;
        ClearTarget();
        ResetAttackAnimation();
        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.ResetPath();
            agent.velocity = Vector3.zero;
        }
        StopMoving();
        SetState(UnitState.HoldPosition);
    }

    protected override void CheckForTargets()
    {
        if (hasDirectAttackOrder || hasHoldPositionOrder || (hasPlayerMoveOrder && !playerAttackMove))
            return;
        base.CheckForTargets();
    }

    protected override void ResumePreviousOrder()
    {
        if (hasHoldPositionOrder)
        {
            ClearTarget();
            SetState(UnitState.HoldPosition);
            StopMoving();
            return;
        }
        base.ResumePreviousOrder();
    }

    public override void ReceiveHit(CombatHit hit)
    {
        // Record retaliation before damage processing starts a knockback coroutine.
        if (hasHoldPositionOrder && CurrentState != UnitState.Dead &&
            hit.Target == this && hit.Attacker != null &&
            hit.Attacker.CurrentState != UnitState.Dead && IsEnemy(hit.Attacker))
        {
            holdRetaliationTarget = hit.Attacker;
            SetTarget(hit.Attacker);
            if (!isBeingKnockedBack && !knockbackMovementLocked)
                SetState(UnitState.Moving);
        }
        base.ReceiveHit(hit);
    }
    public bool AttackTarget(UnitBehavior enemy)
    {
        if (Faction != Faction.Player || CurrentState == UnitState.Dead ||
            CurrentState == UnitState.Pregame || CurrentState == UnitState.Awakening ||
            GameStateManager.Instance == null ||
            GameStateManager.Instance.CurrentState != GameState.Battle ||
            isBeingKnockedBack || knockbackMovementLocked || !IsValidTarget(enemy))
            return false;
        EnableAgent();
        if (agent == null || !agent.enabled || !agent.isOnNavMesh)
            return false;

        ClearGroupMoveOrder();
        hasPlayerMoveOrder = false;
        hasHoldPositionOrder = false;
        hasObjective = false;
        canAcquireTargets = false;
        hasDirectAttackOrder = true;
        commandedAttackTarget = enemy;
        ResetAttackAnimation();
        SetTarget(enemy);
        SetState(UnitState.Moving);
        UpdateTargetMovement();
        return true;
    }

    public override void SetTarget(UnitBehavior target)
    {
        if (hasDirectAttackOrder && target != commandedAttackTarget)
            return;
        if (target != null && !CanEnterNavigationPosition(target.transform.position))
            return;
        base.SetTarget(target);
    }

    protected override bool IsValidTarget(UnitBehavior unit) =>
        base.IsValidTarget(unit) && CanEnterNavigationPosition(unit.transform.position);

    public override bool HasTarget() =>
        base.HasTarget() && CanEnterNavigationPosition(currentTarget.transform.position);
    public virtual void MoveTo(Vector3 destination)
    {
        IssuePlayerMove(destination, false);
    }

    public virtual void AttackMoveTo(Vector3 destination)
    {
        IssuePlayerMove(destination, true);
    }

    public bool MoveWithGroup(Vector3 destination, bool attackMove, GroupMoveOrder group)
    {
        if (!IssuePlayerMove(destination, attackMove))
            return false;
        groupMoveOrder = group;
        return true;
    }

    private bool IssuePlayerMove(Vector3 destination, bool attackMove)
    {
        if (Faction != Faction.Player || CurrentState == UnitState.Dead ||
            CurrentState == UnitState.Pregame || CurrentState == UnitState.Awakening ||
            GameStateManager.Instance == null ||
            GameStateManager.Instance.CurrentState != GameState.Battle ||
            isBeingKnockedBack || knockbackMovementLocked)
            return false;

        EnableAgent();
        if (agent == null || !agent.enabled || !agent.isOnNavMesh)
            return false;

        NavMeshPath path = new NavMeshPath();
        if (!agent.CalculatePath(destination, path) ||
            path.status != NavMeshPathStatus.PathComplete)
            return false;

        bool continueCombat = attackMove && HasTarget() && IsValidTarget(currentTarget) &&
            (CurrentState == UnitState.Attacking || CurrentState == UnitState.Moving);

        ClearGroupMoveOrder();
        hasDirectAttackOrder = false;
        commandedAttackTarget = null;
        hasHoldPositionOrder = false;
        holdRetaliationTarget = null;
        hasPlayerMoveOrder = true;
        playerAttackMove = attackMove;
        canAcquireTargets = attackMove;
        objectivePosition = destination;
        hasObjective = true;

        // Attack-move updates the destination after combat without interrupting
        // the current swing, enemy pursuit, or facing for even a single frame.
        if (continueCombat)
            return true;

        ClearTarget();
        ResetAttackAnimation();
        SetState(UnitState.MovingToObjective);
        ConfigureNavigationForDestination();
        agent.updateRotation = true;
        ResumeAgentMovement();
        agent.SetPath(path);
        return true;
    }
    public virtual void MoveToObjective(
        Vector3 destination)
    {
        if (CurrentState == UnitState.Dead)
            return;

        if (isBeingKnockedBack ||
            knockbackMovementLocked)
            return;


        ClearGroupMoveOrder();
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


        ResumeAgentMovement();

        agent.SetDestination(
            destination);
    }


    public virtual void StopMoving()
    {
        if (agent == null ||
            !agent.enabled)
            return;


        if (!agent.isOnNavMesh)
            return;

        agent.isStopped = true;
        agent.velocity = Vector3.zero;
        agent.updatePosition = false;
        stationaryPositionLocked = true;
        agent.nextPosition = transform.position;
    }

    private void ResumeAgentMovement()
    {
        if (agent == null || !agent.enabled || !agent.isOnNavMesh)
            return;

        if (stationaryPositionLocked)
        {
            // Synchronize before reconnecting so resuming cannot snap to a crowd offset.
            agent.nextPosition = transform.position;
            stationaryPositionLocked = false;
            agent.updatePosition = true;
        }
        agent.isStopped = false;
    }


    private bool IsPursuingCombatTarget =>
        (CurrentState == UnitState.Moving || CurrentState == UnitState.Attacking) &&
        HasTarget();

    private void ConfigureNavigationForDestination()
    {
        if (agent == null)
            return;

        bool combatTarget = IsPursuingCombatTarget;
        agent.autoBraking = false;
        agent.stoppingDistance = combatTarget ? CombatRange * 0.8f : 0f;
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
        if (recordedGroupArrival)
            ClearGroupMoveOrder();
        knockbackMovementLocked = true;


        if (agent == null)
            return;


        if (agent.enabled)
        {
            // Stop the agent before removing it from the NavMesh.
            if (agent.isOnNavMesh)
            {
                agent.isStopped = true;
                agent.ResetPath();
                agent.velocity = Vector3.zero;
            }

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
                NavMesh.AllAreas) && CanEnterNavigationPosition(hit.position))
            {
                agent.Warp(
                    hit.position);
            }
        }


        agent.speed =
            EffectiveMovementSpeed;

        agent.angularSpeed =
            turnRate;

        agent.acceleration =
            InstantMovementAcceleration;

        ConfigureNavigationForDestination();

        agent.updateRotation = true;

        ResumeAgentMovement();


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

        // Coroutines execute their first step immediately, before the next Update.
        if (!knockbackMovementLocked)
            BeginKnockbackMovementLock();


        float speed =
            distance / duration;


        float movement =
            speed *
            Time.deltaTime;


        // During knockback we deliberately bypass NavMeshAgent.
        //
        // This prevents navigation, pathfinding and obstacle
        // avoidance from fighting the forced displacement.

        Vector3 destination = transform.position + direction * movement;
        if (!CanEnterNavigationPosition(destination))
            return;

        if (Faction == Faction.Enemy && agent != null)
        {
            var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            if (NavMesh.SamplePosition(destination, out NavMeshHit hit, 2f, filter) &&
                !CanEnterNavigationPosition(hit.position))
                return;
        }

        transform.position = destination;
    }


    // ============================================================
    // MOVEMENT BUFFER
    // ============================================================

    protected override float GetMovementOuterBuffer()
    {
        return attackOuterBuffer;
    }
}

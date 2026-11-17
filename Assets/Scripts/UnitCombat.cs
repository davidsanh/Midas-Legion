using UnityEngine;

public abstract class UnitCombat : UnitMovement
{
    // ============================================================
    // DAMAGE
    // ============================================================

    [Header("Damage")]

    [Tooltip("Minimum damage this unit can deal.")]
    public int attackMin = 1;

    [Tooltip("Maximum damage this unit can deal.")]
    public int attackMax = 1;

    public int attack => attackMin;

    private OffensiveAttachment[] combatAttachments;

    protected override void Awake()
    {
        base.Awake();

        combatAttachments =
            GetComponentsInChildren<OffensiveAttachment>(true);
    }

    public int GetAttackDamage()
    {
        int damage = Random.Range(
            attackMin,
            attackMax + 1);
        return Mathf.Max(0, Mathf.RoundToInt(damage * (Statuses != null ? Statuses.DamageMultiplier : 1f)));
    }


    // ============================================================
    // DEFENSE
    // ============================================================

    [Header("Defense")]

    [Range(0, 100)]
    public float defense;


    // ============================================================
    // ATTACK SPEED
    // ============================================================

    [Header("Attack")]

    [Tooltip("Attacks per second.")]
    public float attackSpeed;


    protected override bool IsPerformingAttack =>
    isPerformingAttack;

    // ============================================================
    // RANGE
    // ============================================================

    public float attackRange;

    protected override float CombatRange =>
        attackRange;

    public float acquisitionRange;


    // ============================================================
    // ATTACK CONE
    // ============================================================

    [Tooltip(
        "Maximum angle of the attack cone. " +
        "90 degrees means 45 degrees to either side."
    )]
    [Range(1f, 180f)]
    public float attackConeAngle = 90f;


    // ============================================================
    // ATTACK STATE
    // ============================================================

    protected bool isPerformingAttack;

    [SerializeField]
    protected float attackCooldown;


    // ============================================================
    // COMBAT ACCESS
    // ============================================================

    protected override float GetAcquisitionRange()
    {
        return acquisitionRange;
    }


    protected override float GetAttackRange()
    {
        return attackRange;
    }


    protected override float GetDefense()
    {
        return defense;
    }


    protected override bool IsAttackInProgress()
    {
        return isPerformingAttack;
    }


    protected override float GetAttackCooldownValue()
    {
        return attackCooldown;
    }


    protected override void SetAttackCooldownValue(
        float value)
    {
        attackCooldown = value;
    }

    public override void FinishAttack()
    {
        if (isBeingKnockedBack)
            return;

        if (!isPerformingAttack)
            return;

        isPerformingAttack = false;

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

        if (distance <= attackRange)
        {
            SetState(
                UnitState.Attacking);

            return;
        }

        SetState(
            UnitState.Moving);
    }

    // ============================================================
    // AI COMBAT TICK
    // ============================================================

    public override void TickAI()
    {
        if (isBeingKnockedBack)
            return;


        if (attackCooldown > 0f)
        {
            attackCooldown -=
                Time.deltaTime;

            if (attackCooldown < 0f)
                attackCooldown = 0f;
        }


        base.TickAI();
    }


    // ============================================================
    // CAN ATTACK
    // ============================================================

    protected override bool CanAttack()
    {
        if (isBeingKnockedBack)
            return false;

        return attackCooldown <= 0f;
    }


    // ============================================================
    // ATTACK COOLDOWN
    // ============================================================

    protected virtual float GetAttackCooldown()
    {
        return Mathf.Max(
            0f,
            attackSpeed);
    }


    // ============================================================
    // ATTACK CONE
    // ============================================================

    protected override bool IsTargetInsideAttackCone()
    {
        if (currentTarget == null)
            return false;


        Vector3 direction =
            currentTarget.transform.position -
            transform.position;

        direction.y = 0f;


        if (direction.sqrMagnitude <=
            0.001f)
            return true;


        direction.Normalize();


        float angle =
            Vector3.Angle(
                transform.forward,
                direction);


        return angle <=
               attackConeAngle * 0.5f;
    }


    // ============================================================
    // BEGIN ATTACK
    // ============================================================

    protected override void BeginAttack()
    {
        if (isBeingKnockedBack)
            return;

        if (!HasTarget())
            return;


        float distance =
            Vector3.Distance(
                transform.position,
                currentTarget.transform.position);


        if (distance > attackRange)
            return;


        if (!IsTargetInsideAttackCone())
            return;


        if (!CanAttack())
            return;


        attackCooldown =
            GetAttackCooldown();

        isPerformingAttack = true;

        PerformAttack();
    }


    // ============================================================
    // PERFORM ATTACK
    // ============================================================

    protected virtual void PerformAttack()
    {
        if (isBeingKnockedBack)
            return;

        if (currentTarget == null)
            return;

        Attack();
    }


    // ============================================================
    // ATTACK
    // ============================================================

    protected virtual void Attack()
    {
        if (isBeingKnockedBack)
            return;

        if (currentTarget == null)
            return;
    }


    protected virtual void ResetAttackAnimationVisuals()
    {
    }

    protected virtual void DisableAllDamageAttachments()
    {
        if (combatAttachments == null)
            return;

        foreach (OffensiveAttachment attachment in combatAttachments)
        {
            if (attachment == null)
                continue;

            attachment.DisableDamage();
        }
    }

    public override void ResetAttackAnimation()
    {
        // Cancelling an animation must not refund the attack's cooldown.
        isPerformingAttack = false;

        DisableAllDamageAttachments();

        ResetAttackAnimationVisuals();
    }

    protected override void CancelAttackAnimation()
    {
        isPerformingAttack = false;

        DisableAllDamageAttachments();

        ResetAttackAnimationVisuals();
    }

    // ============================================================
    // FINISH ATTACK
    // ============================================================
}

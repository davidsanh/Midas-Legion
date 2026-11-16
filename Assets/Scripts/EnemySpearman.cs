using Unity.VisualScripting;
using UnityEngine;

public enum EnemyFearLevel
{
    Normal,
    Worried,
    Scared
}

public class EnemySpearman : UnitCombat
{
    // ============================================================
    // ANIMATION
    // ============================================================

    [Header("Animation")]

    [SerializeField]
    private Animator animator;


    [SerializeField]
    private RuntimeAnimatorController[] animatorVariants;


    private int animatorIndex;

    [SerializeField]
    private SpearmanAnimations spearmanAnimations;

    [Tooltip(
        "How quickly the animation speed follows the actual " +
        "movement speed."
    )]
    [SerializeField]
    private float animationSpeedSmoothTime = 0.08f;


    private float animationSpeedVelocity;

    private ShieldAttachment shieldAttachment;


    // ============================================================
    // KNOCKBACK VISUALS
    // ============================================================

    [Header("Knockback")]

    [Tooltip(
        "Particle effect emitted while this unit is being knocked back."
    )]
    [SerializeField]
    private ParticleSystem knockbackParticles;





    // ============================================================
    // ENEMY PERSONALITY
    // ============================================================

    [Header("Enemy Personality")]

    [SerializeField]
    private EnemyFearLevel fearLevel;


    // ============================================================
    // UNIT TYPE
    // ============================================================

    public override UnitType GetUnitType()
    {
        return UnitType.EnemyGuard;
    }

    protected override void OnHit(CombatHit hit, int finalDamage)
    {
        base.OnHit(hit, finalDamage);
        BloodVFXManager.Emit(hit, finalDamage);
    }

    [System.Obsolete("Use ReceiveHit(CombatHit) for combat damage.")]
    public override void TakeDamage(int damage)
    {
        if (CurrentState == UnitState.Dead) return;
        int previousHealth = currentHealth;
        Vector3 point = transform.position + Vector3.up * Mathf.Max(0.5f, healthBarHeight * 0.5f);
        Vector3 direction = -transform.forward;
        base.TakeDamage(damage);
        if (currentHealth < previousHealth)
            BloodVFXManager.Emit(new CombatHit { Target = this, HitPoint = point, HitDirection = direction, HitNormal = direction }, previousHealth - currentHealth);
    }


    // ============================================================
    // AWAKE
    // ============================================================

    protected override void Awake()
    {
        base.Awake();
        BloodVFXManager.Prewarm(this);


        if (animator == null)
        {
            animator =
                GetComponentInChildren<Animator>();
        }


        // --------------------------------------------------------
        // Shield
        // --------------------------------------------------------

        shieldAttachment =
            GetComponentInChildren<ShieldAttachment>();


        AssignRandomAnimator();


        OnStateChanged +=
            HandleAnimation;




        OnKnockbackChanged +=
            HandleKnockbackChanged;


        if (shieldAttachment != null)
        {
            shieldAttachment.ShieldDestroyed +=
                HandleShieldDestroyed;
        }


        int roll =
            Random.Range(
                0,
                3);


        fearLevel =
            (EnemyFearLevel)roll;
    }


    // ============================================================
    // START
    // ============================================================

    protected override void Start()
    {
        base.Start();

        OnStateChanged +=
            HandleStateChanged;
    }


    // ============================================================
    // DESTROY
    // ============================================================

    protected override void OnDestroy()
    {
        OnStateChanged -=
            HandleAnimation;




        OnKnockbackChanged -=
            HandleKnockbackChanged;


        OnStateChanged -=
            HandleStateChanged;


        if (shieldAttachment != null)
        {
            shieldAttachment.ShieldDestroyed -=
                HandleShieldDestroyed;
        }


        base.OnDestroy();
    }


    // ============================================================
    // UPDATE
    // ============================================================

    protected override void Update()
    {
        base.Update();

        UpdateAnimationSpeed();
    }


    // ============================================================
    // SHIELD DESTROYED
    // ============================================================

    private void HandleShieldDestroyed()
    {
        if (animator != null)
        {
            animator.SetInteger(
                "WeaponType",
                1);
        }

        if (spearmanAnimations != null)
        {
            spearmanAnimations.SetTwoHanded();
        }
    }


    // ============================================================
    // ANIMATION SPEED
    // ============================================================

    private void UpdateAnimationSpeed()
    {
        if (animator == null)
            return;


        float targetSpeed = 0f;
        float actualSpeed = CurrentMovementSpeed;


        if (CurrentState != UnitState.Dead &&
            CurrentState != UnitState.Pregame &&
            CurrentState != UnitState.Awakening &&
            !IsBeingKnockedBack)
        {
            if (actualSpeed > 0.05f && movementSpeed > 0f)
            {
                targetSpeed =
                    Mathf.Lerp(
                        0f,
                        2f,
                        actualSpeed / movementSpeed);
            }
        }


        // Stop immediately instead of leaving a residual walk blend.
        if (targetSpeed <= 0f)
        {
            animationSpeedVelocity = 0f;
            animator.SetFloat("Speed", 0f);
            return;
        }

        float smoothedSpeed =
            Mathf.SmoothDamp(
                animator.GetFloat("Speed"),
                targetSpeed,
                ref animationSpeedVelocity,
                animationSpeedSmoothTime);


        animator.SetFloat(
            "Speed",
            smoothedSpeed);
    }


    // ============================================================
    // ANIMATOR
    // ============================================================

    private void AssignRandomAnimator()
    {
        if (animator == null)
            return;


        if (animatorVariants == null ||
            animatorVariants.Length == 0)
            return;


        animatorIndex =
            Random.Range(
                0,
                animatorVariants.Length);


        animator.runtimeAnimatorController =
            animatorVariants[animatorIndex];
    }


    // ============================================================
    // STATE ANIMATION
    // ============================================================

    private void HandleAnimation(
        UnitState state)
    {
        if (animator == null)
            return;


        switch (state)
        {
            case UnitState.HoldPosition:
            case UnitState.Idle:

                animator.SetFloat(
                    "Speed",
                    0f);

                animator.SetFloat(
                    "StrafeDirection",
                    0f);

                break;


            case UnitState.Awakening:

                animator.SetFloat(
                    "Speed",
                    0f);

                animator.SetFloat(
                    "StrafeDirection",
                    0f);

                break;


            case UnitState.Moving:
            case UnitState.MovingToObjective:

                animator.SetFloat(
                    "StrafeDirection",
                    0f);

                break;


            case UnitState.Attacking:

                // Remain stationary between attacks.

                break;


            case UnitState.Dead:

                animator.SetFloat(
                    "Speed",
                    0f);

                animator.SetFloat(
                    "StrafeDirection",
                    0f);

                animator.SetTrigger(
                    "Death");

                break;
        }
    }


    // ============================================================
    // KNOCKBACK ANIMATION + PARTICLES
    // ============================================================

    private void HandleKnockbackChanged(
        bool isKnockedBack)
    {
        if (isKnockedBack)
        {
            animator.enabled = false;

            knockbackParticles.Play();
        }
        else
        {
            animator.enabled = true;

            knockbackParticles.Stop(
                false,
                ParticleSystemStopBehavior.StopEmitting);
        }
    }


    // ============================================================
    // ATTACK
    // ============================================================

    private void PlayRandomAttack()
    {
        animator.SetFloat(
            "Speed",
            0f);


        animator.SetFloat(
            "StrafeDirection",
            0f);


        animator.SetFloat(
            "AttackIndex",
            0);


        animator.SetTrigger(
            "Attack");
    }


    // ============================================================
    // BATTLE
    // ============================================================

    private void HandleStateChanged(
        UnitState state)
    {
        if (state == UnitState.Awakening)
        {
            BeginBattle();
        }
    }


    private void BeginBattle()
    {
        ReactToBattleStart();
    }


    private void ReactToBattleStart()
    {
        switch (fearLevel)
        {
            case EnemyFearLevel.Normal:

                NormalReaction();

                break;


            case EnemyFearLevel.Worried:

                WorriedReaction();

                break;


            case EnemyFearLevel.Scared:

                ScaredReaction();

                break;
        }
    }


    private void FinishAwakening()
    {
        SetState(
            UnitState.Idle);
    }


    private void NormalReaction()
    {
        FinishAwakening();
    }


    private void WorriedReaction()
    {
        FinishAwakening();
    }


    private void ScaredReaction()
    {
        FinishAwakening();
    }


    // ============================================================
    // ATTACK
    // ============================================================

    protected override void Attack()
    {
        base.Attack();

        PlayRandomAttack();
    }


    // ============================================================
    // DEATH
    // ============================================================

    protected override void Die()
    {
        base.Die();

        // Enemy death behavior.
    }
}

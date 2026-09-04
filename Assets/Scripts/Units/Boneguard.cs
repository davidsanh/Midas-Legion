using UnityEngine;

public class Boneguard : UnitCombat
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


    [Tooltip(
        "How quickly the Animator Speed parameter blends between "
        + "Idle, Walk, and Run."
    )]
    [SerializeField]
    private float animationSpeedSmoothTime = 0.15f;

    private float animationSpeedVelocity;


    // ============================================================
    // WEAPON ANIMATION
    // ============================================================

    private const int WeaponTypeSpearShield = 0;
    private const int WeaponTypeSpearOnly = 1;


    private const int AttackSpearShield = 0;
    private const int AttackTwoHandedSpear = 1;


    private ShieldAttachment shieldAttachment;


    // ============================================================
    // PROCEDURAL ANIMATION
    // ============================================================

    [Header("Procedural Animation")]

    [Tooltip(
        "Procedural animation that breaks individual bones free "
        + "while the Animator continues running."
    )]
    [SerializeField]
    private ProceduralSkeletonAwakening proceduralAnimation;


    // ============================================================
    // KNOCKBACK VISUALS
    // ============================================================

    [Header("Knockback")]

    [Tooltip(
        "Particle effect emitted while this unit is being knocked back."
    )]
    [SerializeField]
    private ParticleSystem knockbackParticles;


    [Tooltip(
        "Animator parameter used for the knockback animation."
    )]
    [SerializeField]
    private string knockbackAnimatorParameter =
        "Knockback";


    // ============================================================
    // UNIT TYPE
    // ============================================================

    public override UnitType GetUnitType()
    {
        return UnitType.Boneguard;
    }


    // ============================================================
    // AWAKE
    // ============================================================

    protected override void Awake()
    {
        base.Awake();


        // --------------------------------------------------------
        // Animator
        // --------------------------------------------------------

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


        // --------------------------------------------------------
        // Procedural animation
        // --------------------------------------------------------

        if (proceduralAnimation == null)
        {
            proceduralAnimation =
                GetComponentInChildren<
                    ProceduralSkeletonAwakening>();
        }


        // --------------------------------------------------------
        // Random animator controller
        // --------------------------------------------------------

        AssignRandomAnimator();


        // --------------------------------------------------------
        // PRE-GAME
        // --------------------------------------------------------

        if (animator != null)
        {
            animator.speed = 0f;
        }


        // --------------------------------------------------------
        // Events
        // --------------------------------------------------------

        OnStateChanged +=
            HandleAnimation;


        OnStrafeChanged +=
            HandleStrafeChanged;


        OnKnockbackChanged +=
            HandleKnockbackChanged;


        if (shieldAttachment != null)
        {
            shieldAttachment.ShieldDestroyed +=
                HandleShieldDestroyed;
        }
    }


    // ============================================================
    // DESTROY
    // ============================================================

    protected override void OnDestroy()
    {
        OnStateChanged -=
            HandleAnimation;


        OnStrafeChanged -=
            HandleStrafeChanged;


        OnKnockbackChanged -=
            HandleKnockbackChanged;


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
    // MOVEMENT ENABLED
    // ============================================================

    protected override void OnMovementEnabled()
    {
        base.OnMovementEnabled();


        // --------------------------------------------------------
        // ENABLE ANIMATOR
        // --------------------------------------------------------

        if (animator != null)
        {
            animator.speed = 1f;

            animator.SetFloat(
                "Speed",
                0f);


            // ----------------------------------------------------
            // Boneguard starts with shield.
            // ----------------------------------------------------

            animator.SetInteger(
                "WeaponType",
                WeaponTypeSpearShield);
        }


        // --------------------------------------------------------
        // START PROCEDURAL ANIMATION
        // --------------------------------------------------------

        if (proceduralAnimation != null)
        {
            proceduralAnimation.Begin();
        }
    }


    // ============================================================
    // SHIELD DESTROYED
    // ============================================================

    private void HandleShieldDestroyed()
    {
        if (animator == null)
            return;


        animator.SetInteger(
            "WeaponType",
            WeaponTypeSpearOnly);
    }


    // ============================================================
    // ANIMATION SPEED
    // ============================================================

    private void UpdateAnimationSpeed()
    {
        if (animator == null)
            return;


        float targetSpeed = 0f;


        if (CurrentState != UnitState.Dead &&
            CurrentState != UnitState.Pregame &&
            CurrentState != UnitState.Awakening &&
            !IsBeingKnockedBack)
        {
            if (CurrentMovementSpeed > 0.001f)
            {
                targetSpeed =
                    Mathf.Lerp(
                        0f,
                        2f,
                        CurrentMovementSpeed / movementSpeed);
            }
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
    // RANDOM ANIMATOR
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
            animatorVariants[
                animatorIndex];
    }


    // ============================================================
    // STATE ANIMATION
    // ============================================================

    private void HandleAnimation(
        UnitState state)
    {
        if (animator == null)
            return;


        if (!animator.enabled)
            return;


        switch (state)
        {
            case UnitState.Idle:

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

                // Do not reset StrafeDirection here.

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
    // STRAFE ANIMATION
    // ============================================================

    private void HandleStrafeChanged(
        StrafeDirection direction)
    {
        if (animator == null ||
            !animator.enabled)
            return;


        float animationDirection = 0f;


        switch (direction)
        {
            case StrafeDirection.Left:

                animationDirection = 1f;

                break;


            case StrafeDirection.Right:

                animationDirection = 2f;

                break;


            case StrafeDirection.None:

                animationDirection = 0f;

                break;
        }


        animator.SetFloat(
            "StrafeDirection",
            animationDirection);
    }


    // ============================================================
    // KNOCKBACK
    // ============================================================

    private void HandleKnockbackChanged(
        bool isKnockedBack)
    {
        if (animator != null &&
            animator.enabled)
        {
            animator.SetBool(
                knockbackAnimatorParameter,
                isKnockedBack);
        }


        if (knockbackParticles == null)
        {
            Debug.LogWarning(
                name +
                ": Knockback particles are not assigned.",
                this
            );

            return;
        }


        if (isKnockedBack)
        {
            knockbackParticles.Play();
        }
        else
        {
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
        if (animator == null ||
            !animator.enabled)
            return;


        int attackIndex;


        // --------------------------------------------------------
        // Shield exists
        //
        // Randomly choose between:
        //
        // 0 = Spear + Shield
        // 1 = Two-Handed Spear
        // --------------------------------------------------------

        if (shieldAttachment != null &&
            !shieldAttachment.IsDestroyed)
        {
            attackIndex =
                Random.Range(
                    AttackSpearShield,
                    AttackTwoHandedSpear + 1);
        }
        else
        {
            attackIndex =
                AttackTwoHandedSpear;
        }


        // --------------------------------------------------------
        // If shield has been destroyed, only allow the
        // two-handed spear attack.
        // --------------------------------------------------------

        animator.SetFloat(
            "Speed",
            0f);


        animator.SetFloat(
            "AttackIndex",
            attackIndex);


        animator.SetTrigger(
            "Attack");
    }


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
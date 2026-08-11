using UnityEngine;

public class Boneguard : SkeletonControls
{
    [Header("Animation")]
    [SerializeField] private Animator animator;

    [SerializeField] private RuntimeAnimatorController[] animatorVariants;


    private int animatorIndex;



    public override UnitType GetUnitType()
    {
        return UnitType.Boneguard;
    }



    protected override void Awake()
    {
        base.Awake();


        if (animator == null)
            animator = GetComponentInChildren<Animator>();


        AssignRandomAnimator();


        OnStateChanged += HandleAnimation;
    }




    private void AssignRandomAnimator()
    {
        if (animatorVariants.Length == 0)
            return;


        animatorIndex =
            Random.Range(
                0,
                animatorVariants.Length);


        animator.runtimeAnimatorController =
            animatorVariants[animatorIndex];
    }





    private void HandleAnimation(UnitState state)
    {
        switch (state)
        {
            case UnitState.Pregame:

                animator.Play("Pregame");

                break;



            case UnitState.Awakening:

                animator.SetTrigger("Awaken");

                break;



            case UnitState.Idle:

                animator.SetFloat(
                    "Speed",
                    0);

                break;



            case UnitState.Moving:
            case UnitState.MovingToObjective:

                animator.SetFloat(
                    "Speed",
                    1);

                break;



            case UnitState.Attacking:

                PlayRandomAttack();

                break;



            case UnitState.Dead:

                animator.SetTrigger("Death");

                break;
        }
    }





    private void PlayRandomAttack()
    {
        int attackIndex =
            Random.Range(
                0,
                2);


        animator.SetInteger(
            "AttackIndex",
            attackIndex);


        animator.SetTrigger(
            "Attack");
    }
}
using UnityEngine;


public enum EnemyFearLevel
{
    Normal,
    Worried,
    Scared
}



public class ScythianSpearman : Unit
{
    [Header("Enemy Personality")]
    [SerializeField]
    private EnemyFearLevel fearLevel;


    [Header("Fear Settings")]
    [SerializeField]
    private bool randomizeFear = true;



    protected override void Awake()
    {
        base.Awake();


        if (randomizeFear)
            RollFearLevel();
    }



    protected override void Start()
    {
        base.Start();

        OnStateChanged += HandleStateChanged;
    }



    protected override void OnDestroy()
    {
        OnStateChanged -= HandleStateChanged;

        base.OnDestroy();
    }




    private void HandleStateChanged(UnitState state)
    {
        if (state == UnitState.Awakening)
        {
            BeginBattle();
        }
    }



    private void RollFearLevel()
    {
        int roll = Random.Range(0, 3);

        fearLevel = (EnemyFearLevel)roll;
    }



    public override UnitType GetUnitType()
    {
        return UnitType.EnemyGuard;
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
        SetState(UnitState.Idle);
    }



    private void NormalReaction()
    {
        // Animator.Play("NormalAwakening");

        FinishAwakening();
    }



    private void WorriedReaction()
    {
        // Animator.Play("WorriedAwakening");

        FinishAwakening();
    }



    private void ScaredReaction()
    {
        // Animator.Play("ScaredAwakening");

        FinishAwakening();
    }



    protected override void Attack()
    {
        base.Attack();

        // Future:
        // Spear thrust animation
        // VFX
        // Sound
    }



    protected override void Die()
    {
        base.Die();

        // Enemy death behavior
    }
}
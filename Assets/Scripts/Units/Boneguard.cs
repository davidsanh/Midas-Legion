using UnityEngine;

public class Boneguard : Skeleton
{
    protected override void Awake()
    {
        maximumHealth = 15;
        currentHealth = 15;

        attack = 3;
        defense = 15;

        movementSpeed = 5f;
        attackSpeed = 2f;

        base.Awake();
    }

    public override UnitType GetUnitType()
    {
        return UnitType.Boneguard;
    }

    public override void OnSelected()
    {
        base.OnSelected();
    }

    public override void OnDeselected()
    {
        base.OnDeselected();
    }

    protected override void UpdateIdle()
    {
        base.UpdateIdle();

        // Future idle AI
    }

    protected override void UpdateAttacking()
    {
        base.UpdateAttacking();

        // Future Boneguard attack behavior
    }
}
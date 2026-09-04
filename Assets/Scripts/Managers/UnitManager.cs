using System.Collections.Generic;
using UnityEngine;

public class UnitManager : MonoBehaviour
{
    public static UnitManager Instance { get; private set; }

    [Header("Performance")]
    [SerializeField] private int unitsPerFrame = 20;

    private readonly List<UnitBehavior> allUnits = new();

    public IReadOnlyList<UnitBehavior> AllUnits => allUnits;

    private int currentIndex;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void Update()
    {
        if (allUnits.Count == 0)
            return;

        int updates = Mathf.Min(unitsPerFrame, allUnits.Count);

        for (int i = 0; i < updates; i++)
        {
            if (currentIndex >= allUnits.Count)
                currentIndex = 0;

            UnitBehavior unit = allUnits[currentIndex];

            if (unit != null)
            {
                unit.TickAI();
            }

            currentIndex++;
        }
    }

    public void RegisterUnit(UnitBehavior unit)
    {
        if (unit == null)
            return;

        if (!allUnits.Contains(unit))
            allUnits.Add(unit);
    }

    public void UnregisterUnit(UnitBehavior unit)
    {
        allUnits.Remove(unit);
    }

    public void SetPreparationMode(bool enabled)
    {
        foreach (UnitBehavior unit in allUnits)
        {
            if (unit is UnitMovement skeleton)
                skeleton.SetPreparationMode(enabled);
        }
    }

    public UnitBehavior GetClosestUnit(Vector3 position)
    {
        UnitBehavior closest = null;
        float closestDistance = Mathf.Infinity;

        foreach (UnitBehavior unit in allUnits)
        {
            if (unit == null)
                continue;

            if (unit.CurrentState == UnitState.Dead)
                continue;

            float distance = Vector3.Distance(position, unit.transform.position);

            if (distance < closestDistance)
            {
                closestDistance = distance;
                closest = unit;
            }
        }

        return closest;
    }

    public UnitBehavior GetClosestUnitInRange(Vector3 position, float range)
    {
        UnitBehavior closest = null;
        float closestDistance = range;

        foreach (UnitBehavior unit in allUnits)
        {
            if (unit == null)
                continue;

            if (unit.CurrentState == UnitState.Dead)
                continue;

            float distance = Vector3.Distance(position, unit.transform.position);

            if (distance <= closestDistance)
            {
                closestDistance = distance;
                closest = unit;
            }
        }

        return closest;
    }
}
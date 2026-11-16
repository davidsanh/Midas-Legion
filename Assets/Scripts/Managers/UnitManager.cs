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
    private const float SpatialCellSize = 8f;
    private readonly Dictionary<Vector2Int, List<UnitBehavior>> spatialCells = new();
    private readonly Stack<List<UnitBehavior>> spareCells = new();
    private int spatialFrame = -1;
    [SerializeField, Min(30)] private int maximumFrameRate = 120;

    public void GetUnitsInRange(Vector3 position, float range, List<UnitBehavior> results)
    {
        results.Clear();
        if (spatialFrame != Time.frameCount)
        {
            foreach (var cell in spatialCells.Values) { cell.Clear(); spareCells.Push(cell); }
            spatialCells.Clear();
            foreach (UnitBehavior unit in allUnits)
            {
                if (unit == null || !unit.isActiveAndEnabled) continue;
                Vector3 point = unit.transform.position;
                Vector2Int key = new(Mathf.FloorToInt(point.x / SpatialCellSize),
                    Mathf.FloorToInt(point.z / SpatialCellSize));
                if (!spatialCells.TryGetValue(key, out var cell))
                {
                    cell = spareCells.Count > 0 ? spareCells.Pop() : new List<UnitBehavior>();
                    spatialCells.Add(key, cell);
                }
                cell.Add(unit);
            }
            spatialFrame = Time.frameCount;
        }
        int minX = Mathf.FloorToInt((position.x - range) / SpatialCellSize);
        int maxX = Mathf.FloorToInt((position.x + range) / SpatialCellSize);
        int minZ = Mathf.FloorToInt((position.z - range) / SpatialCellSize);
        int maxZ = Mathf.FloorToInt((position.z + range) / SpatialCellSize);
        if ((long)(maxX - minX + 1) * (maxZ - minZ + 1) > Mathf.Max(64, allUnits.Count * 4))
        {
            results.AddRange(allUnits);
            return;
        }
        // Expand by one cell to accommodate units crossing cell boundaries this frame.
        for (int x = minX - 1; x <= maxX + 1; x++)
            for (int z = minZ - 1; z <= maxZ + 1; z++)
                if (spatialCells.TryGetValue(new Vector2Int(x, z), out var cell))
                    results.AddRange(cell);
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        if (!PlayerPrefs.HasKey(GameSettings.PreferenceKey) && QualitySettings.vSyncCount == 0)
            Application.targetFrameRate = maximumFrameRate;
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
        {
            allUnits.Add(unit);
            spatialFrame = -1;
        }
    }

    public void UnregisterUnit(UnitBehavior unit)
    {
        allUnits.Remove(unit);
        spatialFrame = -1;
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

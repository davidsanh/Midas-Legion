using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>Timed stat modifiers. Reapplying an ID refreshes it rather than stacking it.</summary>
public sealed class UnitStatusController : MonoBehaviour
{
    public const string VoidEmpowerment = "void-empowerment";

    public readonly struct ActiveStatus
    {
        public readonly string Id;
        public readonly float ExpiresAt, SpeedMultiplier, DamageMultiplier;
        public float RemainingSeconds => Mathf.Max(0f, ExpiresAt - Time.time);

        public ActiveStatus(string id, float expiresAt, float speedMultiplier, float damageMultiplier)
        {
            Id = id; ExpiresAt = expiresAt;
            SpeedMultiplier = speedMultiplier; DamageMultiplier = damageMultiplier;
        }
    }

    [Header("Skeleton Void Empowerment")]
    [Tooltip("World Y below which skeletons receive Void Empowerment.")]
    [SerializeField] private float voidBuffHeight = -1f;
    [SerializeField, Min(0.01f)] private float voidDuration = 4f;
    [SerializeField, Min(0f)] private float voidSpeedMultiplier = 1.25f;
    [SerializeField, Min(0f)] private float voidDamageMultiplier = 1.25f;
    [Tooltip("Keep the buff active in fog, with its full duration remaining when leaving.")]
    [SerializeField] private bool refreshWhileInFog = true;

    private readonly List<ActiveStatus> active = new();
    private IReadOnlyList<ActiveStatus> readOnlyStatuses;
    public IReadOnlyList<ActiveStatus> ActiveStatuses => readOnlyStatuses ??= active.AsReadOnly();
    public event Action Changed;
    public float SpeedMultiplier { get; private set; } = 1f;
    public float DamageMultiplier { get; private set; } = 1f;
    private UnitBehavior unit;
    private NavMeshAgent agent;
    private bool wasInFog;

    private void Awake()
    {
        unit = GetComponent<UnitBehavior>();
        agent = GetComponent<NavMeshAgent>();
    }

    public void Apply(string id, float duration, float speedMultiplier = 1f, float damageMultiplier = 1f)
    {
        if (string.IsNullOrEmpty(id) || !float.IsFinite(duration) || duration <= 0f ||
            !float.IsFinite(speedMultiplier) || !float.IsFinite(damageMultiplier)) return;
        if (unit == null || unit.IsPlacementGhost || unit.CurrentState == UnitState.Dead) return;
        var status = new ActiveStatus(id, Time.time + duration,
            Mathf.Max(0f, speedMultiplier), Mathf.Max(0f, damageMultiplier));
        int index = active.FindIndex(s => s.Id == id);
        if (index >= 0)
        {
            bool sameModifiers = active[index].SpeedMultiplier == status.SpeedMultiplier &&
                active[index].DamageMultiplier == status.DamageMultiplier;
            active[index] = status;
            if (sameModifiers) return;
        }
        else active.Add(status);
        Recalculate();
    }

    public bool Has(string id) => active.Exists(s => s.Id == id && s.ExpiresAt > Time.time);

    public void Remove(string id)
    {
        if (active.RemoveAll(s => s.Id == id) > 0) Recalculate();
    }

    public void Clear()
    {
        if (active.Count == 0) return;
        active.Clear();
        Recalculate();
    }

    private void Update()
    {
        if (unit == null || !unit.isActiveAndEnabled || unit.IsPlacementGhost || unit.CurrentState == UnitState.Dead)
        {
            Clear();
            wasInFog = false;
            return;
        }

        bool battleActive = GameStateManager.Instance != null &&
            GameStateManager.Instance.CurrentState == GameState.Battle;
        if (!battleActive)
        {
            // Preparation movement must not grant a buff or carry its timer into battle.
            Remove(VoidEmpowerment);
            wasInFog = false;
        }

        bool inFog = battleActive && unit is Boneguard && unit.transform.position.y < voidBuffHeight;
        if (inFog && (!wasInFog || refreshWhileInFog))
            Apply(VoidEmpowerment, voidDuration, voidSpeedMultiplier, voidDamageMultiplier);
        wasInFog = inFog;
        if (active.RemoveAll(s => s.ExpiresAt <= Time.time) > 0) Recalculate();
    }

    private void Recalculate()
    {
        SpeedMultiplier = DamageMultiplier = 1f;
        foreach (var status in active)
        {
            SpeedMultiplier *= status.SpeedMultiplier;
            DamageMultiplier *= status.DamageMultiplier;
        }
        if (agent != null && agent.enabled && unit != null)
            agent.speed = unit.EffectiveMovementSpeed;
        Changed?.Invoke();
    }

    private void OnDisable() { Clear(); wasInFog = false; }
}

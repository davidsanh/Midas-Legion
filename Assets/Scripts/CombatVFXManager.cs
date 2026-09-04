using UnityEngine;
using System.Collections;
using System.Collections.Generic;


// ============================================================
// COMBAT VFX MANAGER
// ============================================================

public class CombatVFXManager : MonoBehaviour
{
    // ============================================================
    // SINGLETON
    // ============================================================

    public static CombatVFXManager Instance { get; private set; }


    // ============================================================
    // VFX RULE
    // ============================================================

    [System.Serializable]
    private class VFXRule
    {
        [Header("Hit")]

        [Tooltip(
            "Identity of the thing doing the hitting.\n\n" +
            "Example: assyrianSpear"
        )]
        public string attackerIdentity;


        [Tooltip(
            "Identity of the thing being hit.\n\n" +
            "Example: assyrianShield"
        )]
        public string targetIdentity;


        [Header("VFX")]

        [Tooltip(
            "Particle effect prefab to spawn."
        )]
        public GameObject vfxPrefab;


        [Tooltip(
            "Position offset from the collision point."
        )]
        public Vector3 positionOffset;


        [Tooltip(
            "Rotate the VFX so its forward direction points " +
            "along the collision normal."
        )]
        public bool alignToHitNormal = true;


        [Tooltip(
            "Additional rotation applied after normal alignment."
        )]
        public Vector3 rotationOffset;


        [Tooltip(
            "Parent the VFX to the target attachment."
        )]
        public bool parentToTarget = false;
    }


    // ============================================================
    // VFX SETTINGS
    // ============================================================

    [Header("VFX Rules")]

    [SerializeField]
    private List<VFXRule> vfxRules =
        new List<VFXRule>();


    // ============================================================
    // DEBUG
    // ============================================================

    [Header("Debug")]

    [Tooltip(
        "Prints information whenever a VFX is spawned."
    )]
    [SerializeField]
    private bool debugVFX = true;


    [Tooltip(
        "Prints a warning when no VFX rule matches a hit."
    )]
    [SerializeField]
    private bool debugMissingRules = true;


    // ============================================================
    // POOL SETTINGS
    // ============================================================

    [Header("Pooling")]

    [Tooltip(
        "How many instances of each VFX are created when " +
        "the game starts."
    )]
    [Min(0)]
    [SerializeField]
    private int initialPoolSize = 2;


    [Tooltip(
        "Maximum number of simultaneous instances of each VFX."
    )]
    [Min(1)]
    [SerializeField]
    private int maxPoolSize = 20;


    // ============================================================
    // POOL
    // ============================================================

    private class VFXPool
    {
        public GameObject prefab;

        public Queue<GameObject> available =
            new Queue<GameObject>();

        public int totalCreated;
    }


    private readonly Dictionary<
        GameObject,
        VFXPool> pools =
        new Dictionary<
            GameObject,
            VFXPool>();


    // ============================================================
    // UNITY
    // ============================================================

    private void Awake()
    {
        if (Instance != null &&
            Instance != this)
        {
            Destroy(gameObject);
            return;
        }


        Instance = this;


        PrewarmPools();
    }


    // ============================================================
    // PLAY HIT VFX
    // ============================================================

    public static void PlayHitVFX(
        CombatHit hit)
    {
        if (Instance == null)
            return;


        Instance.PlayHitVFXInternal(hit);
    }


    private void PlayHitVFXInternal(
        CombatHit hit)
    {
        VFXRule rule =
            FindRule(hit);


        if (rule == null)
        {
            if (debugMissingRules)
            {
                Debug.LogWarning(
                    "[CombatVFX] No VFX rule found!\n" +
                    $"Attacker: {hit.AttackerIdentity}\n" +
                    $"Target: {hit.TargetIdentity}",
                    this);
            }

            return;
        }


        if (rule.vfxPrefab == null)
        {
            Debug.LogWarning(
                "[CombatVFX] Matching VFX rule has no VFX prefab assigned!\n" +
                $"Attacker: {hit.AttackerIdentity}\n" +
                $"Target: {hit.TargetIdentity}",
                this);

            return;
        }


        SpawnVFX(
            rule,
            hit);
    }


    // ============================================================
    // FIND VFX RULE
    // ============================================================

    private VFXRule FindRule(
        CombatHit hit)
    {
        if (vfxRules == null)
            return null;


        for (int i = 0;
             i < vfxRules.Count;
             i++)
        {
            VFXRule rule =
                vfxRules[i];


            if (rule == null)
                continue;


            if (string.IsNullOrEmpty(
                    rule.attackerIdentity))
            {
                continue;
            }


            if (string.IsNullOrEmpty(
                    rule.targetIdentity))
            {
                continue;
            }


            bool attackerMatches =
                string.Equals(
                    rule.attackerIdentity,
                    hit.AttackerIdentity,
                    System.StringComparison.OrdinalIgnoreCase);


            if (!attackerMatches)
                continue;


            bool targetMatches =
                string.Equals(
                    rule.targetIdentity,
                    hit.TargetIdentity,
                    System.StringComparison.OrdinalIgnoreCase);


            if (!targetMatches)
                continue;


            return rule;
        }


        return null;
    }


    // ============================================================
    // PREWARM
    // ============================================================

    private void PrewarmPools()
    {
        if (vfxRules == null)
            return;


        for (int i = 0;
             i < vfxRules.Count;
             i++)
        {
            VFXRule rule =
                vfxRules[i];


            if (rule == null ||
                rule.vfxPrefab == null)
            {
                continue;
            }


            VFXPool pool =
                GetOrCreatePool(
                    rule.vfxPrefab);


            int amount =
                Mathf.Min(
                    initialPoolSize,
                    maxPoolSize);


            for (int j = 0;
                 j < amount;
                 j++)
            {
                CreatePooledObject(pool);
            }
        }
    }


    // ============================================================
    // SPAWN VFX
    // ============================================================

    private void SpawnVFX(
        VFXRule rule,
        CombatHit hit)
    {
        VFXPool pool =
            GetOrCreatePool(
                rule.vfxPrefab);


        GameObject effect =
            GetFromPool(pool);


        if (effect == null)
        {
            Debug.LogWarning(
                $"[CombatVFX] Pool exhausted for VFX: " +
                $"{rule.vfxPrefab.name}\n" +
                $"Attacker: {hit.AttackerIdentity}\n" +
                $"Target: {hit.TargetIdentity}",
                this);

            return;
        }


        // ========================================================
        // DEBUG
        // ========================================================

        if (debugVFX)
        {
            Debug.Log(
                "[CombatVFX] SPAWNING VFX\n" +
                $"Prefab: {rule.vfxPrefab.name}\n" +
                $"Attacker: {hit.AttackerIdentity}\n" +
                $"Target: {hit.TargetIdentity}\n" +
                $"Hit Point: {hit.HitPoint}\n" +
                $"Hit Normal: {hit.HitNormal}\n" +
                $"Parent To Target: {rule.parentToTarget}",
                effect);
        }


        // ========================================================
        // POSITION
        // ========================================================

        Vector3 position =
            hit.HitPoint +
            rule.positionOffset;


        // ========================================================
        // ROTATION
        // ========================================================

        Quaternion rotation =
            Quaternion.identity;


        if (rule.alignToHitNormal &&
            hit.HitNormal.sqrMagnitude >
            0.0001f)
        {
            rotation =
                Quaternion.LookRotation(
                    hit.HitNormal,
                    Vector3.up);
        }


        rotation *=
            Quaternion.Euler(
                rule.rotationOffset);


        effect.transform.SetPositionAndRotation(
            position,
            rotation);


        // ========================================================
        // PARENT
        // ========================================================

        if (rule.parentToTarget &&
            hit.TargetAttachment != null)
        {
            effect.transform.SetParent(
                hit.TargetAttachment.transform,
                true);
        }
        else
        {
            effect.transform.SetParent(
                transform,
                true);
        }


        // ========================================================
        // ACTIVATE
        // ========================================================

        effect.SetActive(true);


        // ========================================================
        // RESET PARTICLES
        // ========================================================

        ParticleSystem[] particles =
            effect.GetComponentsInChildren<
                ParticleSystem>(
                    true);


        for (int i = 0;
             i < particles.Length;
             i++)
        {
            particles[i].Clear(true);
            particles[i].Play(true);
        }


        // ========================================================
        // RETURN TO POOL
        // ========================================================

        StartCoroutine(
            ReturnWhenFinished(
                effect,
                pool));
    }


    // ============================================================
    // GET OR CREATE POOL
    // ============================================================

    private VFXPool GetOrCreatePool(
        GameObject prefab)
    {
        VFXPool pool;


        if (pools.TryGetValue(
                prefab,
                out pool))
        {
            return pool;
        }


        pool =
            new VFXPool
            {
                prefab = prefab,
                totalCreated = 0
            };


        pools.Add(
            prefab,
            pool);


        return pool;
    }


    // ============================================================
    // CREATE POOLED OBJECT
    // ============================================================

    private GameObject CreatePooledObject(
        VFXPool pool)
    {
        if (pool == null ||
            pool.prefab == null)
        {
            return null;
        }


        if (pool.totalCreated >= maxPoolSize)
            return null;


        GameObject effect =
            Instantiate(
                pool.prefab,
                transform);


        effect.SetActive(false);


        pool.totalCreated++;


        pool.available.Enqueue(
            effect);


        return effect;
    }


    // ============================================================
    // GET FROM POOL
    // ============================================================

    private GameObject GetFromPool(
        VFXPool pool)
    {
        while (pool.available.Count > 0)
        {
            GameObject effect =
                pool.available.Dequeue();


            if (effect != null)
            {
                return effect;
            }
        }


        if (pool.totalCreated <
            maxPoolSize)
        {
            GameObject effect =
                Instantiate(
                    pool.prefab,
                    transform);


            pool.totalCreated++;


            return effect;
        }


        return null;
    }


    // ============================================================
    // RETURN WHEN FINISHED
    // ============================================================

    private IEnumerator ReturnWhenFinished(
        GameObject effect,
        VFXPool pool)
    {
        ParticleSystem[] particles =
            effect.GetComponentsInChildren<
                ParticleSystem>(
                    true);


        // ========================================================
        // NO PARTICLES
        // ========================================================

        if (particles.Length == 0)
        {
            yield return null;


            ReturnToPool(
                effect,
                pool);


            yield break;
        }


        // ========================================================
        // WAIT FOR PARTICLES
        // ========================================================

        while (true)
        {
            bool alive = false;


            for (int i = 0;
                 i < particles.Length;
                 i++)
            {
                if (particles[i] == null)
                    continue;


                if (particles[i].IsAlive(true))
                {
                    alive = true;
                    break;
                }
            }


            if (!alive)
                break;


            yield return null;
        }


        // ========================================================
        // RETURN
        // ========================================================

        ReturnToPool(
            effect,
            pool);
    }


    // ============================================================
    // RETURN TO POOL
    // ============================================================

    private void ReturnToPool(
        GameObject effect,
        VFXPool pool)
    {
        if (effect == null)
            return;


        effect.transform.SetParent(
            transform,
            false);


        effect.SetActive(false);


        pool.available.Enqueue(
            effect);
    }
}
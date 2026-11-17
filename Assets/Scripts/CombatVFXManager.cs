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

    [Header("VFX Hierarchy")]

    [Tooltip("Parent for spawned and pooled VFX. Defaults to this manager when unassigned. Rules with Parent To Target enabled still attach active effects to their target.")]
    [SerializeField]
    private Transform vfxParent;

    private Transform VFXParent => vfxParent != null ? vfxParent : transform;


    [Header("Command VFX")]
    [SerializeField] private GameObject moveVFXPrefab;
    [SerializeField] private GameObject attackVFXPrefab;
    [SerializeField, Min(0.1f)] private float commandVFXDuration = 1f;

    private const int CommandPoolSize = 15;
    private VFXPool moveVFXPool;
    private VFXPool attackVFXPool;

    [Header("Spear Shield Audio")]
    [SerializeField] private AudioClip[] spearShieldSounds;
    [SerializeField] private Vector2 spearShieldPitch = new Vector2(.9f, 1.1f);
    [Header("Skeleton Death Audio")]
    [SerializeField] private AudioClip boneDeathSound;
    [Header("Enemy Death Audio")]
    [SerializeField] private AudioClip enemyDeathSound;
    [Header("Spear Flesh Audio")]
    [SerializeField] private AudioClip spearHitFleshSound;
    [Header("Spear Bone Audio")]
    [SerializeField] private AudioClip spearHitBoneSound;
    [Header("World Audio Distance")]
    [SerializeField, Min(0.1f)] private float soundMinDistance = 3f;
    [SerializeField, Min(0.1f)] private float soundMaxDistance = 22f;
    private readonly AudioSource[] shieldAudioPool = new AudioSource[24];
    private int nextShieldSound;
    private int nextShieldVoice;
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
        public int capacity;
        public bool isCommand;
    }


    private readonly Dictionary<
        GameObject,
        VFXPool> pools =
        new Dictionary<
            GameObject,
            VFXPool>();
    private readonly Dictionary<GameObject, ParticleSystem[]> particleCache = new Dictionary<GameObject, ParticleSystem[]>();

    private ParticleSystem[] GetParticles(GameObject effect)
    {
        if (!particleCache.TryGetValue(effect, out var particles))
        {
            particles = effect.GetComponentsInChildren<ParticleSystem>(true);
            particleCache[effect] = particles;
        }
        return particles;
    }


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

        for (int i = 0; i < shieldAudioPool.Length; i++)
        {
            var player = new GameObject("Shield Impact Audio " + i, typeof(AudioSource));
            player.transform.SetParent(transform, false);
            var source = player.GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = soundMinDistance;
            source.maxDistance = Mathf.Max(soundMinDistance, soundMaxDistance);
            source.dopplerLevel = 0f;
            player.AddComponent<OptionsAudioSource>();
            shieldAudioPool[i] = source;
        }


        PrewarmPools();
        moveVFXPool = CreateCommandPool(moveVFXPrefab);
        attackVFXPool = CreateCommandPool(attackVFXPrefab);
    }


    // ============================================================
    // PLAY HIT VFX
    // ============================================================

    public static void PlayHitVFX(
        CombatHit hit)
    {
        if (Instance == null)
            return;


        Instance.PlayShieldHitSound(hit);
        Instance.PlayHitVFXInternal(hit);
    }

    private void PlayShieldHitSound(CombatHit hit)
    {
        if (hit.TargetType != CombatAttachmentType.Shield ||
            hit.AttackerType != CombatAttachmentType.Weapon ||
            !string.Equals(hit.AttackerIdentity, "Spear", System.StringComparison.OrdinalIgnoreCase) ||
            spearShieldSounds == null || spearShieldSounds.Length == 0) return;

        AudioClip clip = null;
        for (int i = 0; i < spearShieldSounds.Length; i++)
        {
            clip = spearShieldSounds[nextShieldSound];
            nextShieldSound = (nextShieldSound + 1) % spearShieldSounds.Length;
            if (clip != null) break;
        }
        if (clip == null) return;

        PlayWorldSound(clip, hit.HitPoint, Random.Range(
            Mathf.Clamp(spearShieldPitch.x, .9f, 1.1f),
            Mathf.Clamp(spearShieldPitch.y, .9f, 1.1f)));
    }

    public static void PlaySkeletonDeathSound(Vector3 position)
    {
        if (Instance != null && Instance.boneDeathSound != null)
            Instance.PlayWorldSound(Instance.boneDeathSound, position, 1f);
    }

    public static void PlayEnemyDeathSound(Vector3 position)
    {
        if (Instance != null && Instance.enemyDeathSound != null)
            Instance.PlayWorldSound(Instance.enemyDeathSound, position, 1f);
    }

    public static void PlaySpearFleshSound(CombatHit hit)
    {
        if (Instance == null || Instance.spearHitFleshSound == null ||
            hit.IsDefensiveAttachmentHit || !(hit.Target is EnemySpearman) ||
            hit.AttackerType != CombatAttachmentType.Weapon ||
            !string.Equals(hit.AttackerIdentity, "Spear", System.StringComparison.OrdinalIgnoreCase)) return;
        Instance.PlayWorldSound(Instance.spearHitFleshSound, hit.HitPoint, Random.Range(.9f, 1.1f));
    }

    public static void PlaySpearBoneSound(CombatHit hit)
    {
        if (Instance == null || Instance.spearHitBoneSound == null || hit.Target == null ||
            hit.Target.IsPlacementGhost || hit.IsDefensiveAttachmentHit ||
            hit.AttackerType != CombatAttachmentType.Weapon ||
            !string.Equals(hit.AttackerIdentity, "Spear", System.StringComparison.OrdinalIgnoreCase)) return;
        UnitType type = hit.Target.GetUnitType();
        if (type != UnitType.Boneguard && type != UnitType.Gravebow && type != UnitType.Soulweaver) return;
        Instance.PlayWorldSound(Instance.spearHitBoneSound, hit.HitPoint, Random.Range(.9f, 1.1f));
    }

    private void PlayWorldSound(AudioClip clip, Vector3 position, float pitch)
    {
        // Prefer a free voice; recycle the oldest voice when a large battle fills the pool.
        int voice = nextShieldVoice;
        for (int i = 0; i < shieldAudioPool.Length; i++)
        {
            int candidate = (nextShieldVoice + i) % shieldAudioPool.Length;
            if (!shieldAudioPool[candidate].isPlaying) { voice = candidate; break; }
        }
        nextShieldVoice = (voice + 1) % shieldAudioPool.Length;
        AudioSource source = shieldAudioPool[voice];
        source.Stop();
        source.transform.position = position;
        source.pitch = pitch;
        source.clip = clip;
        source.Play();
    }


    private VFXPool CreateCommandPool(GameObject prefab)
    {
        if (prefab == null)
            return null;

        // Separate pools guarantee 15 instances for each command type.
        VFXPool pool = new VFXPool { prefab = prefab, capacity = CommandPoolSize, isCommand = true };
        for (int i = 0; i < CommandPoolSize; i++)
        {
            CreatePooledObject(pool);
        }
        return pool;
    }

    public static void PlayMoveVFX(Vector3 position)
    {
        if (Instance != null)
            Instance.PlayCommandVFX(Instance.moveVFXPool, position);
    }

    public static void PlayAttackVFX(Vector3 position)
    {
        if (Instance != null)
            Instance.PlayCommandVFX(Instance.attackVFXPool, position);
    }

    public static void PlayAttackVFX(Transform target)
    {
        if (Instance != null && target != null)
            Instance.PlayCommandVFX(Instance.attackVFXPool, target.position, target);
    }
    private void PlayCommandVFX(VFXPool pool, Vector3 position, Transform followTarget = null)
    {
        if (pool == null)
            return;
        GameObject effect = GetFromPool(pool);
        if (effect == null)
            return;

        effect.transform.SetParent(VFXParent, true);
        effect.transform.SetPositionAndRotation(position,
            pool.prefab.transform.rotation);
        ParticleSystem[] particles = GetParticles(effect);
        foreach (ParticleSystem particle in particles)
        {
            if (particle == null) continue;
            // Pooled effects must not destroy or disable themselves on completion.
            var main = particle.main;
            main.stopAction = ParticleSystemStopAction.None;
            particle.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
        effect.SetActive(true);
        foreach (ParticleSystem particle in particles)
            if (particle != null) particle.Play(false);
        StartCoroutine(ReturnCommandVFX(effect, pool, particles, followTarget));
    }

    private IEnumerator ReturnCommandVFX(GameObject effect, VFXPool pool,
        ParticleSystem[] particles, Transform followTarget)
    {
        // Also supports looping particles and non-particle destination markers.
        float elapsed = 0f;
        while (elapsed < Mathf.Max(0.1f, commandVFXDuration))
        {
            if (effect == null)
                yield break;
            if (followTarget != null)
                effect.transform.position = followTarget.position;
            elapsed += Time.deltaTime;
            yield return null;
        }
        if (effect == null)
            yield break;
        foreach (ParticleSystem particle in particles)
        {
            if (particle != null)
                particle.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
        ReturnToPool(effect, pool);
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
                VFXParent,
                true);
        }


        // ========================================================
        // ACTIVATE
        // ========================================================

        effect.SetActive(true);


        // ========================================================
        // RESET PARTICLES
        // ========================================================

        ParticleSystem[] particles = GetParticles(effect);


        for (int i = 0;
             i < particles.Length;
             i++)
        {
            if (particles[i] == null) continue;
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
                totalCreated = 0,
                capacity = maxPoolSize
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


        if (pool.totalCreated >= pool.capacity)
            return null;


        GameObject effect =
            Instantiate(
                pool.prefab,
                VFXParent);


        effect.SetActive(false);

        GetParticles(effect);
        if (pool.isCommand) TacticalMarkerRendering.ConfigureMarker(effect);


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
            pool.capacity)
        {
            GameObject effect =
                Instantiate(
                    pool.prefab,
                    VFXParent);


            pool.totalCreated++;

            GetParticles(effect);
            if (pool.isCommand) TacticalMarkerRendering.ConfigureMarker(effect);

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
        ParticleSystem[] particles = GetParticles(effect);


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
            VFXParent,
            false);


        effect.SetActive(false);


        pool.available.Enqueue(
            effect);
    }
}

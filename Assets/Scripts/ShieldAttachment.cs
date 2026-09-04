using System;
using UnityEngine;

public class ShieldAttachment : MonoBehaviour
{
    // ============================================================
    // EVENTS
    // ============================================================

    /// <summary>
    /// Fired when the shield is completely destroyed.
    /// The owning unit can use this to change its behavior,
    /// animation, equipment state, etc.
    /// </summary>
    public event Action ShieldDestroyed;


    // ============================================================
    // HEALTH
    // ============================================================

    [Header("Shield Health")]

    [Tooltip(
        "Maximum durability of the shield."
    )]
    [Min(1f)]
    [SerializeField]
    private float maximumHealth = 100f;


    private float currentHealth;


    public float CurrentHealth =>
        currentHealth;


    public float MaximumHealth =>
        maximumHealth;


    public float HealthPercentage =>
        maximumHealth > 0f
            ? currentHealth / maximumHealth
            : 0f;

    public bool IsDestroyed =>
    destroyed;

    // ============================================================
    // DEFENSIVE ATTACHMENT
    // ============================================================

    private DefensiveAttachment defensiveAttachment;


    // ============================================================
    // SHIELD STAGES
    // ============================================================

    [Header("Shield Stages")]

    [Tooltip(
        "100-76% health. Pristine shield."
    )]
    [SerializeField]
    private GameObject stage1;


    [Tooltip(
        "75-51% health. Damaged shield."
    )]
    [SerializeField]
    private GameObject stage2;


    [Tooltip(
        "50-26% health. Heavily damaged shield."
    )]
    [SerializeField]
    private GameObject stage3;


    [Tooltip(
        "25-1% health. Nearly destroyed shield."
    )]
    [SerializeField]
    private GameObject stage4;


    // ============================================================
    // SHARD PHYSICS
    // ============================================================

    [Header("Shard Physics")]

    [Tooltip(
        "Upward component added to the direction in which " +
        "shards are released."
    )]
    [Min(0f)]
    [SerializeField]
    private float shardUpwardForce = 0.5f;


    // ============================================================
    // SHIELD DESTRUCTION
    // ============================================================

    [Header("Shield Destruction")]

    [Tooltip(
        "Force applied to the final shield stage when destroyed."
    )]
    [Min(0f)]
    [SerializeField]
    private float destructionForce = 4f;


    [Tooltip(
        "Upward force applied to the final shield stage."
    )]
    [Min(0f)]
    [SerializeField]
    private float destructionUpwardForce = 1f;


    [Tooltip(
        "Random torque applied to the final shield stage."
    )]
    [Min(0f)]
    [SerializeField]
    private float destructionTorque = 5f;


    // ============================================================
    // ACTIVE STAGE
    // ============================================================

    private int currentStage;

    private GameObject activeStage;


    // ============================================================
    // STATE
    // ============================================================

    private bool destroyed;


    // ============================================================
    // UNITY
    // ============================================================

    private void Awake()
    {
        // ========================================================
        // FIND DEFENSIVE ATTACHMENT
        // ========================================================

        defensiveAttachment =
            GetComponent<DefensiveAttachment>();


        if (defensiveAttachment == null)
        {
            Debug.LogError(
                name +
                ": ShieldAttachment requires a " +
                "DefensiveAttachment on the same GameObject."
            );

            return;
        }


        // ========================================================
        // INITIAL STATE
        // ========================================================

        currentHealth =
            maximumHealth;


        destroyed = false;


        currentStage = 0;


        activeStage = null;


        // ========================================================
        // INITIAL STAGE
        // ========================================================

        DisableAllStages();


        SetStage(
            1,
            false);
    }


    // ============================================================
    // ENABLE
    // ============================================================

    private void OnEnable()
    {
        if (defensiveAttachment == null)
        {
            defensiveAttachment =
                GetComponent<DefensiveAttachment>();
        }


        if (defensiveAttachment != null)
        {
            defensiveAttachment.HitReceived +=
                HandleDefensiveHit;
        }
    }


    // ============================================================
    // DISABLE
    // ============================================================

    private void OnDisable()
    {
        if (defensiveAttachment != null)
        {
            defensiveAttachment.HitReceived -=
                HandleDefensiveHit;
        }
    }


    // ============================================================
    // DEFENSIVE HIT
    // ============================================================

    private void HandleDefensiveHit(
        CombatHit hit)
    {
        if (destroyed)
            return;


        if (!hit.IsDefensiveAttachmentHit)
            return;


        if (hit.Damage <= 0)
            return;


        // ========================================================
        // SHIELD TAKES THE SAME DAMAGE THE ATTACK WOULD HAVE
        // DEALT TO THE UNIT
        // ========================================================

        TakeDamage(
            hit.Damage,
            hit);
    }


    // ============================================================
    // TAKE DAMAGE
    // ============================================================

    private void TakeDamage(
        int damage,
        CombatHit hit)
    {
        if (destroyed)
            return;


        currentHealth -=
            damage;


        currentHealth =
            Mathf.Max(
                currentHealth,
                0f);


        // ========================================================
        // DESTROYED
        // ========================================================

        if (currentHealth <= 0f)
        {
            DestroyShield(
                hit);

            return;
        }


        // ========================================================
        // DETERMINE NEW STAGE
        // ========================================================

        int newStage =
            GetStageFromHealth();


        if (newStage != currentStage)
        {
            SetStage(
                newStage,
                true);
        }
    }


    // ============================================================
    // GET STAGE FROM HEALTH
    // ============================================================

    private int GetStageFromHealth()
    {
        float percentage =
            HealthPercentage;


        if (percentage > 0.75f)
        {
            return 1;
        }


        if (percentage > 0.50f)
        {
            return 2;
        }


        if (percentage > 0.25f)
        {
            return 3;
        }


        return 4;
    }


    // ============================================================
    // SET STAGE
    // ============================================================

    private void SetStage(
        int stage,
        bool releaseShards)
    {
        GameObject newStage =
            GetStageObject(stage);


        if (newStage == null)
        {
            Debug.LogWarning(
                name +
                ": Shield stage " +
                stage +
                " has not been assigned."
            );

            return;
        }


        // ========================================================
        // DISABLE ALL STAGES
        // ========================================================

        DisableAllStages();


        // ========================================================
        // ENABLE NEW STAGE
        // ========================================================

        newStage.SetActive(true);


        activeStage =
            newStage;


        currentStage =
            stage;


        // ========================================================
        // GET STAGE MESH COLLIDER
        // ========================================================

        MeshCollider stageCollider =
            newStage.GetComponent<MeshCollider>();


        if (stageCollider == null)
        {
            Debug.LogError(
                name +
                ": Shield stage " +
                stage +
                " requires a MeshCollider " +
                "on the stage GameObject."
            );


            defensiveAttachment.DisableDefense();
        }
        else
        {
            // ----------------------------------------------------
            // THIS IS NOW THE ACTIVE DEFENSIVE COLLIDER
            // ----------------------------------------------------

            defensiveAttachment.SetDefenseCollider(
                stageCollider);
        }


        // ========================================================
        // RELEASE SHARDS
        // ========================================================

        if (releaseShards)
        {
            ReleaseStageShards(
                newStage);
        }
    }


    // ============================================================
    // GET STAGE OBJECT
    // ============================================================

    private GameObject GetStageObject(
        int stage)
    {
        switch (stage)
        {
            case 1:
                return stage1;

            case 2:
                return stage2;

            case 3:
                return stage3;

            case 4:
                return stage4;
        }


        return null;
    }


    // ============================================================
    // DISABLE ALL STAGES
    // ============================================================

    private void DisableAllStages()
    {
        if (stage1 != null)
        {
            stage1.SetActive(false);
        }


        if (stage2 != null)
        {
            stage2.SetActive(false);
        }


        if (stage3 != null)
        {
            stage3.SetActive(false);
        }


        if (stage4 != null)
        {
            stage4.SetActive(false);
        }
    }


    // ============================================================
    // RELEASE STAGE SHARDS
    // ============================================================

    private void ReleaseStageShards(
        GameObject stage)
    {
        if (stage == null)
            return;


        // ========================================================
        // COLLECT SHARDS FIRST
        // ========================================================
        //
        // IMPORTANT:
        //
        // ShieldShard.Release() may detach the shard from the
        // stage. Therefore we cannot iterate through the stage's
        // children while releasing them.
        //
        // We first collect every shard into an array, then release
        // them afterward.
        // ========================================================

        ShieldShard[] shards =
            stage.GetComponentsInChildren<ShieldShard>(
                true);


        if (shards == null ||
            shards.Length == 0)
        {
            return;
        }


        // ========================================================
        // RELEASE SHARDS
        // ========================================================

        foreach (ShieldShard shard in shards)
        {
            if (shard == null)
                continue;


            // ----------------------------------------------------
            // Only release shards that actually belong to this
            // stage.
            // ----------------------------------------------------

            if (!shard.transform.IsChildOf(
                    stage.transform))
            {
                continue;
            }


            Vector3 forceDirection =
                GetShardForceDirection(
                    shard.transform.position);


            shard.Release(
                forceDirection);
        }
    }


    // ============================================================
    // SHARD FORCE DIRECTION
    // ============================================================

    private Vector3 GetShardForceDirection(
        Vector3 shardPosition)
    {
        Vector3 direction =
            shardPosition -
            transform.position;


        direction.y = 0f;


        if (direction.sqrMagnitude <= 0.001f)
        {
            direction =
                transform.forward;
        }


        direction.Normalize();


        direction +=
            Vector3.up *
            shardUpwardForce;


        return direction.normalized;
    }


    // ============================================================
    // DESTROY SHIELD
    // ============================================================

    private void DestroyShield(
        CombatHit hit)
    {
        if (destroyed)
            return;


        destroyed = true;


        // ========================================================
        // NOTIFY OWNING UNIT
        // ========================================================
        //
        // The unit can now switch its animation/equipment state.
        //
        // ShieldAttachment does not need to know whether the owner
        // is a Boneguard, EnemySpearman, or another unit type.
        // ========================================================

        ShieldDestroyed?.Invoke();


        // ========================================================
        // RELEASE REMAINING SHARDS
        // ========================================================

        if (activeStage != null)
        {
            ReleaseStageShards(
                activeStage);
        }


        // ========================================================
        // DISABLE DEFENSIVE COLLISION
        // ========================================================

        if (defensiveAttachment != null)
        {
            defensiveAttachment.DisableDefense();
        }


        // ========================================================
        // NO ACTIVE STAGE
        // ========================================================

        if (activeStage == null)
        {
            return;
        }


        GameObject destroyedShield =
            activeStage;


        // ========================================================
        // DETACH FINAL STAGE
        // ========================================================

        destroyedShield.transform.SetParent(
            null,
            true);


        // ========================================================
        // PHYSICS
        // ========================================================

        Rigidbody body =
            destroyedShield.GetComponent<Rigidbody>();


        if (body == null)
        {
            body =
                destroyedShield.AddComponent<Rigidbody>();
        }


        body.isKinematic = false;
        body.useGravity = true;


        // ========================================================
        // MAKE STAGE COLLIDER PHYSICAL
        // ========================================================

        Collider[] colliders =
            destroyedShield.GetComponentsInChildren<Collider>(
                true);


        foreach (Collider collider in colliders)
        {
            if (collider == null)
                continue;


            collider.enabled = true;
            collider.isTrigger = false;
        }


        // ========================================================
        // FORCE DIRECTION
        // ========================================================

        Vector3 forceDirection =
            hit.KnockbackDirection;


        if (forceDirection.sqrMagnitude <= 0.001f)
        {
            forceDirection =
                transform.forward;
        }


        forceDirection.Normalize();


        forceDirection +=
            Vector3.up *
            destructionUpwardForce;


        forceDirection.Normalize();


        // ========================================================
        // APPLY FORCE
        // ========================================================

        body.AddForce(
            forceDirection *
            destructionForce,
            ForceMode.Impulse);


        // ========================================================
        // APPLY TORQUE
        // ========================================================

        body.AddTorque(
            UnityEngine.Random.onUnitSphere *
            destructionTorque,
            ForceMode.Impulse);


        // ========================================================
        // DISABLE SHIELD CONTROLLER
        // ========================================================

        enabled = false;
    }


    // ============================================================
    // RESET SHIELD
    // ============================================================

    public void ResetShield()
    {
        destroyed = false;


        currentHealth =
            maximumHealth;


        currentStage = 0;


        activeStage = null;


        // ========================================================
        // RESET SHARDS
        // ========================================================

        ResetAllShards();


        // ========================================================
        // RESTORE STAGES
        // ========================================================

        DisableAllStages();


        SetStage(
            1,
            false);
    }


    // ============================================================
    // RESET ALL SHARDS
    // ============================================================

    private void ResetAllShards()
    {
        ResetStageShards(stage1);
        ResetStageShards(stage2);
        ResetStageShards(stage3);
        ResetStageShards(stage4);
    }


    private void ResetStageShards(
        GameObject stage)
    {
        if (stage == null)
            return;


        ShieldShard[] shards =
            stage.GetComponentsInChildren<ShieldShard>(
                true);


        foreach (ShieldShard shard in shards)
        {
            if (shard == null)
                continue;


            shard.ResetShard();
        }
    }
}
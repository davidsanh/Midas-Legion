using System.Collections.Generic;
using UnityEngine;


// ============================================================
// COMBAT ATTACHMENT TYPE
// ============================================================

public enum CombatAttachmentType
{
    Body,
    Shield,
    Weapon,
    Other
}


// ============================================================
// COMBAT HIT
// ============================================================

public struct CombatHit
{
    // ========================================================
    // COMBATANTS
    // ========================================================

    public UnitBehavior Attacker;
    public UnitBehavior Target;


    // ========================================================
    // ATTACHMENTS
    // ========================================================

    public OffensiveAttachment AttackerAttachment;
    public DefensiveAttachment TargetAttachment;


    // ========================================================
    // DAMAGE
    // ========================================================

    public int Damage;


    // ========================================================
    // ATTACKER INFORMATION
    // ========================================================

    public CombatAttachmentType AttackerType;

    public string AttackerIdentity;


    // ========================================================
    // TARGET INFORMATION
    // ========================================================

    public CombatAttachmentType TargetType;

    public string TargetIdentity;


    // ========================================================
    // DEFENSIVE HIT
    // ========================================================

    public bool IsDefensiveAttachmentHit;


    // ========================================================
    // KNOCKBACK
    // ========================================================

    public float KnockbackDistance;

    public float KnockbackDuration;

    public Vector3 KnockbackDirection;


    // ========================================================
    // COLLISION INFORMATION
    // ========================================================

    public Vector3 HitPoint;

    public Vector3 HitDirection;

    public Vector3 HitNormal;

    public Collider AttackerCollider;

    public Collider TargetCollider;
}


// ============================================================
// OFFENSIVE ATTACHMENT
// ============================================================
//
// Offensive attachments ONLY deal damage.
//
// Examples:
// - Sword
// - Spear
// - Mace
// - Bone claw
//
// The collider is automatically found on this same GameObject.
//
// IMPORTANT:
// Hit tracking is performed against UnitBehavior rather than
// individual colliders or attachments.
//
// This means a single attack can only hit a unit once during
// one damage window, regardless of whether it first contacts:
//
// - Shield
// - Body
// - Armor
// - Multiple shield colliders
// - Multiple body colliders
//
// Damage windows are controlled through:
//
// EnableDamage()
// DisableDamage()
// ResetDamage()
// ============================================================

public class OffensiveAttachment : MonoBehaviour
{
    // ============================================================
    // ATTACHMENT TYPE
    // ============================================================

    [Header("Attachment Type")]

    [SerializeField]
    private CombatAttachmentType attachmentType =
        CombatAttachmentType.Weapon;


    public CombatAttachmentType AttachmentType =>
        attachmentType;


    // ============================================================
    // IDENTITY
    // ============================================================

    [Header("Combat Identity")]

    [Tooltip(
        "Unique identity used by CombatVFXManager.\n\n" +
        "Examples:\n" +
        "assyrianSpear\n" +
        "assyrianSword\n" +
        "boneClaw"
    )]
    [SerializeField]
    private string identity = "None";


    public string Identity =>
        identity;


    // ============================================================
    // KNOCKBACK
    // ============================================================

    [Header("Knockback")]

    [Tooltip(
        "How far this attack pushes an enemy."
    )]
    [Min(0f)]
    [SerializeField]
    private float knockbackDistance = 0.5f;


    [Tooltip(
        "How long the knockback lasts."
    )]
    [Min(0.01f)]
    [SerializeField]
    private float knockbackDuration = 0.15f;


    public float KnockbackDistance =>
        knockbackDistance;


    public float KnockbackDuration =>
        knockbackDuration;


    // ============================================================
    // COLLIDER
    // ============================================================

    private Collider hitboxCollider;


    public Collider HitboxCollider =>
        hitboxCollider;


    // ============================================================
    // OWNER
    // ============================================================

    private UnitBehavior owner;

    private UnitCombat ownerCombat;


    public UnitBehavior Owner =>
        owner;


    // ============================================================
    // HIT TRACKING
    // ============================================================
    //
    // IMPORTANT:
    //
    // We track UnitBehavior, NOT Collider.
    //
    // A unit may have:
    //
    // Body collider
    // Shield collider
    // Armor collider
    // Multiple defensive colliders
    //
    // They all belong to the same UnitBehavior.
    //
    // Therefore the unit is the canonical hit target.
    // ============================================================

    private readonly HashSet<UnitBehavior> hitUnits =
        new HashSet<UnitBehavior>();


    // ============================================================
    // UNITY
    // ============================================================

    private void Awake()
    {
        // ========================================================
        // FIND OWNER
        // ========================================================

        owner =
            GetComponentInParent<UnitBehavior>();


        // ========================================================
        // FIND COMBAT
        // ========================================================

        ownerCombat =
            GetComponentInParent<UnitCombat>();


        // ========================================================
        // COLLIDER
        // ========================================================

        hitboxCollider =
            GetComponent<Collider>();


        if (hitboxCollider == null)
        {
            Debug.LogError(
                name +
                ": OffensiveAttachment requires a Collider " +
                "on the same GameObject."
            );

            return;
        }


        // ========================================================
        // CONFIGURE COLLIDER
        // ========================================================

        hitboxCollider.isTrigger = true;


        // ========================================================
        // DAMAGE COLLIDER STARTS DISABLED
        // ========================================================

        hitboxCollider.enabled = false;
    }


    // ============================================================
    // ENABLE DAMAGE
    // ============================================================

    public void EnableDamage()
    {
        if (hitboxCollider == null)
            return;


        // ========================================================
        // NEW ATTACK WINDOW
        // ========================================================

        hitUnits.Clear();


        // ========================================================
        // ENABLE HITBOX
        // ========================================================

        hitboxCollider.enabled = true;
    }


    // ============================================================
    // DISABLE DAMAGE
    // ============================================================

    public void DisableDamage()
    {
        if (hitboxCollider == null)
            return;


        hitboxCollider.enabled = false;
    }


    // ============================================================
    // RESET DAMAGE
    // ============================================================

    public void ResetDamage()
    {
        hitUnits.Clear();

        DisableDamage();
    }


    // ============================================================
    // HIT DETECTION
    // ============================================================

    private void OnTriggerEnter(
        Collider other)
    {
        if (owner == null)
            return;


        if (other == null)
            return;


        if (hitboxCollider == null)
            return;


        // ========================================================
        // FIND UNIT FIRST
        // ========================================================
        //
        // THIS IS THE IMPORTANT PART.
        //
        // We identify the unit before deciding whether the
        // collider represents a shield or the body.
        // ========================================================

        UnitBehavior target =
            other.GetComponentInParent<UnitBehavior>();


        if (target == null)
            return;


        // ========================================================
        // IGNORE SELF
        // ========================================================

        if (target == owner)
            return;


        // ========================================================
        // IGNORE FRIENDLY UNITS
        // ========================================================

        if (!IsEnemy(target))
            return;


        // ========================================================
        // UNIT-LEVEL HIT DEDUPLICATION
        // ========================================================
        //
        // This MUST happen before processing the collider.
        //
        // Therefore:
        //
        // Shield hit first:
        //     unit is registered
        //     shield receives damage
        //     body hit is ignored
        //
        // Body hit first:
        //     unit is registered
        //     body receives damage
        //     shield hit is ignored
        //
        // Multiple colliders:
        //     still only one hit.
        // ========================================================

        if (hitUnits.Contains(target))
            return;


        hitUnits.Add(target);


        // ========================================================
        // CHECK FOR DEFENSIVE ATTACHMENT
        // ========================================================

        DefensiveAttachment targetAttachment =
            other.GetComponentInParent<DefensiveAttachment>();


        if (targetAttachment != null)
        {
            HandleAttachmentHit(
                targetAttachment,
                target,
                other);

            return;
        }


        // ========================================================
        // BODY HIT
        // ========================================================

        HandleUnitHit(
            target,
            null,
            other);
    }


    // ============================================================
    // ATTACHMENT HIT
    // ============================================================

    private void HandleAttachmentHit(
        DefensiveAttachment targetAttachment,
        UnitBehavior target,
        Collider targetCollider)
    {
        if (targetAttachment == null)
            return;


        if (target == null)
            return;


        if (target == owner)
            return;


        if (!IsEnemy(target))
            return;


        // ========================================================
        // SAFETY CHECK
        // ========================================================
        //
        // DefensiveAttachment should belong to the same unit
        // that we found from the collider.
        //
        // If it somehow doesn't, don't process it.
        // ========================================================

        if (targetAttachment.Owner != target)
        {
            Debug.LogWarning(
                name +
                ": DefensiveAttachment '" +
                targetAttachment.name +
                "' does not belong to collider's UnitBehavior '" +
                target.name +
                "'."
            );

            return;
        }


        // ========================================================
        // FRONT DEFENSE CHECK
        // ========================================================

        if (!targetAttachment.IsHitFromFront(owner))
        {
            // ----------------------------------------------------
            // Attack passed the defensive attachment.
            //
            // IMPORTANT:
            //
            // The unit has ALREADY been registered in hitUnits.
            //
            // Therefore the body will receive this attack only
            // once.
            // ----------------------------------------------------

            HandleUnitHit(
                target,
                null,
                targetCollider);

            return;
        }


        // ========================================================
        // BLOCKED BY DEFENSIVE ATTACHMENT
        // ========================================================

        HandleDefensiveAttachmentHit(
            targetAttachment,
            target,
            targetCollider);
    }


    // ============================================================
    // DEFENSIVE ATTACHMENT HIT
    // ============================================================

    private void HandleDefensiveAttachmentHit(
        DefensiveAttachment targetAttachment,
        UnitBehavior target,
        Collider targetCollider)
    {
        if (targetAttachment == null)
            return;


        if (target == null)
            return;


        if (target == owner)
            return;


        if (!IsEnemy(target))
            return;


        // ========================================================
        // CREATE COMBAT HIT
        // ========================================================

        CombatHit hit =
            CreateCombatHit(
                target,
                targetAttachment,
                targetCollider);


        // ========================================================
        // MARK AS DEFENSIVE HIT
        // ========================================================

        hit.IsDefensiveAttachmentHit =
            true;


        // ========================================================
        // VFX
        // ========================================================

        CombatVFXManager.PlayHitVFX(
            hit);


        // ========================================================
        // SEND TO DEFENSIVE ATTACHMENT
        // ========================================================

        targetAttachment.ReceiveHit(
            hit);
    }


    // ============================================================
    // UNIT HIT
    // ============================================================

    private void HandleUnitHit(
        UnitBehavior target,
        DefensiveAttachment targetAttachment,
        Collider targetCollider)
    {
        if (target == null)
            return;


        if (target == owner)
            return;


        if (!IsEnemy(target))
            return;


        // ========================================================
        // IMPORTANT
        // ========================================================
        //
        // We intentionally DO NOT add the target to hitUnits
        // here.
        //
        // The target was already registered by OnTriggerEnter().
        //
        // This keeps OnTriggerEnter() as the single authority
        // for unit-level hit deduplication.
        // ========================================================


        // ========================================================
        // CREATE HIT
        // ========================================================

        CombatHit hit =
            CreateCombatHit(
                target,
                targetAttachment,
                targetCollider);


        hit.IsDefensiveAttachmentHit =
            false;


        // ========================================================
        // VFX
        // ========================================================

        CombatVFXManager.PlayHitVFX(
            hit);


        // ========================================================
        // SEND TO UNIT
        // ========================================================

        target.ReceiveHit(
            hit);
    }


    // ============================================================
    // CALLED BY DEFENSIVE ATTACHMENT
    // ============================================================
    //
    // This exists for the DefensiveAttachment → OffensiveAttachment
    // pathway.
    //
    // We still enforce unit-level hit tracking here as a safety
    // measure.
    // ============================================================

    public void HandleIncomingDefensiveHit(
        DefensiveAttachment targetAttachment,
        Collider targetCollider)
    {
        if (targetAttachment == null)
            return;


        UnitBehavior target =
            targetAttachment.Owner;


        if (target == null)
            return;


        if (target == owner)
            return;


        if (!IsEnemy(target))
            return;


        // ========================================================
        // UNIT-LEVEL DEDUPLICATION
        // ========================================================

        if (hitUnits.Contains(target))
            return;


        hitUnits.Add(target);


        // ========================================================
        // FRONT CHECK
        // ========================================================

        if (!targetAttachment.IsHitFromFront(owner))
            return;


        // ========================================================
        // CREATE HIT
        // ========================================================

        CombatHit hit =
            CreateCombatHit(
                target,
                targetAttachment,
                targetCollider);


        hit.IsDefensiveAttachmentHit =
            true;


        // ========================================================
        // SEND TO DEFENSIVE ATTACHMENT
        // ========================================================

        targetAttachment.ReceiveHit(
            hit);
    }


    // ============================================================
    // CREATE COMBAT HIT
    // ============================================================

    private CombatHit CreateCombatHit(
        UnitBehavior target,
        DefensiveAttachment targetAttachment,
        Collider targetCollider)
    {
        Vector3 hitPoint =
            CalculateHitPoint(
                hitboxCollider,
                targetCollider);


        Vector3 hitDirection =
            CalculateHitDirection(
                hitPoint);


        Vector3 hitNormal =
            CalculateHitNormal(
                targetCollider,
                hitPoint);


        // ========================================================
        // KNOCKBACK DIRECTION
        // ========================================================

        Vector3 knockbackDirection =
            target.transform.position -
            owner.transform.position;


        knockbackDirection.y = 0f;


        if (knockbackDirection.sqrMagnitude > 0.001f)
        {
            knockbackDirection.Normalize();
        }
        else
        {
            knockbackDirection =
                owner.transform.forward;


            knockbackDirection.y = 0f;


            if (knockbackDirection.sqrMagnitude > 0.001f)
            {
                knockbackDirection.Normalize();
            }
            else
            {
                knockbackDirection =
                    Vector3.forward;
            }
        }


        // ========================================================
        // DAMAGE
        // ========================================================

        int damage =
            ownerCombat != null
                ? ownerCombat.GetAttackDamage()
                : 0;


        // ========================================================
        // CREATE HIT
        // ========================================================

        CombatHit hit =
            new CombatHit
            {
                // ------------------------------------------------
                // COMBATANTS
                // ------------------------------------------------

                Attacker = owner,
                Target = target,


                // ------------------------------------------------
                // ATTACHMENTS
                // ------------------------------------------------

                AttackerAttachment = this,
                TargetAttachment = targetAttachment,


                // ------------------------------------------------
                // DAMAGE
                // ------------------------------------------------

                Damage = damage,


                // ------------------------------------------------
                // ATTACKER
                // ------------------------------------------------

                AttackerType =
                    attachmentType,

                AttackerIdentity =
                    identity,


                // ------------------------------------------------
                // TARGET
                // ------------------------------------------------

                TargetType =
                    targetAttachment != null
                        ? targetAttachment.AttachmentType
                        : CombatAttachmentType.Body,

                TargetIdentity =
                    targetAttachment != null
                        ? targetAttachment.Identity
                        : "body",


                // ------------------------------------------------
                // KNOCKBACK
                // ------------------------------------------------

                KnockbackDistance =
                    knockbackDistance,

                KnockbackDuration =
                    knockbackDuration,

                KnockbackDirection =
                    knockbackDirection,


                // ------------------------------------------------
                // COLLISION
                // ------------------------------------------------

                HitPoint =
                    hitPoint,

                HitDirection =
                    hitDirection,

                HitNormal =
                    hitNormal,


                AttackerCollider =
                    hitboxCollider,

                TargetCollider =
                    targetCollider
            };


        return hit;
    }


    // ============================================================
    // HIT POINT
    // ============================================================

    private Vector3 CalculateHitPoint(
        Collider attackerCollider,
        Collider targetCollider)
    {
        if (attackerCollider == null &&
            targetCollider == null)
        {
            return transform.position;
        }


        if (attackerCollider == null)
        {
            return targetCollider.bounds.center;
        }


        if (targetCollider == null)
        {
            return attackerCollider.bounds.center;
        }


        Vector3 attackerCenter =
            attackerCollider.bounds.center;


        Vector3 targetCenter =
            targetCollider.bounds.center;


        Vector3 pointOnAttacker =
            attackerCollider.ClosestPoint(
                targetCenter);


        Vector3 pointOnTarget =
            targetCollider.ClosestPoint(
                attackerCenter);


        return
            (pointOnAttacker +
             pointOnTarget) *
            0.5f;
    }


    // ============================================================
    // HIT DIRECTION
    // ============================================================

    private Vector3 CalculateHitDirection(
        Vector3 hitPoint)
    {
        Vector3 origin =
            hitboxCollider != null
                ? hitboxCollider.bounds.center
                : transform.position;


        Vector3 direction =
            hitPoint -
            origin;


        if (direction.sqrMagnitude < 0.0001f)
        {
            return transform.forward.normalized;
        }


        return direction.normalized;
    }


    // ============================================================
    // HIT NORMAL
    // ============================================================

    private Vector3 CalculateHitNormal(
        Collider targetCollider,
        Vector3 hitPoint)
    {
        if (targetCollider == null)
        {
            return -transform.forward.normalized;
        }


        Vector3 closestPoint =
            targetCollider.ClosestPoint(
                hitPoint);


        Vector3 normal =
            hitPoint -
            closestPoint;


        if (normal.sqrMagnitude < 0.0001f)
        {
            return -transform.forward.normalized;
        }


        return normal.normalized;
    }


    // ============================================================
    // FACTION
    // ============================================================

    private bool IsEnemy(
        UnitBehavior target)
    {
        if (target == null)
            return false;


        return
            (owner.Faction == Faction.Player &&
             target.Faction == Faction.Enemy)
            ||
            (owner.Faction == Faction.Enemy &&
             target.Faction == Faction.Player);
    }
}
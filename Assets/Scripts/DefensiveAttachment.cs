using System;
using UnityEngine;


// ============================================================
// DEFENSIVE ATTACHMENT
// ============================================================
//
// Handles COMBAT BEHAVIOR for defensive attachments.
//
// This class does NOT handle:
// - Health
// - Visual damage
// - Shield stages
// - Shards
// - Destruction
//
// ShieldAttachment handles those things.
//
// The active defensive collider can be supplied dynamically.
// For shields, this is the MeshCollider belonging to the
// currently active shield stage.
// ============================================================

public class DefensiveAttachment : MonoBehaviour
{
    // ============================================================
    // IDENTITY
    // ============================================================

    [Header("Combat Identity")]

    [Tooltip(
        "Unique identity used by CombatVFXManager.\n\n" +
        "Examples:\n" +
        "assyrianShield\n" +
        "assyrianArmor\n" +
        "bone\n" +
        "bronzeArmor"
    )]
    [SerializeField]
    private string identity = "None";


    public string Identity =>
        identity;


    // ============================================================
    // ATTACHMENT TYPE
    // ============================================================

    [Header("Attachment Type")]

    [SerializeField]
    private CombatAttachmentType attachmentType =
        CombatAttachmentType.Shield;


    public CombatAttachmentType AttachmentType =>
        attachmentType;


    // ============================================================
    // DEFENSE ANGLE
    // ============================================================

    [Header("Defense Angle")]

    [Tooltip(
        "Maximum angle from the Unit's forward direction " +
        "from which this attachment can intercept attacks."
    )]
    [Range(1f, 180f)]
    [SerializeField]
    private float defensiveHitAngle = 120f;


    public float DefensiveHitAngle =>
        defensiveHitAngle;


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


    public UnitBehavior Owner =>
        owner;


    // ============================================================
    // HIT EVENT
    // ============================================================

    /// <summary>
    /// Called when this defensive attachment receives a valid
    /// blocked attack.
    ///
    /// IMPORTANT:
    /// CombatHit.Damage still contains the ORIGINAL attack
    /// damage when this event fires.
    /// </summary>
    public event Action<CombatHit> HitReceived;


    // ============================================================
    // UNITY
    // ============================================================

    private void Awake()
    {
        owner =
            GetComponentInParent<UnitBehavior>();


        if (owner == null)
        {
            Debug.LogError(
                name +
                ": DefensiveAttachment could not find " +
                "UnitBehavior in its parents."
            );
        }
    }


    // ============================================================
    // SET DEFENSE COLLIDER
    // ============================================================

    /// <summary>
    /// Assigns the collider currently used by this defensive
    /// attachment.
    ///
    /// ShieldAttachment uses this whenever it changes shield
    /// stages.
    /// </summary>
    public void SetDefenseCollider(
        Collider newCollider)
    {
        // ========================================================
        // DISABLE PREVIOUS COLLIDER
        // ========================================================

        if (hitboxCollider != null &&
            hitboxCollider != newCollider)
        {
            hitboxCollider.enabled = false;
        }


        // ========================================================
        // ASSIGN
        // ========================================================

        hitboxCollider =
            newCollider;


        if (hitboxCollider == null)
            return;


        // ========================================================
        // CONFIGURE
        // ========================================================

        hitboxCollider.isTrigger = true;
        hitboxCollider.enabled = true;
    }


    // ============================================================
    // DISABLE DEFENSE
    // ============================================================

    public void DisableDefense()
    {
        if (hitboxCollider != null)
        {
            hitboxCollider.enabled = false;
        }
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
        // FIND ATTACKER
        // ========================================================

        OffensiveAttachment attackerAttachment =
            other.GetComponentInParent<OffensiveAttachment>();


        if (attackerAttachment == null)
            return;


        UnitBehavior attacker =
            attackerAttachment.Owner;


        if (attacker == null)
            return;


        if (attacker == owner)
            return;


        if (!IsEnemy(attacker))
            return;


        // ========================================================
        // LET OFFENSIVE ATTACHMENT HANDLE THE HIT
        // ========================================================
        //
        // We deliberately do NOT create the CombatHit here.
        //
        // The offensive attachment owns the attack and therefore
        // owns the damage value.
        // ========================================================

        attackerAttachment.HandleIncomingDefensiveHit(
            this,
            hitboxCollider);
    }


    // ============================================================
    // FRONT DEFENSE CHECK
    // ============================================================

    public bool IsHitFromFront(
        UnitBehavior attacker)
    {
        if (attacker == null)
            return false;


        if (owner == null)
            return false;


        Vector3 directionToAttacker =
            attacker.transform.position -
            owner.transform.position;


        directionToAttacker.y = 0f;


        if (directionToAttacker.sqrMagnitude <= 0.0001f)
        {
            return true;
        }


        directionToAttacker.Normalize();


        Vector3 defensiveForward =
            owner.transform.forward;


        defensiveForward.y = 0f;


        if (defensiveForward.sqrMagnitude <= 0.0001f)
        {
            return true;
        }


        defensiveForward.Normalize();


        float angle =
            Vector3.Angle(
                defensiveForward,
                directionToAttacker);


        return
            angle <=
            defensiveHitAngle * 0.5f;
    }


    // ============================================================
    // RECEIVE HIT
    // ============================================================

    public virtual void ReceiveHit(
        CombatHit hit)
    {
        if (hit.Attacker == null)
            return;


        if (owner == null)
            return;


        if (hit.Attacker == owner)
            return;


        if (!IsEnemy(hit.Attacker))
            return;


        // ========================================================
        // MARK AS DEFENSIVE HIT
        // ========================================================

        hit.IsDefensiveAttachmentHit =
            true;


        // ========================================================
        // IMPORTANT
        // ========================================================
        //
        // The shield gets the ORIGINAL DAMAGE here.
        //
        // Example:
        //
        // hit.Damage = 25
        //
        // ShieldAttachment receives 25.
        //
        // ONLY AFTER THAT do we change Damage to zero.
        // ========================================================

        HitReceived?.Invoke(
            hit);


        // ========================================================
        // BLOCKED ATTACKS DO NOT DAMAGE THE UNIT
        // ========================================================

        hit.Damage = 0;


        // ========================================================
        // VFX
        // ========================================================

        CombatVFXManager.PlayHitVFX(
            hit);


        // ========================================================
        // SEND BLOCKED HIT TO UNIT
        // ========================================================

        owner.ReceiveHit(
            hit);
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
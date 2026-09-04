using UnityEngine;

public class SpearmanAnimations : MonoBehaviour
{
    // ============================================================
    // HANDS
    // ============================================================

    [Header("Left Hand")]

    [Tooltip(
        "The actual animated left hand bone."
    )]
    [SerializeField]
    private Transform leftBone;


    [Header("Right Hand")]

    [Tooltip(
        "The actual animated right hand bone."
    )]
    [SerializeField]
    private Transform rightBone;

    [Header("Two-Handed Spear")]

    [SerializeField]
    private Vector3 twoHandedPosition;

    [SerializeField]
    private Vector3 twoHandedRotation;

    // ============================================================
    // ATTACHMENTS
    // ============================================================

    private OffensiveAttachment leftHandAttachment;

    private OffensiveAttachment rightHandAttachment;


    public Transform LeftHand =>
        leftBone;


    public Transform RightHand =>
        rightBone;


    public OffensiveAttachment LeftHandAttachment =>
        leftHandAttachment;


    public OffensiveAttachment RightHandAttachment =>
        rightHandAttachment;


    // ============================================================
    // OWNER
    // ============================================================

    private UnitBehavior owner;


    // ============================================================
    // UNITY
    // ============================================================

    private void Awake()
    {
        owner =
            GetComponentInParent<UnitBehavior>();

        // --------------------------------------------------------
        // FIND CURRENT EQUIPMENT
        // --------------------------------------------------------

        FindAttachments();
    }

    // ============================================================
    // FIND ATTACHMENTS
    // ============================================================

    private void FindAttachments()
    {
        // --------------------------------------------------------
        // LEFT
        // --------------------------------------------------------

        leftHandAttachment = null;


        if (leftBone != null)
        {
            leftHandAttachment =
                leftBone.GetComponentInChildren<OffensiveAttachment>(
                    true
                );
        }


        // --------------------------------------------------------
        // RIGHT
        // --------------------------------------------------------

        rightHandAttachment = null;


        if (rightBone != null)
        {
            rightHandAttachment =
                rightBone.GetComponentInChildren<OffensiveAttachment>(
                    true
                );
        }
    }


    // ============================================================
    // ATTACK
    // ============================================================

    /// <summary>
    /// Called by an Animation Event.
    /// Enables damage on both hand attachments.
    /// </summary>
    public void Attack()
    {
        EnableDamage(
            leftHandAttachment
        );


        EnableDamage(
            rightHandAttachment
        );
    }


    // ============================================================
    // FINISH ATTACK
    // ============================================================

    /// <summary>
    /// Called by the final attack Animation Event.
    /// Disables damage and tells the owner that the attack finished.
    /// </summary>
    public void FinishAttack()
    {
        DisableDamage(
            leftHandAttachment
        );


        DisableDamage(
            rightHandAttachment
        );


        if (owner != null)
        {
            owner.FinishAttack();
        }
    }


    // ============================================================
    // ENABLE DAMAGE
    // ============================================================

    private void EnableDamage(
        OffensiveAttachment attachment)
    {
        if (attachment == null)
            return;

        attachment.EnableDamage();
    }


    // ============================================================
    // DISABLE DAMAGE
    // ============================================================

    private void DisableDamage(
        OffensiveAttachment attachment)
    {
        if (attachment == null)
            return;


        attachment.DisableDamage();
    }


    // ============================================================
    // RESET ATTACK
    // ============================================================

    public void ResetAttack()
    {
        ResetAttachment(
            leftHandAttachment
        );


        ResetAttachment(
            rightHandAttachment
        );
    }


    private void ResetAttachment(
        OffensiveAttachment attachment)
    {
        if (attachment == null)
            return;


        attachment.ResetDamage();
    }

    public void SetTwoHanded()
    {
        if (rightHandAttachment == null)
            return;

        Transform spear =
            rightHandAttachment.transform;

        spear.localPosition =
            twoHandedPosition;

        spear.localRotation =
            Quaternion.Euler(
                twoHandedRotation);
    }

    // ============================================================
    // EQUIPMENT
    // ============================================================

    /// <summary>
    /// Re-scans both hands for their current
    /// CombatAttachments.
    ///
    /// Call this after changing equipment.
    /// </summary>
    public void RefreshEquipment()
    {
        ResetAttack();

        FindAttachments();
    }
}
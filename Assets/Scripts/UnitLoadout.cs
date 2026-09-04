using System.Collections.Generic;
using UnityEngine;

public class UnitLoadout : MonoBehaviour
{
    // ============================================================
    // ENUMS
    // ============================================================

    public enum SkeletonID
    {
        Boneguard,
        Gravebow,
        Soulweaver
    }

    public enum BoneSlot
    {
        Head,
        Chest,
        Arms,
        Legs
    }

    public enum EquipmentSlot
    {
        Head,
        Chest,
        Arms,
        Legs,
        LeftHand,
        RightHand
    }

    // ============================================================
    // ITEM DATA
    // ============================================================

    [System.Serializable]
    public class BoneItem
    {
        public string itemName;

        public SkeletonID skeletonID;

        public BoneSlot slot;

        public GameObject prefab;
    }

    [System.Serializable]
    public class EquipmentItem
    {
        public string itemName;

        public SkeletonID skeletonID;

        public EquipmentSlot slot;

        public GameObject prefab;
    }

    // ============================================================
    // SKELETON
    // ============================================================

    [Header("Current Skeleton")]
    [SerializeField] private SkeletonID skeletonID;

    [SerializeField] private GameObject skeletonPrefab;

    // ============================================================
    // AVAILABLE ITEMS
    // ============================================================

    [Header("Available Bones")]
    [SerializeField]
    private List<BoneItem> bones =
        new List<BoneItem>();

    [Header("Available Equipment")]
    [SerializeField]
    private List<EquipmentItem> equipment =
        new List<EquipmentItem>();

    // ============================================================
    // CURRENT SELECTION
    // ============================================================

    [Header("Current Bone Selection")]
    [SerializeField] private BoneItem headBone;
    [SerializeField] private BoneItem chestBone;
    [SerializeField] private BoneItem armsBone;
    [SerializeField] private BoneItem legsBone;

    [Header("Current Equipment Selection")]
    [SerializeField] private EquipmentItem headEquipment;
    [SerializeField] private EquipmentItem chestEquipment;
    [SerializeField] private EquipmentItem armsEquipment;
    [SerializeField] private EquipmentItem legsEquipment;
    [SerializeField] private EquipmentItem leftHandEquipment;
    [SerializeField] private EquipmentItem rightHandEquipment;

    // ============================================================
    // SKELETON
    // ============================================================

    public SkeletonID GetSkeletonID()
    {
        return skeletonID;
    }

    public void SetSkeleton(
        SkeletonID newSkeletonID,
        GameObject newSkeletonPrefab)
    {
        skeletonID = newSkeletonID;
        skeletonPrefab = newSkeletonPrefab;

        ClearCurrentLoadout();
    }

    public GameObject GetSkeletonPrefab()
    {
        return skeletonPrefab;
    }

    // ============================================================
    // BONE SELECTION
    // ============================================================

    public void SetBone(
        BoneSlot slot,
        BoneItem bone)
    {
        if (bone == null)
            return;

        if (bone.skeletonID != skeletonID)
            return;

        if (bone.slot != slot)
            return;

        switch (slot)
        {
            case BoneSlot.Head:
                headBone = bone;
                break;

            case BoneSlot.Chest:
                chestBone = bone;
                break;

            case BoneSlot.Arms:
                armsBone = bone;
                break;

            case BoneSlot.Legs:
                legsBone = bone;
                break;
        }
    }

    public BoneItem GetBone(BoneSlot slot)
    {
        switch (slot)
        {
            case BoneSlot.Head:
                return headBone;

            case BoneSlot.Chest:
                return chestBone;

            case BoneSlot.Arms:
                return armsBone;

            case BoneSlot.Legs:
                return legsBone;
        }

        return null;
    }

    // ============================================================
    // EQUIPMENT SELECTION
    // ============================================================

    public void SetEquipment(
        EquipmentSlot slot,
        EquipmentItem item)
    {
        if (item == null)
            return;

        if (item.skeletonID != skeletonID)
            return;

        if (item.slot != slot)
            return;

        switch (slot)
        {
            case EquipmentSlot.Head:
                headEquipment = item;
                break;

            case EquipmentSlot.Chest:
                chestEquipment = item;
                break;

            case EquipmentSlot.Arms:
                armsEquipment = item;
                break;

            case EquipmentSlot.Legs:
                legsEquipment = item;
                break;

            case EquipmentSlot.LeftHand:
                leftHandEquipment = item;
                break;

            case EquipmentSlot.RightHand:
                rightHandEquipment = item;
                break;
        }
    }

    public EquipmentItem GetEquipment(
        EquipmentSlot slot)
    {
        switch (slot)
        {
            case EquipmentSlot.Head:
                return headEquipment;

            case EquipmentSlot.Chest:
                return chestEquipment;

            case EquipmentSlot.Arms:
                return armsEquipment;

            case EquipmentSlot.Legs:
                return legsEquipment;

            case EquipmentSlot.LeftHand:
                return leftHandEquipment;

            case EquipmentSlot.RightHand:
                return rightHandEquipment;
        }

        return null;
    }

    // ============================================================
    // AVAILABLE ITEMS
    // ============================================================

    public List<BoneItem> GetAvailableBones(
        BoneSlot slot)
    {
        List<BoneItem> results =
            new List<BoneItem>();

        foreach (BoneItem bone in bones)
        {
            if (bone == null)
                continue;

            if (bone.skeletonID != skeletonID)
                continue;

            if (bone.slot != slot)
                continue;

            results.Add(bone);
        }

        return results;
    }

    public List<EquipmentItem> GetAvailableEquipment(
        EquipmentSlot slot)
    {
        List<EquipmentItem> results =
            new List<EquipmentItem>();

        foreach (EquipmentItem item in equipment)
        {
            if (item == null)
                continue;

            if (item.skeletonID != skeletonID)
                continue;

            if (item.slot != slot)
                continue;

            results.Add(item);
        }

        return results;
    }

    // ============================================================
    // CLEAR
    // ============================================================

    public void ClearCurrentLoadout()
    {
        headBone = null;
        chestBone = null;
        armsBone = null;
        legsBone = null;

        headEquipment = null;
        chestEquipment = null;
        armsEquipment = null;
        legsEquipment = null;
        leftHandEquipment = null;
        rightHandEquipment = null;
    }
}
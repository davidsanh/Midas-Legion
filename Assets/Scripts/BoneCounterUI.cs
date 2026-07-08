using TMPro;
using UnityEngine;


public class BoneCounterUI : MonoBehaviour
{
    [SerializeField] private TMP_Text boneText;



    private void OnEnable()
    {
        SkeletonPlacementManager.OnBonesChanged += UpdateBones;
    }



    private void OnDisable()
    {
        SkeletonPlacementManager.OnBonesChanged -= UpdateBones;
    }



    private void Start()
    {
        if (SkeletonPlacementManager.Instance != null)
        {
            UpdateBones(SkeletonPlacementManager.Instance.Bones);
        }
    }



    private void UpdateBones(int amount)
    {
        boneText.text = "Bones: " + amount.ToString();
    }
}
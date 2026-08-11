using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class UnitHoverButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Placement")]
    [SerializeField] private PlacementState placementState;

    [Header("Scale")]
    [SerializeField] private float hoverScale = 1.1f;
    [SerializeField] private float scaleSpeed = 12f;

    [Header("Hover Graphic")]
    [SerializeField] private Image buttonImage;
    [SerializeField] private Sprite defaultSprite;
    [SerializeField] private Sprite hoverSprite;

    [Header("Availability")]
    [SerializeField] private int boneCost;
    [SerializeField] private GameObject availableObject;
    [SerializeField] private GameObject unavailableObject;

    [Header("Tooltip")]
    public bool hasTooltip;

    private Vector3 defaultScale;
    private Vector3 targetScale;

    private bool isHovered;

    private void Awake()
    {
        defaultScale = transform.localScale;
        targetScale = defaultScale;

        if (buttonImage != null && defaultSprite == null)
        {
            defaultSprite = buttonImage.sprite;
        }
    }

    private void OnEnable()
    {
        SkeletonPlacementManager.OnBonesChanged += UpdateAvailability;

        if (SkeletonPlacementManager.Instance != null)
        {
            UpdateAvailability(SkeletonPlacementManager.Instance.Bones);
        }
    }

    private void OnDisable()
    {
        SkeletonPlacementManager.OnBonesChanged -= UpdateAvailability;
    }

    private void UpdateAvailability(int currentBones)
    {
        if (SkeletonPlacementManager.Instance == null)
            return;

        int cost = SkeletonPlacementManager.Instance.GetCost(placementState);

        bool canAfford = currentBones >= cost;

        if (availableObject != null)
            availableObject.SetActive(canAfford);

        if (unavailableObject != null)
            unavailableObject.SetActive(!canAfford);
    }

    private void Update()
    {
        bool isSelected =
            SkeletonPlacementManager.Instance != null &&
            SkeletonPlacementManager.Instance.CurrentState == placementState;

        bool active = isHovered || isSelected;


        targetScale =
            active
            ? defaultScale * hoverScale
            : defaultScale;


        transform.localScale = Vector3.Lerp(
            transform.localScale,
            targetScale,
            Time.unscaledDeltaTime * scaleSpeed
        );


        UpdateGraphic(active);
    }


    private void UpdateGraphic(bool active)
    {
        if (buttonImage == null)
            return;


        if (active && hoverSprite != null)
        {
            if (buttonImage.sprite != hoverSprite)
                buttonImage.sprite = hoverSprite;
        }
        else if (!active && defaultSprite != null)
        {
            if (buttonImage.sprite != defaultSprite)
                buttonImage.sprite = defaultSprite;
        }
    }


    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;


        if (hasTooltip &&
            PlacementUIManager.Instance != null)
        {
            PlacementUIManager.Instance.ShowPlacement(placementState);
        }
    }


    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;


        if (hasTooltip &&
            PlacementUIManager.Instance != null &&
            SkeletonPlacementManager.Instance != null &&
            SkeletonPlacementManager.Instance.CurrentState == PlacementState.None)
        {
            PlacementUIManager.Instance.HidePlacementUI();
        }
    }


    public void StartPlacement()
    {
        if (SkeletonPlacementManager.Instance == null)
            return;


        SkeletonPlacementManager.Instance.StartPlacement(placementState);
    }

    public PlacementState GetPlacementState()
    {
        return placementState;
    }
}
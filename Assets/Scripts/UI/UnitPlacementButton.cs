using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class UnitPlacementButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Placement")]
    [SerializeField] private PlacementState unit = PlacementState.PlacingBoneguard;

    [Header("Highlight")]
    [SerializeField] private CanvasGroup highlightedCanvasGroup;
    [SerializeField, Min(0.01f)] private float fadeSpeed = 8f;

    private Button button;
    private bool hovered;

    private bool IsSelected => SkeletonPlacementManager.Instance != null &&
        unit != PlacementState.None &&
        SkeletonPlacementManager.Instance.CurrentState == unit;

    private void Awake()
    {
        button = GetComponent<Button>();
        if (highlightedCanvasGroup != null)
            highlightedCanvasGroup.alpha = IsSelected ? 1f : 0f;
    }

    private void OnEnable()
    {
        button.onClick.AddListener(SelectUnit);
        if (highlightedCanvasGroup != null)
            highlightedCanvasGroup.alpha = IsSelected ? 1f : 0f;
    }

    private void OnDisable()
    {
        button.onClick.RemoveListener(SelectUnit);
        hovered = false;
        if (highlightedCanvasGroup != null)
            highlightedCanvasGroup.alpha = 0f;
    }

    private void Update()
    {
        if (highlightedCanvasGroup == null)
            return;

        if (IsSelected)
        {
            highlightedCanvasGroup.alpha = 1f;
            return;
        }

        float target = hovered && button.IsInteractable() ? 1f : 0f;
        highlightedCanvasGroup.alpha = Mathf.MoveTowards(
            highlightedCanvasGroup.alpha, target, fadeSpeed * Time.unscaledDeltaTime);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        hovered = true;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        hovered = false;
    }

    public void SelectUnit()
    {
        if (!button.IsInteractable() || unit == PlacementState.None ||
            SkeletonPlacementManager.Instance == null)
            return;

        SkeletonPlacementManager.Instance.StartPlacement(unit);
        if (IsSelected && highlightedCanvasGroup != null)
            highlightedCanvasGroup.alpha = 1f;
    }
}
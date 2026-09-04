using UnityEngine;
using UnityEngine.EventSystems;

public class UIHoverFollower : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Hover UI")]
    [SerializeField] private GameObject hoverUI;

    [Header("Mouse Offset")]
    [SerializeField] private Vector2 pivotOffset = new Vector2(20f, 20f);

    private RectTransform hoverRect;

    private void Awake()
    {
        if (hoverUI != null)
        {
            hoverRect = hoverUI.GetComponent<RectTransform>();
            hoverUI.SetActive(false);
        }
    }

    private void Update()
    {
        if (hoverUI != null && hoverUI.activeSelf)
        {
            UpdatePosition();
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        hoverUI.SetActive(true);
        UpdatePosition();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        hoverUI.SetActive(false);
    }

    private void OnDisable()
    {
        if (hoverUI != null)
        {
            hoverUI.SetActive(false);
        }
    }

    private void UpdatePosition()
    {
        hoverRect.position = (Vector3)Input.mousePosition + (Vector3)pivotOffset;
    }
}
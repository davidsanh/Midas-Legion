using UnityEngine;
using UnityEngine.EventSystems;

public class UIHoverPopup : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Popup UI Element")]
    [SerializeField] private GameObject popup;

    private void Awake()
    {
        HidePopup();
    }

    private void OnDisable()
    {
        HidePopup();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        ShowPopup();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        HidePopup();
    }

    private void ShowPopup()
    {
        if (popup != null)
            popup.SetActive(true);
    }

    private void HidePopup()
    {
        if (popup != null)
            popup.SetActive(false);
    }
}
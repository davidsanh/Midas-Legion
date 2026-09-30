using UnityEngine;
using UnityEngine.UI;

public class UIScrollButtons : MonoBehaviour
{
    // ============================================================
    // REFERENCES
    // ============================================================

    [Header("References")]
    [SerializeField] private ScrollRect scrollRect;


    // ============================================================
    // SETTINGS
    // ============================================================

    [Header("Scroll Settings")]
    [SerializeField] private float scrollAmount = 0.2f;


    // ============================================================
    // SCROLL UP
    // ============================================================

    public void ScrollUp()
    {
        if (scrollRect == null)
            return;

        float currentPosition = scrollRect.verticalNormalizedPosition;

        float newPosition = currentPosition + scrollAmount;

        scrollRect.verticalNormalizedPosition = Mathf.Clamp01(newPosition);
    }


    // ============================================================
    // SCROLL DOWN
    // ============================================================

    public void ScrollDown()
    {
        if (scrollRect == null)
            return;

        float currentPosition = scrollRect.verticalNormalizedPosition;

        float newPosition = currentPosition - scrollAmount;

        scrollRect.verticalNormalizedPosition = Mathf.Clamp01(newPosition);
    }
}
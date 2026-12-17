using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public sealed class GamePopup : MonoBehaviour
{
    [SerializeField] private Button defaultButton;
    private GameObject previousSelection;

    public void Show()
    {
        previousSelection = EventSystem.current?.currentSelectedGameObject;
        transform.SetAsLastSibling();
        gameObject.SetActive(true);
        // A UI click opens the popup on release. Clear focus behind the modal.
        if (Mouse.current?.leftButton.wasReleasedThisFrame == true)
            EventSystem.current?.SetSelectedGameObject(null);
        else if (defaultButton != null)
            defaultButton.Select();
    }

    private void LateUpdate()
    {
        var events = EventSystem.current;
        if (events == null || defaultButton == null ||
            events.currentInputModule is not InputSystemUIInputModule input)
            return;

        var selected = events.currentSelectedGameObject;
        if (selected != null && !selected.transform.IsChildOf(transform))
            return;

        // Restore focus after UI processing so the first navigation input only focuses.
        if (input.move?.action?.WasPerformedThisFrame() == true ||
            input.submit?.action?.WasPressedThisFrame() == true)
        {
            if (selected == null)
                defaultButton.Select();
        }
        else if (selected != null && Mouse.current is Mouse mouse &&
                 mouse.delta.ReadValue() != Vector2.zero)
            events.SetSelectedGameObject(null);
    }

    public void Hide()
    {
        var eventSystem = EventSystem.current;
        if (eventSystem != null && eventSystem.currentSelectedGameObject != null &&
            eventSystem.currentSelectedGameObject.transform.IsChildOf(transform))
            eventSystem.SetSelectedGameObject(previousSelection != null && previousSelection.activeInHierarchy
                ? previousSelection : null);

        previousSelection = null;
        gameObject.SetActive(false);
    }
}

using UnityEngine;
using UnityEngine.EventSystems;

public class UI3DPreviewRotate : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler,
    IPointerDownHandler,
    IPointerUpHandler,
    IDragHandler
{
    [Header("References")]
    [SerializeField] private UnitPreviewControls unitPreviewControls;

    [Header("Mouse Drag")]
    [SerializeField] private float dragRotationSpeed = 0.2f;

    [Header("Arrow Keys")]
    [SerializeField] private float keyboardRotationSpeed = 100f;

    [Header("Button Rotation")]
    [SerializeField] private float buttonRotationAmount = 30f;

    [Header("Scroll Wheel")]
    [SerializeField] private float scrollRotationSpeed = 20f;

    private bool isHovering;
    private bool isDragging;

    private Transform previewModel;

    private void Awake()
    {
        if (unitPreviewControls != null)
        {
            previewModel = unitPreviewControls.GetPreviewModel();
        }
    }

    private void Update()
    {
        if (previewModel == null)
            return;

        if (!isHovering)
            return;

        // --------------------------------------------------------
        // ARROW KEYS
        // --------------------------------------------------------

        float keyboardInput = 0f;

        if (Input.GetKey(KeyCode.LeftArrow))
            keyboardInput += 1f;

        if (Input.GetKey(KeyCode.RightArrow))
            keyboardInput -= 1f;

        if (keyboardInput != 0f)
        {
            Rotate(
                keyboardInput *
                keyboardRotationSpeed *
                Time.deltaTime
            );
        }

        // --------------------------------------------------------
        // SCROLL WHEEL
        // --------------------------------------------------------

        float scroll = Input.mouseScrollDelta.y;

        if (Mathf.Abs(scroll) > 0.01f)
        {
            Rotate(scroll * scrollRotationSpeed);
        }
    }

    // ============================================================
    // BUTTON ARROWS
    // ============================================================

    public void RotateLeft()
    {
        if (previewModel == null)
            return;

        Rotate(buttonRotationAmount);
    }

    public void RotateRight()
    {
        if (previewModel == null)
            return;

        Rotate(-buttonRotationAmount);
    }

    // ============================================================
    // MOUSE DRAG
    // ============================================================

    public void OnPointerDown(PointerEventData eventData)
    {
        if (previewModel == null)
            return;

        isDragging = true;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        isDragging = false;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!isDragging || previewModel == null)
            return;

        float rotation =
            -eventData.delta.x * dragRotationSpeed;

        Rotate(rotation);
    }

    // ============================================================
    // HOVER
    // ============================================================

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovering = true;

        if (unitPreviewControls != null)
            unitPreviewControls.FadeGoldIn();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovering = false;
        isDragging = false;

        if (unitPreviewControls != null)
            unitPreviewControls.FadeGoldOut();
    }

    // ============================================================
    // ROTATION
    // ============================================================

    private void Rotate(float amount)
    {
        previewModel.Rotate(
            Vector3.up,
            amount,
            Space.World
        );
    }
}
using UnityEngine;
using UnityEngine.InputSystem;


public class SelectionManager : MonoBehaviour
{
    public static SelectionManager Instance { get; private set; }

    [Header("Drag Settings")]
    [SerializeField] private float dragDelay = 0.25f;
    [SerializeField] private float dragDistance = 10f;
    [SerializeField] private LayerMask groundLayer;


    private float dragTimer;
    private Vector2 clickStartPosition;

    private bool waitingForDrag;

    private GameInput input;


    private Selectable currentHovered;
    private Selectable currentSelected;


    private SkeletonControls draggedSkeleton;


    private bool isDragging;



    public bool SelectionEnabled { get; private set; } = true;



    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }


        Instance = this;


        input = new GameInput();
    }



    private void OnEnable()
    {
        input.RTS.Enable();


        input.RTS.Click.started += StartClick;
        input.RTS.Click.canceled += EndClick;
    }



    private void OnDisable()
    {
        input.RTS.Click.started -= StartClick;
        input.RTS.Click.canceled -= EndClick;


        input.RTS.Disable();
    }



    private void Update()
    {
        if (!SelectionEnabled)
            return;


        HandleHover();


        if (waitingForDrag &&
            GameStateManager.Instance.CurrentState == GameState.Preparation)
        {
            CheckForDragStart();
        }


        if (isDragging &&
            GameStateManager.Instance.CurrentState == GameState.Preparation)
        {
            HandleSkeletonDrag();
        }
    }



    #region Selection Control


    public void DisableSelection()
    {
        SelectionEnabled = false;


        ClearHover();
    }



    public void EnableSelection()
    {
        SelectionEnabled = true;
    }



    #endregion



    #region Hover


    private void HandleHover()
    {
        Selectable hovered = GetSelectableUnderMouse();


        if (hovered == currentHovered)
            return;


        ClearHover();


        currentHovered = hovered;


        if (currentHovered != null &&
            currentHovered != currentSelected)
        {
            currentHovered.OnHoverEnter();
        }
    }



    private void ClearHover()
    {
        if (currentHovered != null)
        {
            currentHovered.OnHoverExit();
        }


        currentHovered = null;
    }


    #endregion



    #region Clicking


    private void StartClick(InputAction.CallbackContext context)
    {
        if (!SelectionEnabled)
            return;


        Selectable selectable = GetSelectableUnderMouse();


        if (selectable != null)
        {
            Select(selectable);


            SkeletonControls skeleton =
                selectable.GetComponentInParent<SkeletonControls>();


            if (skeleton != null &&
                GameStateManager.Instance.CurrentState == GameState.Preparation)
            {
                draggedSkeleton = skeleton;

                waitingForDrag = true;

                dragTimer = 0f;

                clickStartPosition =
                    input.RTS.Point.ReadValue<Vector2>();
            }


            return;
        }


        Deselect();
    }



    private void EndClick(InputAction.CallbackContext context)
    {
        isDragging = false;

        waitingForDrag = false;

        draggedSkeleton = null;
    }

    private void CheckForDragStart()
    {
        dragTimer += Time.deltaTime;


        Vector2 currentMouse =
            input.RTS.Point.ReadValue<Vector2>();


        float distance =
            Vector2.Distance(
                clickStartPosition,
                currentMouse);



        if (dragTimer >= dragDelay &&
            distance >= dragDistance)
        {
            isDragging = true;

            waitingForDrag = false;
        }
    }



    #endregion



    #region Dragging


    private void HandleSkeletonDrag()
    {
        if (draggedSkeleton == null)
            return;



        Ray ray =
            Camera.main.ScreenPointToRay(
                input.RTS.Point.ReadValue<Vector2>());



        if (Physics.Raycast(
            ray,
            out RaycastHit hit,
            500f,
            groundLayer))
        {
            Quaternion rotation =
                SkeletonPlacementManager.Instance.GetObjectiveRotation(hit.point);


            draggedSkeleton.TeleportDuringPreparation(
                hit.point,
                rotation
            );
        }
    }



    #endregion



    #region Selection


    private void Select(Selectable selectable)
    {
        if (currentSelected == selectable)
            return;



        if (currentSelected != null)
        {
            currentSelected.OnDeselected();
        }



        currentSelected = selectable;


        currentSelected.OnSelected();


    }



    private void Deselect()
    {
        if (currentSelected == null)
            return;



        currentSelected.OnDeselected();


        currentSelected = null;



      //  if (UnitUIManager.Instance != null)
     //   {
     //       UnitUIManager.Instance.HideAllPanels();
      //  }
    }



    #endregion



    #region Helpers


    private Selectable GetSelectableUnderMouse()
    {
        Vector2 mousePosition =
            input.RTS.Point.ReadValue<Vector2>();


        Ray ray =
            Camera.main.ScreenPointToRay(mousePosition);



        if (Physics.Raycast(ray, out RaycastHit hit))
        {
            return hit.collider.GetComponentInParent<Selectable>();
        }


        return null;
    }



    #endregion
}
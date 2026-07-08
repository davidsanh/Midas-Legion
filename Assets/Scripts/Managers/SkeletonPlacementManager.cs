using System;
using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections.Generic;
using UnityEngine.InputSystem;

public enum PlacementState
{
    None,
    PlacingBoneguard
}


public class SkeletonPlacementManager : MonoBehaviour
{
    public static SkeletonPlacementManager Instance { get; private set; }


    private bool canPlace = true;

    [Header("Placement")]
    [SerializeField] private LayerMask placementMask;
    [SerializeField] private LayerMask groundMask;


    [Header("Prefabs")]
    [SerializeField] private GameObject boneguardPrefab;


    [Header("Ghost Colors")]
    [SerializeField] private Color validPlacementColor = Color.green;
    [SerializeField] private Color invalidPlacementColor = Color.red;


    [Header("Resources")]
    [SerializeField] private int bones = 100;
    [SerializeField] private int boneguardCost = 10;


    public int Bones => bones;

    public static event Action<int> OnBonesChanged;


    private GameObject currentGhost;

    private Renderer[] ghostRenderers;


    public PlacementState CurrentState { get; private set; }


    private GameInput input;

    private void OnEnable()
    {
        input.RTS.Enable();

        input.RTS.Click.performed += PlaceSkeleton;
        input.RTS.Cancel.performed += CancelPlacement;

        GameStateManager.OnGameStateChanged += OnGameStateChanged;
    }


    private void OnDisable()
    {
        input.RTS.Click.performed -= PlaceSkeleton;
        input.RTS.Cancel.performed -= CancelPlacement;

        GameStateManager.OnGameStateChanged -= OnGameStateChanged;

        input.RTS.Disable();
    }


    private void OnGameStateChanged(GameState state)
    {
        if (state != GameState.Preparation)
        {
            CancelCurrentPlacement();
        }
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }


        Instance = this;


        input = new GameInput();


        OnBonesChanged?.Invoke(bones);
    }



    private void Update()
    {
        if (CurrentState != PlacementState.PlacingBoneguard)
            return;


        UpdateGhostPosition();
    }



    #region Placement Mode


    public void StartBoneguardPlacement()
    {
        if (GameStateManager.Instance.CurrentState != GameState.Preparation)
            return;


        if (CurrentState == PlacementState.PlacingBoneguard)
            return;


        CurrentState = PlacementState.PlacingBoneguard;


        SelectionManager.Instance.DisableSelection();


        PlacementUIManager.Instance.ShowBoneguardPlacement();


        CreateGhost();


    }



    public void CancelCurrentPlacement()
    {
        CurrentState = PlacementState.None;

        DestroyGhost();

        SelectionManager.Instance.EnableSelection();


        if (PlacementUIManager.Instance != null)
        {
            PlacementUIManager.Instance.HidePlacementUI();
        }
    }



    #endregion



    #region Ghost


    private void CreateGhost()
    {
        DestroyGhost();


        if (boneguardPrefab == null)
        {
            Debug.LogWarning("Missing Boneguard Prefab");
            return;
        }


        currentGhost = Instantiate(boneguardPrefab);


        ghostRenderers = currentGhost.GetComponentsInChildren<Renderer>();


        UpdateGhostMaterial();
    }



    private void DestroyGhost()
    {
        if (currentGhost != null)
        {
            Destroy(currentGhost);
            currentGhost = null;
            ghostRenderers = null;
        }
    }



    private void UpdateGhostPosition()
    {
        if (currentGhost == null)
            return;


        if (IsPointerOverUI())
        {
            currentGhost.SetActive(false);
            return;
        }


        currentGhost.SetActive(true);


        Vector2 mousePosition = input.RTS.Point.ReadValue<Vector2>();

        Ray ray = Camera.main.ScreenPointToRay(mousePosition);


        if (Physics.Raycast(ray, out RaycastHit hit, Mathf.Infinity, groundMask))
        {
            currentGhost.transform.position = hit.point;
            currentGhost.transform.rotation = GetObjectiveRotation(hit.point);
        }


        CheckPlacement();
    }



    private void CheckPlacement()
    {
        Collider myCollider = currentGhost.GetComponent<Collider>();


        if (myCollider == null)
        {
            canPlace = false;
            UpdateGhostMaterial();
            return;
        }



        Collider[] hits = Physics.OverlapBox(
            myCollider.bounds.center,
            myCollider.bounds.extents,
            currentGhost.transform.rotation,
            placementMask);



        canPlace = true;



        foreach (Collider hit in hits)
        {
            // Ignore itself
            if (hit == myCollider)
                continue;


            canPlace = false;
            break;
        }


        UpdateGhostMaterial();


    }



    private void UpdateGhostMaterial()
    {
        if (ghostRenderers == null)
            return;


        Color color = canPlace
            ? validPlacementColor
            : invalidPlacementColor;


        foreach (Renderer renderer in ghostRenderers)
        {
            renderer.material.color = color;
        }
    }


    #endregion



    #region Spawn


    private void PlaceSkeleton(InputAction.CallbackContext context)
    {
        if (CurrentState != PlacementState.PlacingBoneguard)
            return;


        // Ignore clicks on UI
        if (IsPointerOverUI())
            return;


        if (!canPlace)
            return;


        if (bones < boneguardCost)
        {
            return;
        }



        Vector2 mousePosition = input.RTS.Point.ReadValue<Vector2>();


        Ray ray = Camera.main.ScreenPointToRay(mousePosition);



        if (Physics.Raycast(ray, out RaycastHit hit, Mathf.Infinity, groundMask))
        {
            bones -= boneguardCost;


            OnBonesChanged?.Invoke(bones);



            Quaternion rotation = GetObjectiveRotation(hit.point);


            GameObject unit =
                Instantiate(
                    boneguardPrefab,
                    hit.point,
                    rotation
                );


            Skeleton skeleton =
                unit.GetComponent<Skeleton>();


            if (skeleton != null)
            {
                skeleton.SetPreparationMode(true);
            }


        }
    }

    public Quaternion GetObjectiveRotation(Vector3 spawnPosition)
    {
        if (GameStateManager.Instance == null ||
            GameStateManager.Instance.objectivePoint == null)
        {
            return Quaternion.identity;
        }


        Vector3 direction =
            GameStateManager.Instance.objectivePoint.position - spawnPosition;


        // Ignore height difference
        direction.y = 0;


        if (direction == Vector3.zero)
            return Quaternion.identity;


        return Quaternion.LookRotation(direction);
    }

    private bool IsPointerOverUI()
    {
        if (EventSystem.current == null)
            return false;


        PointerEventData pointerData = new PointerEventData(EventSystem.current)
        {
            position = input.RTS.Point.ReadValue<Vector2>()
        };


        List<RaycastResult> results = new List<RaycastResult>();

        EventSystem.current.RaycastAll(pointerData, results);


        return results.Count > 0;
    }

    #endregion



    #region Input


    private void CancelPlacement(InputAction.CallbackContext context)
    {
        CancelCurrentPlacement();
    }


    #endregion
}
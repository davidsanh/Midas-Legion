using System;
using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections.Generic;
using UnityEngine.InputSystem;

public enum PlacementState
{
    None,
    PlacingBoneguard,
    PlacingGravebow,
    PlacingSoulweaver
}

public class SkeletonPlacementManager : MonoBehaviour
{
    public static SkeletonPlacementManager Instance { get; private set; }

    // ============================================================
    // STATE
    // ============================================================

    private bool canPlace = true;
    private bool hasEnoughBones = true;
    private bool validPosition = true;
    private bool onPlayableArea = true;


    // ============================================================
    // PLACEMENT
    // ============================================================

    [Header("Placement")]
    [SerializeField] private LayerMask placementMask;
    [SerializeField] private LayerMask groundMask;

    [Header("Playable Area")]
    [Tooltip("Minimum vertex color R value required to place units.")]
    [SerializeField, Range(0f, 1f)]
    private float playableThreshold = 0.5f;


    // ============================================================
    // SKELETON PREFABS
    // ============================================================

    [Header("Skeleton Prefabs")]
    [SerializeField] private GameObject boneguardPrefab;
    [SerializeField] private GameObject gravebowPrefab;
    [SerializeField] private GameObject soulweaverPrefab;


    // ============================================================
    // GHOST COLORS
    // ============================================================

    [Header("Ghost Colors")]
    [SerializeField] private Color validPlacementColor = Color.green;
    [SerializeField] private Color invalidPlacementColor = Color.red;


    // ============================================================
    // RESOURCES
    // ============================================================

    [Header("Resources")]
    [SerializeField] private int bones = 0;
    [SerializeField] private int boneguardCost = 2;
    [SerializeField] private int gravebowCost = 2;
    [SerializeField] private int soulweaverCost = 2;

    public int Bones => bones;

    public static event Action<int> OnBonesChanged;


    // ============================================================
    // GHOST
    // ============================================================

    private GameObject currentGhost;
    private Renderer[] ghostRenderers;


    // ============================================================
    // STATE
    // ============================================================

    public PlacementState CurrentState { get; private set; }

    private PlayerCamera cam;
    private GameInput input;


    // ============================================================
    // UNITY
    // ============================================================

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        cam = Camera.main.transform.parent.parent.GetComponent<PlayerCamera>();

        Instance = this;

        input = new GameInput();

        OnBonesChanged?.Invoke(bones);
    }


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


    private void Update()
    {
        if (CurrentState == PlacementState.None)
            return;

        UpdateGhostPosition();
    }


    // ============================================================
    // PLACEMENT MODE
    // ============================================================

    public void StartPlacement(PlacementState placementState)
    {
        if (GameStateManager.Instance.CurrentState != GameState.Preparation)
            return;

        if (CurrentState == placementState)
            return;

        CurrentState = placementState;

        SelectionManager.Instance.DisableSelection();

        PlacementUIManager.Instance.ShowPlacement(CurrentState);

        CreateGhost();
    }


    public void CancelCurrentPlacement()
    {
        CurrentState = PlacementState.None;

        DestroyGhost();

        SelectionManager.Instance.EnableSelection();

        if (PlacementUIManager.Instance != null)
            PlacementUIManager.Instance.HidePlacementUI();
    }


    // ============================================================
    // GHOST
    // ============================================================

    private void CreateGhost()
    {
        DestroyGhost();

        GameObject prefab = GetSelectedPrefab();

        if (prefab == null)
        {
            Debug.LogWarning("Missing skeleton prefab for " + CurrentState);
            return;
        }

        currentGhost = Instantiate(prefab);

        ghostRenderers =
            currentGhost.GetComponentsInChildren<Renderer>();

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


        // --------------------------------------------------------
        // UI
        // --------------------------------------------------------

        if (IsPointerOverUI())
        {
            currentGhost.SetActive(false);
            return;
        }

        currentGhost.SetActive(true);


        // --------------------------------------------------------
        // Ground Raycast
        // --------------------------------------------------------

        Vector2 mousePosition =
            input.RTS.Point.ReadValue<Vector2>();

        Ray ray =
            Camera.main.ScreenPointToRay(mousePosition);


        if (Physics.Raycast(
            ray,
            out RaycastHit hit,
            Mathf.Infinity,
            groundMask))
        {
            Vector3 pos = hit.point;

            pos.y += 0.01f;

            currentGhost.transform.position = pos;

            currentGhost.transform.rotation =
                GetObjectiveRotation(hit.point);


            // ----------------------------------------------------
            // PLAYABLE AREA
            // ----------------------------------------------------

            onPlayableArea =
                IsPlayableArea(hit);


            // ----------------------------------------------------
            // OTHER PLACEMENT VALIDATION
            // ----------------------------------------------------

            CheckPlacement();
        }
        else
        {
            onPlayableArea = false;

            CheckPlacement();
        }
    }


    // ============================================================
    // PLAYABLE AREA
    // ============================================================

    private bool IsPlayableArea(RaycastHit hit)
    {
        MeshCollider meshCollider =
            hit.collider as MeshCollider;

        if (meshCollider == null)
        {
            Debug.LogWarning(
                "Ground collider is not a MeshCollider. " +
                "Playable area detection requires a MeshCollider."
            );

            return false;
        }


        Mesh mesh = meshCollider.sharedMesh;

        if (mesh == null)
            return false;


        Color[] colors = mesh.colors;

        if (colors == null || colors.Length == 0)
        {
            Debug.LogWarning(
                "Ground mesh has no vertex colors."
            );

            return false;
        }


        int triangleIndex =
            hit.triangleIndex;

        int triangleStart =
            triangleIndex * 3;


        int[] triangles =
            mesh.triangles;


        if (triangleStart + 2 >= triangles.Length)
            return false;


        int vertexA =
            triangles[triangleStart];

        int vertexB =
            triangles[triangleStart + 1];

        int vertexC =
            triangles[triangleStart + 2];


        if (vertexA >= colors.Length ||
            vertexB >= colors.Length ||
            vertexC >= colors.Length)
        {
            return false;
        }


        // --------------------------------------------------------
        // Interpolate the vertex colors using the hit barycentric
        // coordinates.
        // --------------------------------------------------------

        Color colorA = colors[vertexA];
        Color colorB = colors[vertexB];
        Color colorC = colors[vertexC];


        Color interpolatedColor =
            colorA * hit.barycentricCoordinate.x +
            colorB * hit.barycentricCoordinate.y +
            colorC * hit.barycentricCoordinate.z;


        float playableValue =
            interpolatedColor.r;


        return playableValue <= playableThreshold;
    }


    // ============================================================
    // PLACEMENT VALIDATION
    // ============================================================

    private void CheckPlacement()
    {
        if (currentGhost == null)
            return;


        hasEnoughBones =
            bones >= GetCost(CurrentState);


        // Start with the playable-area test.
        validPosition =
            onPlayableArea;


        // --------------------------------------------------------
        // Check for collisions with other placement objects.
        // --------------------------------------------------------

        Collider myCollider =
            currentGhost.GetComponent<Collider>();


        if (myCollider == null)
        {
            validPosition = false;
        }
        else
        {
            Collider[] hits =
                Physics.OverlapBox(
                    myCollider.bounds.center,
                    myCollider.bounds.extents,
                    currentGhost.transform.rotation,
                    placementMask
                );


            foreach (Collider hit in hits)
            {
                if (hit == myCollider)
                    continue;


                validPosition = false;
                break;
            }
        }


        // --------------------------------------------------------
        // Final placement state
        // --------------------------------------------------------

        canPlace =
            hasEnoughBones &&
            validPosition;


        UpdateGhostMaterial();
    }


    private void UpdateGhostMaterial()
    {
        if (ghostRenderers == null)
            return;


        Color color =
            canPlace
            ? validPlacementColor
            : invalidPlacementColor;


        foreach (Renderer renderer in ghostRenderers)
        {
            renderer.material.color = color;
        }
    }


    // ============================================================
    // SPAWN
    // ============================================================

    private void PlaceSkeleton(
        InputAction.CallbackContext context)
    {
        if (CurrentState == PlacementState.None)
            return;

        if (IsPointerOverUI())
            return;


        if (!canPlace)
        {
            if (!hasEnoughBones)
            {
                PlacementUIManager.Instance
                    .ShowNotEnoughBones();
            }
            else if (!validPosition)
            {
                PlacementUIManager.Instance
                    .ShowInvalidPlacement();
            }

            return;
        }


        Vector2 mousePosition =
            input.RTS.Point.ReadValue<Vector2>();


        Ray ray =
            Camera.main.ScreenPointToRay(mousePosition);


        if (Physics.Raycast(
            ray,
            out RaycastHit hit,
            Mathf.Infinity,
            groundMask))
        {
            int cost =
                GetCost(CurrentState);


            bones -= cost;

            OnBonesChanged?.Invoke(bones);


            PlacementUIManager.Instance
                .ShowSkeletonCreated(
                    CurrentState.ToString()
                        .Replace("Placing", ""),
                    cost
                );


            GameObject prefab =
                GetSelectedPrefab();


            if (prefab == null)
                return;


            GameObject unit =
                Instantiate(
                    prefab,
                    hit.point,
                    GetObjectiveRotation(hit.point)
                );


            SkeletonControls skeleton =
                unit.GetComponent<SkeletonControls>();


            if (skeleton != null)
            {
                skeleton.SetPreparationMode(true);
            }
        }


        cam.ShakeCamera(0.2f, 0.15f);
    }


    private GameObject GetSelectedPrefab()
    {
        switch (CurrentState)
        {
            case PlacementState.PlacingBoneguard:
                return boneguardPrefab;

            case PlacementState.PlacingGravebow:
                return gravebowPrefab;

            case PlacementState.PlacingSoulweaver:
                return soulweaverPrefab;
        }

        return null;
    }


    public Quaternion GetObjectiveRotation(
        Vector3 spawnPosition)
    {
        if (GameStateManager.Instance == null ||
            GameStateManager.Instance.objectivePoint == null)
        {
            return Quaternion.identity;
        }


        Vector3 direction =
            GameStateManager.Instance
                .objectivePoint.position -
            spawnPosition;


        direction.y = 0;


        if (direction == Vector3.zero)
            return Quaternion.identity;


        return Quaternion.LookRotation(direction);
    }


    // ============================================================
    // UTILITY
    // ============================================================

    public int GetCost(PlacementState state)
    {
        switch (state)
        {
            case PlacementState.PlacingBoneguard:
                return boneguardCost;

            case PlacementState.PlacingGravebow:
                return gravebowCost;

            case PlacementState.PlacingSoulweaver:
                return soulweaverCost;
        }

        return 0;
    }


    private bool IsPointerOverUI()
    {
        if (EventSystem.current == null)
            return false;


        PointerEventData pointerData =
            new PointerEventData(EventSystem.current)
            {
                position =
                    input.RTS.Point.ReadValue<Vector2>()
            };


        List<RaycastResult> results =
            new List<RaycastResult>();


        EventSystem.current.RaycastAll(
            pointerData,
            results
        );


        return results.Count > 0;
    }


    // ============================================================
    // INPUT
    // ============================================================

    private void CancelPlacement(
        InputAction.CallbackContext context)
    {
        CancelCurrentPlacement();
    }
}
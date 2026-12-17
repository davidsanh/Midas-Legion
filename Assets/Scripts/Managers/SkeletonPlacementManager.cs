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

public enum PlacementPhase
{
    None,
    Positioning,
    Aiming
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
    private TerrainCollider placementTerrain;

    // Whether the current aiming ray hits tagged ground.
    private bool validAimTarget = false;

    public PlacementState CurrentState { get; private set; }

    public PlacementPhase CurrentPhase { get; private set; }


    // ============================================================
    // PLACEMENT
    // ============================================================

    private int groundMask;

    [Header("Placement")]

    [Tooltip("Small delay after each placement click to prevent accidental double-clicks.")]
    [SerializeField, Min(0f)]
    private float clickSafetyDelay = 0.2f;

    private float clickCooldownTimer;

    [Tooltip("Hold the placement button this long to aim before releasing to place.")]
    [SerializeField, Min(0f)] private float rotationHoldDelay = 0.2f;
    private bool placementPressPending;
    private float placementPressTime;


    // ============================================================
    // GHOST ROTATION
    // ============================================================

    [Header("Ghost Rotation")]

    [Tooltip("Rotation offset used while positioning the ghost.")]
    [SerializeField]
    private Vector3 ghostRotationOffset;


    // ============================================================
    // SKELETON PREFABS
    // ============================================================

    [Header("Skeleton Prefabs")]

    [SerializeField]
    private GameObject boneguardPrefab;

    [SerializeField]
    private GameObject gravebowPrefab;

    [SerializeField]
    private GameObject soulweaverPrefab;


    // ============================================================
    // GHOST COLORS
    // ============================================================

    [Header("Ghost Colors")]

    [SerializeField]
    private Color validPlacementColor = Color.green;

    [SerializeField]
    private Color invalidPlacementColor = Color.red;


    // ============================================================
    // RESOURCES
    // ============================================================

    [Header("Resources")]

    [SerializeField]
    private int bones = 0;

    [SerializeField]
    private int boneguardCost = 2;

    [SerializeField]
    private int gravebowCost = 2;

    [SerializeField]
    private int soulweaverCost = 2;

    public int Bones => bones;

    public static event Action<int> OnBonesChanged;


    // ============================================================
    // GHOST
    // ============================================================

    private GameObject currentGhost;

    private Renderer[] ghostRenderers;
    private MeshRenderer facingArrowRenderer;

    private Vector3 lockedGhostPosition;

    private Quaternion lockedGhostRotation;
    private Quaternion lastPlacedRotation;
    private bool hasLastPlacedRotation;


    // ============================================================
    // GHOST SHADER
    // ============================================================

    // IMPORTANT:
    // This belongs ONLY to the skeleton's custom shader.
    private static readonly int GoldColorProperty =
        Shader.PropertyToID("_GoldColor");

    private MaterialPropertyBlock ghostPropertyBlock;
    private static readonly int BaseColorProperty = Shader.PropertyToID("_BaseColor");


    // ============================================================
    // REFERENCES
    // ============================================================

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


        cam =
            Camera.main.transform
                .parent
                .parent
                .GetComponent<PlayerCamera>();


        groundMask = LayerMask.GetMask("Ground");
        Instance = this;


        input =
            new GameInput();


        OnBonesChanged?.Invoke(bones);
    }


    private void OnEnable()
    {
        input.RTS.Enable();


        input.RTS.Cancel.performed += CancelPlacement;

        GameStateManager.OnGameStateChanged +=
            OnGameStateChanged;
    }


    private void OnDisable()
    {
        ResetPlacementPress();

        input.RTS.Cancel.performed -= CancelPlacement;

        GameStateManager.OnGameStateChanged -=
            OnGameStateChanged;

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
        // --------------------------------------------------------
        // CLICK SAFETY DELAY
        // --------------------------------------------------------

        if (clickCooldownTimer > 0f)
        {
            clickCooldownTimer -=
                Time.deltaTime;
        }


        // --------------------------------------------------------
        // NO PLACEMENT
        // --------------------------------------------------------

        if (CurrentState ==
            PlacementState.None)
        {
            return;
        }


        // --------------------------------------------------------
        // UPDATE CURRENT PHASE
        // --------------------------------------------------------

        UpdatePlacementInput();

        switch (CurrentPhase)
        {
            case PlacementPhase.Positioning:

                if (!placementPressPending)
                    UpdateGhostPosition();

                break;


            case PlacementPhase.Aiming:

                UpdateGhostRotation();

                break;
        }
    }


    // ============================================================
    // PLACEMENT MODE
    // ============================================================

    public void StartPlacement(
        PlacementState placementState)
    {
        if (GameStateManager.Instance.CurrentState !=
            GameState.Preparation)
        {
            return;
        }


        if (CurrentState ==
            placementState)
        {
            return;
        }


        ResetPlacementPress();

        CurrentState =
            placementState;


        CurrentPhase =
            PlacementPhase.Positioning;


        clickCooldownTimer =
            0f;


        SelectionManager.Instance
            .DisableSelection();


        PlacementUIManager.Instance
            .ShowPlacement(CurrentState);


        CreateGhost();
    }


    public void CancelCurrentPlacement()
    {
        ResetPlacementPress();
        CurrentState =
            PlacementState.None;


        CurrentPhase =
            PlacementPhase.None;


        clickCooldownTimer =
            0f;


        validAimTarget =
            false;


        DestroyGhost();


        SelectionManager.Instance
            .EnableSelection();


        if (PlacementUIManager.Instance != null)
        {
            PlacementUIManager.Instance
                .HidePlacementUI();
        }
    }


    // ============================================================
    // CREATE GHOST
    // ============================================================

    private void CreateGhost()
    {
        DestroyGhost();


        // --------------------------------------------------------
        // New ghost = completely new placement attempt.
        // --------------------------------------------------------

        validAimTarget =
            false;


        GameObject prefab =
            GetSelectedPrefab();


        if (prefab == null)
        {
            Debug.LogWarning(
                "Missing skeleton prefab for " +
                CurrentState
            );

            return;
        }


        // --------------------------------------------------------
        // CREATE GHOST
        // --------------------------------------------------------

        currentGhost =
            Instantiate(prefab);


        // --------------------------------------------------------
        // PLACEMENT GHOST
        // --------------------------------------------------------

        UnitBehavior ghostUnit =
            currentGhost
                .GetComponent<UnitBehavior>();


        if (ghostUnit != null)
        {
            ghostUnit.SetAsPlacementGhost();

            ghostUnit.enabled = false;
        }


        // --------------------------------------------------------
        // DISABLE NAVMESH AGENT
        // --------------------------------------------------------

        UnityEngine.AI.NavMeshAgent ghostAgent =
            currentGhost
                .GetComponent<UnityEngine.AI.NavMeshAgent>();


        if (ghostAgent != null)
        {
            ghostAgent.enabled = false;
        }


        // The preview must not intercept the placement ray.
        foreach (Collider ghostCollider in currentGhost.GetComponentsInChildren<Collider>(true))
        {
            ghostCollider.enabled = false;
        }


        // --------------------------------------------------------
        // GET RENDERERS
        // --------------------------------------------------------

        ghostRenderers =
            currentGhost
                .GetComponentsInChildren<Renderer>();


        // --------------------------------------------------------
        // RESET VALIDATION
        // --------------------------------------------------------

        canPlace =
            false;


        hasEnoughBones =
            bones >=
            GetCost(CurrentState);


        validPosition =
            false;


        placementTerrain = null;


        // --------------------------------------------------------
        // POSITIONING ROTATION
        // --------------------------------------------------------

        currentGhost.transform.rotation = hasLastPlacedRotation
            ? lastPlacedRotation
            : Quaternion.Euler(ghostRotationOffset);

        facingArrowRenderer = PlacementFacingArrow.Attach(currentGhost.transform, ghostRenderers);

        // --------------------------------------------------------
        // GHOST MATERIAL
        // --------------------------------------------------------

        UpdateGhostMaterial();
    }


    private void DestroyGhost()
    {
        if (currentGhost != null)
        {
            Destroy(currentGhost);

            currentGhost = null;

            ghostRenderers = null;
            facingArrowRenderer = null;
        }
    }


    // ============================================================
    // POSITIONING PHASE
    // ============================================================

    private void UpdateGhostPosition()
    {
        if (currentGhost == null)
            return;


        validAimTarget =
            false;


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
        // GROUND RAYCAST
        // --------------------------------------------------------

        Vector2 mousePosition =
            input.RTS.Point
                .ReadValue<Vector2>();


        Ray ray =
            Camera.main.ScreenPointToRay(
                mousePosition
            );


        if (Physics.Raycast(
            ray,
            out RaycastHit hit,
            Mathf.Infinity,
            groundMask,
            QueryTriggerInteraction.Ignore))
        {
            // ----------------------------------------------------
            // POSITION
            // ----------------------------------------------------

            Vector3 pos =
                hit.point;


            pos.y += 0.01f;


            currentGhost.transform.position =
                pos;


            // ----------------------------------------------------
            // ROTATION
            //
            // Reuse the last placement facing; the first placement faces the objective.
            // ----------------------------------------------------

            currentGhost.transform.rotation = hasLastPlacedRotation
                ? lastPlacedRotation
                : GetObjectiveRotation(hit.point) * Quaternion.Euler(ghostRotationOffset);


            // ----------------------------------------------------
            // GROUND SURFACE
            //
            // This is the actual skeleton placement position.
            // ----------------------------------------------------

            placementTerrain = hit.collider as TerrainCollider;


            // ----------------------------------------------------
            // VALIDATION
            // ----------------------------------------------------

            CheckPlacement();
        }
        else
        {
            // Keep following the cursor even where no collider can be hit.
            // This fallback is only a preview and never permits placement.
            Plane previewPlane = new Plane(Vector3.up, currentGhost.transform.position);
            if (previewPlane.Raycast(ray, out float distance))
                currentGhost.transform.position = ray.GetPoint(distance);

            placementTerrain = null;

            validAimTarget =
                false;

            CheckPlacement();
        }
    }


    // ============================================================
    // AIMING PHASE
    // ============================================================

    private void UpdateGhostRotation()
    {
        if (currentGhost == null)
            return;


        // --------------------------------------------------------
        // POSITION IS LOCKED
        // --------------------------------------------------------

        currentGhost.SetActive(true);


        currentGhost.transform.position =
            lockedGhostPosition;


        // --------------------------------------------------------
        // GROUND RAYCAST
        // --------------------------------------------------------

        Vector2 mousePosition =
            input.RTS.Point
                .ReadValue<Vector2>();


        Ray ray =
            Camera.main.ScreenPointToRay(
                mousePosition
            );


        if (Physics.Raycast(
            ray,
            out RaycastHit hit,
            Mathf.Infinity,
            groundMask,
            QueryTriggerInteraction.Ignore))
        {
            // ====================================================
            // ROTATION
            // ====================================================

            Vector3 direction =
                hit.point -
                lockedGhostPosition;


            direction.y = 0f;


            if (direction.sqrMagnitude >
                0.0001f)
            {
                Quaternion lookRotation =
                    Quaternion.LookRotation(
                        direction.normalized
                    );


                // IMPORTANT:
                //
                // No ghostRotationOffset here.
                //
                // This preserves the existing aiming behavior.

                currentGhost.transform.rotation =
                    lookRotation;
            }


            validAimTarget = true;


            CheckPlacement();


            // ----------------------------------------------------
            // AIMING REQUIRES A GROUND HIT
            // ----------------------------------------------------

            canPlace =
                canPlace &&
                validAimTarget;


            UpdateGhostMaterial();
        }
        else
        {
            // ----------------------------------------------------
            // No ground under mouse.
            // ----------------------------------------------------

            validAimTarget =
                false;


            canPlace =
                false;


            UpdateGhostMaterial();
        }
    }


    // ============================================================
    // PLACEMENT VALIDATION
    // ============================================================

    private void CheckPlacement()
    {
        if (currentGhost == null)
            return;


        // --------------------------------------------------------
        // BONES
        // --------------------------------------------------------

        hasEnoughBones =
            bones >=
            GetCost(CurrentState);


        // --------------------------------------------------------
        // GROUND SURFACE
        //
        // This ALWAYS refers to the skeleton's original locked
        // placement position.
        // --------------------------------------------------------

        validPosition = TryGetTerrainPlacement(currentGhost.transform.position, out _);


        // --------------------------------------------------------
        // NORMAL RESULT
        // --------------------------------------------------------

        canPlace =
            hasEnoughBones &&
            validPosition;


        // --------------------------------------------------------
        // GROUND TARGET REQUIREMENT DURING AIMING
        // --------------------------------------------------------

        if (CurrentPhase ==
            PlacementPhase.Aiming)
        {
            canPlace =
                canPlace &&
                validAimTarget;
        }


        UpdateGhostMaterial();
    }


    // ============================================================
    // GHOST MATERIAL
    // ============================================================

    private void UpdateGhostMaterial()
    {
        if (ghostRenderers == null)
            return;


        if (ghostPropertyBlock == null)
        {
            ghostPropertyBlock =
                new MaterialPropertyBlock();
        }


        Color color =
            canPlace
            ? validPlacementColor
            : invalidPlacementColor;


        if (facingArrowRenderer != null)
        {
            facingArrowRenderer.GetPropertyBlock(ghostPropertyBlock);
            ghostPropertyBlock.SetColor(BaseColorProperty, color);
            facingArrowRenderer.SetPropertyBlock(ghostPropertyBlock);
        }

        foreach (Renderer renderer in ghostRenderers)
        {
            if (renderer == null)
                continue;


            Material[] materials =
                renderer.sharedMaterials;


            for (int i = 0;
                 i < materials.Length;
                 i++)
            {
                if (materials[i] == null)
                    continue;


                if (!materials[i]
                    .HasProperty(
                        GoldColorProperty))
                {
                    continue;
                }


                renderer.GetPropertyBlock(
                    ghostPropertyBlock,
                    i
                );


                ghostPropertyBlock.SetColor(
                    GoldColorProperty,
                    color
                );


                renderer.SetPropertyBlock(
                    ghostPropertyBlock,
                    i
                );
            }
        }
    }


    // ============================================================
    // CLICK / PLACEMENT
    // ============================================================

    private void UpdatePlacementInput()
    {
        if (currentGhost == null)
            return;

        var click = input.RTS.Click;
        if (!placementPressPending && click.WasPressedThisFrame() &&
            clickCooldownTimer <= 0f && !IsPointerOverUI())
        {
            UpdateGhostPosition();
            if (!canPlace)
            {
                ShowPlacementError();
                return;
            }

            lockedGhostPosition = currentGhost.transform.position;
            placementPressTime = Time.unscaledTime;
            placementPressPending = true;
        }

        if (!placementPressPending)
            return;

        if (CurrentPhase == PlacementPhase.Positioning &&
            Time.unscaledTime - placementPressTime >= rotationHoldDelay)
        {
            CurrentPhase = PlacementPhase.Aiming;
            validAimTarget = false;
        }

        if (!click.WasReleasedThisFrame())
            return;

        placementPressPending = false;
        if (IsPointerOverUI())
        {
            ResetPlacementPress();
            return;
        }

        // A tap keeps the preview's facing; a hold uses the final aim.
        if (CurrentPhase == PlacementPhase.Aiming)
            UpdateGhostRotation();
        CheckPlacement();
        if (canPlace)
        {
            lockedGhostRotation = currentGhost.transform.rotation;
            FinalizeSkeletonPlacement();
            clickCooldownTimer = clickSafetyDelay;
        }
        else
        {
            ShowPlacementError();
        }

        ResetPlacementPress();
    }

    private void ResetPlacementPress()
    {
        placementPressPending = false;
        if (CurrentPhase == PlacementPhase.Aiming)
            CurrentPhase = PlacementPhase.Positioning;
        validAimTarget = false;
    }

    // ============================================================
    // FINALIZE SKELETON
    // ============================================================

    private bool TryGetTerrainPlacement(Vector3 desiredPosition, out Vector3 placementPosition)
    {
        placementPosition = desiredPosition;
        if (placementTerrain == null ||
            !SkeletonPlacementValidation.TryGetPosition(currentGhost, desiredPosition, out placementPosition))
        {
            return false;
        }

        // A nearby NavMesh point can be on another surface. Check support at the snapped point.
        const float terrainHeightTolerance = 0.15f;
        Vector3 probeStart = placementPosition + Vector3.up * terrainHeightTolerance;
        return Physics.Raycast(probeStart, Vector3.down, out RaycastHit support,
                   terrainHeightTolerance * 2f, groundMask, QueryTriggerInteraction.Ignore) &&
               support.collider == placementTerrain;
    }

    private void FinalizeSkeletonPlacement()
    {
        int cost =
            GetCost(CurrentState);


        // Recheck the final NavMesh position before spending resources.
        if (!TryGetTerrainPlacement(lockedGhostPosition, out Vector3 placementPosition))
        {
            validPosition = false;
            ShowPlacementError();
            return;
        }
        lockedGhostPosition = placementPosition;

        // --------------------------------------------------------
        // SPEND BONES
        // --------------------------------------------------------

        bones -= cost;


        OnBonesChanged?.Invoke(
            bones
        );


        // --------------------------------------------------------
        // UI
        // --------------------------------------------------------

        PlacementUIManager.Instance
            .ShowSkeletonCreated(
                CurrentState
                    .ToString()
                    .Replace(
                        "Placing",
                        ""
                    ),
                cost
            );


        // --------------------------------------------------------
        // PREFAB
        // --------------------------------------------------------

        GameObject prefab =
            GetSelectedPrefab();


        if (prefab == null)
            return;


        // --------------------------------------------------------
        // CREATE ACTUAL UNIT
        // --------------------------------------------------------

        GameObject unit =
            Instantiate(
                prefab,
                lockedGhostPosition,
                lockedGhostRotation
            );

        lastPlacedRotation = unit.transform.rotation;
        hasLastPlacedRotation = true;


        // --------------------------------------------------------
        // PREPARATION MODE
        // --------------------------------------------------------

        UnitMovement skeleton =
            unit.GetComponent<UnitMovement>();


        if (skeleton != null)
        {
            skeleton.SetPreparationMode(
                true
            );
        }


        // --------------------------------------------------------
        // CAMERA SHAKE
        // --------------------------------------------------------

        cam.ShakeCamera(
            0.2f,
            0.15f
        );


        validAimTarget =
            false;


        // --------------------------------------------------------
        // NEW GHOST
        // --------------------------------------------------------

        CurrentPhase =
            PlacementPhase.Positioning;


        CreateGhost();
    }


    // ============================================================
    // PLACEMENT ERROR
    // ============================================================

    private void ShowPlacementError()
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
        else if (!validAimTarget)
        {
            PlacementUIManager.Instance
                .ShowInvalidPlacement();
        }
    }


    // ============================================================
    // PREFABS
    // ============================================================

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


    // ============================================================
    // OBJECTIVE ROTATION
    // ============================================================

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


        direction.y = 0f;


        if (direction == Vector3.zero)
            return Quaternion.identity;


        return Quaternion.LookRotation(
            direction
        );
    }


    // ============================================================
    // UTILITY
    // ============================================================

    public int GetCost(
        PlacementState state)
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
            new PointerEventData(
                EventSystem.current
            )
            {
                position =
                    input.RTS.Point
                        .ReadValue<Vector2>()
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
        if (CurrentState == PlacementState.None)
            return;

        CancelCurrentPlacement();
    }
}

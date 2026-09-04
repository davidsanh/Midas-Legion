using System.Collections.Generic;
using UnityEngine;

public class WorldRevealManager : MonoBehaviour
{
    // ============================================================
    // SINGLETON
    // ============================================================

    public static WorldRevealManager Instance { get; private set; }


    // ============================================================
    // SETTINGS
    // ============================================================

    [Header("World Reveal")]

    [SerializeField]
    private WorldRevealMeshAsset revealAsset;


    [Header("Reveal Mesh Parent")]

    [Tooltip(
        "Parent transform for all generated reveal meshes."
    )]
    [SerializeField]
    private Transform revealMeshParent;


    [Header("Generated Mesh Offset")]

    [Tooltip(
        "Local position offset applied to every generated " +
        "reveal mesh."
    )]
    [SerializeField]
    private Vector3 meshOffset = Vector3.zero;


    [Header("Border")]

    [SerializeField]
    [Min(0.01f)]
    private float borderWidth = 2f;


    // ============================================================
    // TESTING
    // ============================================================

    [Header("Testing")]

    [Tooltip(
        "If enabled, the selected test area will automatically " +
        "reveal when the scene starts."
    )]
    [SerializeField]
    private bool testRevealOnStart = true;


    [Tooltip(
        "Area ID to reveal when testing."
    )]
    [SerializeField]
    private int testRevealArea = 1;


    [Tooltip(
        "How long the test reveal should take."
    )]
    [SerializeField]
    [Min(0f)]
    private float testRevealDuration = 2f;


    // ============================================================
    // AREAS
    // ============================================================

    [Header("Areas")]

    [SerializeField]
    private List<WorldRevealArea> areas =
        new List<WorldRevealArea>();


    // ============================================================
    // RENDERERS
    // ============================================================

    private readonly Dictionary<
        int,
        WorldRevealMeshRenderer
    > areaRenderers =
        new Dictionary<
            int,
            WorldRevealMeshRenderer
        >();


    // ============================================================
    // REVEAL VALUES
    // ============================================================

    private readonly Dictionary<
        int,
        float
    > revealValues =
        new Dictionary<
            int,
            float
        >();


    // ============================================================
    // REVEAL OPERATIONS
    // ============================================================

    private readonly List<
        RevealOperation
    > revealOperations =
        new List<
            RevealOperation
        >();


    // ============================================================
    // PROPERTIES
    // ============================================================

    public List<WorldRevealArea> Areas =>
        areas;


    public float BorderWidth =>
        borderWidth;


    public Vector3 MeshOffset =>
        meshOffset;


    // ============================================================
    // AWAKE
    // ============================================================

    private void Awake()
    {
        Instance = this;

        Debug.Log(
            "WORLD REVEAL MANAGER: AWAKE"
        );

        InitializeRevealSystem();

        // --------------------------------------------------------
        // Start completely hidden.
        // --------------------------------------------------------

        HideAll();
    }


    // ============================================================
    // START
    // ============================================================

    private void Start()
    {
        ApplyMaterialProperties();


        Debug.Log(
            "WORLD REVEAL MANAGER: START | Renderers: " +
            areaRenderers.Count
        );


        // --------------------------------------------------------
        // TEST REVEAL
        // --------------------------------------------------------

        if (testRevealOnStart)
        {
            Debug.Log(
                "WORLD REVEAL MANAGER: TEST REVEAL | Area: " +
                testRevealArea +
                " | Duration: " +
                testRevealDuration
            );


            RevealArea(
                testRevealArea,
                testRevealDuration
            );
        }
    }


    // ============================================================
    // UPDATE
    // ============================================================

    private void Update()
    {
        UpdateRevealAnimations();
    }


    // ============================================================
    // INITIALIZE
    // ============================================================

    public void InitializeRevealSystem()
    {
        if (revealAsset == null)
        {
            Debug.LogError(
                "WorldRevealManager: " +
                "No WorldRevealMeshAsset assigned.",
                this
            );

            return;
        }


        // --------------------------------------------------------
        // Already initialized.
        // --------------------------------------------------------

        if (areaRenderers.Count > 0)
        {
            return;
        }


        BuildRevealMeshes();
    }


    // ============================================================
    // REBUILD
    // ============================================================

    public void RebuildRevealMeshes()
    {
        ClearRevealMeshes();

        BuildRevealMeshes();
    }


    // ============================================================
    // BUILD REVEAL MESHES
    // ============================================================

    private void BuildRevealMeshes()
    {
        if (revealAsset == null)
        {
            Debug.LogError(
                "WorldRevealManager: " +
                "No WorldRevealMeshAsset assigned.",
                this
            );

            return;
        }


        // ========================================================
        // CREATE PARENT
        // ========================================================

        if (revealMeshParent == null)
        {
            GameObject parent =
                new GameObject(
                    "World Reveal Meshes"
                );


            parent.transform.SetParent(
                transform,
                false
            );


            revealMeshParent =
                parent.transform;
        }


        // ========================================================
        // CREATE AREA RENDERERS
        // ========================================================

        foreach (
            WorldRevealMeshAsset.AreaData area
            in revealAsset.Areas
        )
        {
            if (
                area == null ||
                area.mesh == null
            )
            {
                continue;
            }


            if (
                areaRenderers.ContainsKey(
                    area.areaID
                )
            )
            {
                continue;
            }


            CreateAreaRenderer(
                area.areaID,
                area.mesh
            );
        }


        Debug.Log(
            "WORLD REVEAL MANAGER: BUILD COMPLETE | Renderers: " +
            areaRenderers.Count
        );
    }


    // ============================================================
    // CREATE AREA RENDERER
    // ============================================================

    private void CreateAreaRenderer(
        int areaID,
        Mesh mesh
    )
    {
        if (mesh == null)
        {
            Debug.LogWarning(
                "WorldRevealManager: Tried to create area " +
                areaID +
                " with a null mesh.",
                this
            );

            return;
        }


        // --------------------------------------------------------
        // CREATE GAMEOBJECT
        // --------------------------------------------------------

        GameObject areaObject =
            new GameObject(
                "Reveal Area " +
                areaID
            );


        areaObject.transform.SetParent(
            revealMeshParent,
            false
        );


        // --------------------------------------------------------
        // TRANSFORM
        // --------------------------------------------------------

        areaObject.transform.localPosition =
            meshOffset;


        areaObject.transform.localRotation =
            Quaternion.identity;


        areaObject.transform.localScale =
            Vector3.one;


        // --------------------------------------------------------
        // CUSTOM RENDERER
        // --------------------------------------------------------

        WorldRevealMeshRenderer renderer =
            areaObject.AddComponent<
                WorldRevealMeshRenderer
            >();


        // --------------------------------------------------------
        // SETUP
        // --------------------------------------------------------

        renderer.Setup(
            mesh,
            areaID
        );


        // --------------------------------------------------------
        // START HIDDEN
        // --------------------------------------------------------

        renderer.SetReveal(
            0f
        );


        // --------------------------------------------------------
        // REGISTER
        // --------------------------------------------------------

        areaRenderers[
            areaID
        ] =
            renderer;


        revealValues[
            areaID
        ] =
            0f;


        // --------------------------------------------------------
        // DEBUG
        // --------------------------------------------------------

        Debug.Log(
            "WORLD REVEAL MANAGER: CREATED AREA\n" +
            "Area: " +
            areaID +
            "\nMesh: " +
            mesh.name +
            "\nPosition: " +
            areaObject.transform.position +
            "\nLocal Position: " +
            areaObject.transform.localPosition +
            "\nActive: " +
            areaObject.activeInHierarchy +
            "\nRenderer Enabled: " +
            renderer.enabled,
            areaObject
        );
    }


    // ============================================================
    // CLEAR
    // ============================================================

    private void ClearRevealMeshes()
    {
        areaRenderers.Clear();

        revealValues.Clear();

        revealOperations.Clear();


        if (revealMeshParent == null)
        {
            return;
        }


        for (
            int i =
                revealMeshParent.childCount - 1;
            i >= 0;
            i--
        )
        {
            Transform child =
                revealMeshParent.GetChild(i);


            if (child == null)
            {
                continue;
            }


            if (Application.isPlaying)
            {
                Destroy(
                    child.gameObject
                );
            }
            else
            {
                DestroyImmediate(
                    child.gameObject
                );
            }
        }
    }


    // ============================================================
    // REVEAL AREA
    // ============================================================

    public void RevealArea(
        int areaID,
        float duration
    )
    {
        InitializeRevealSystem();


        if (
            !areaRenderers.ContainsKey(
                areaID
            )
        )
        {
            Debug.LogWarning(
                "WorldRevealManager: " +
                "Area " +
                areaID +
                " does not exist."
            );

            return;
        }


        RemoveRevealOperation(
            areaID
        );


        float current =
            GetRevealValue(
                areaID
            );


        // --------------------------------------------------------
        // Instant reveal
        // --------------------------------------------------------

        if (duration <= 0f)
        {
            SetRevealValue(
                areaID,
                1f
            );

            return;
        }


        // --------------------------------------------------------
        // Animated reveal
        // --------------------------------------------------------

        revealOperations.Add(
            new RevealOperation
            {
                areaID =
                    areaID,

                start =
                    current,

                end =
                    1f,

                duration =
                    duration,

                elapsed =
                    0f
            }
        );
    }


    // ============================================================
    // HIDE AREA
    // ============================================================

    public void HideArea(
        int areaID
    )
    {
        InitializeRevealSystem();


        if (
            !areaRenderers.ContainsKey(
                areaID
            )
        )
        {
            return;
        }


        RemoveRevealOperation(
            areaID
        );


        SetRevealValue(
            areaID,
            0f
        );
    }


    // ============================================================
    // REVEAL ALL
    // ============================================================

    public void RevealAll()
    {
        InitializeRevealSystem();

        revealOperations.Clear();


        foreach (
            int areaID
            in new List<int>(
                areaRenderers.Keys
            )
        )
        {
            SetRevealValue(
                areaID,
                1f
            );
        }
    }


    // ============================================================
    // HIDE ALL
    // ============================================================

    public void HideAll()
    {
        InitializeRevealSystem();

        revealOperations.Clear();


        foreach (
            int areaID
            in new List<int>(
                areaRenderers.Keys
            )
        )
        {
            SetRevealValue(
                areaID,
                0f
            );
        }
    }


    // ============================================================
    // GET REVEAL
    // ============================================================

    public float GetRevealValue(
        int areaID
    )
    {
        if (
            revealValues.TryGetValue(
                areaID,
                out float value
            )
        )
        {
            return value;
        }


        return 0f;
    }


    // ============================================================
    // SET REVEAL
    // ============================================================

    public void SetRevealValue(
        int areaID,
        float value
    )
    {
        value =
            Mathf.Clamp01(
                value
            );


        revealValues[
            areaID
        ] =
            value;


        ApplyRevealValue(
            areaID,
            value
        );
    }


    // ============================================================
    // APPLY REVEAL
    // ============================================================

    private void ApplyRevealValue(
        int areaID,
        float value
    )
    {
        if (
            !areaRenderers.TryGetValue(
                areaID,
                out WorldRevealMeshRenderer renderer
            )
        )
        {
            return;
        }


        renderer.SetReveal(
            value
        );
    }


    // ============================================================
    // MATERIAL PROPERTIES
    // ============================================================

    private void ApplyMaterialProperties()
    {
        foreach (
            int areaID
            in new List<int>(
                areaRenderers.Keys
            )
        )
        {
            ApplyRevealValue(
                areaID,
                GetRevealValue(
                    areaID
                )
            );
        }
    }


    // ============================================================
    // UPDATE ANIMATIONS
    // ============================================================

    private void UpdateRevealAnimations()
    {
        for (
            int i =
                revealOperations.Count - 1;
            i >= 0;
            i--
        )
        {
            RevealOperation operation =
                revealOperations[i];


            operation.elapsed +=
                Time.deltaTime;


            float t =
                Mathf.Clamp01(
                    operation.elapsed /
                    operation.duration
                );


            float smoothT =
                Mathf.SmoothStep(
                    0f,
                    1f,
                    t
                );


            float value =
                Mathf.Lerp(
                    operation.start,
                    operation.end,
                    smoothT
                );


            SetRevealValue(
                operation.areaID,
                value
            );


            if (t >= 1f)
            {
                revealOperations.RemoveAt(i);
            }
        }
    }


    // ============================================================
    // REMOVE OPERATION
    // ============================================================

    private void RemoveRevealOperation(
        int areaID
    )
    {
        for (
            int i =
                revealOperations.Count - 1;
            i >= 0;
            i--
        )
        {
            if (
                revealOperations[i].areaID ==
                areaID
            )
            {
                revealOperations.RemoveAt(i);
            }
        }
    }


    // ============================================================
    // REVEAL OPERATION
    // ============================================================

    private class RevealOperation
    {
        public int areaID;

        public float start;

        public float end;

        public float duration;

        public float elapsed;
    }
}
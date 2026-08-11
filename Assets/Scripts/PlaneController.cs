using UnityEngine;

[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshCollider))]
public class PlaneController : MonoBehaviour
{
    [Header("Test")]

    [SerializeField]
    private bool enableTest = true;

    [SerializeField]
    private Transform testPoint;


    [Header("Corruption")]

    [SerializeField]
    private float corruptionSpeed = 5f;

    [SerializeField]
    private float corruptionRadius = 5f;

    [SerializeField]
    private float edgeSoftness = 2f;


    private Mesh mesh;
    private MeshCollider meshCollider;

    private Color[] colors;
    private Vector3[] vertices;

    private float currentRadius = 0f;
    private bool corrupting = false;

    private Vector3 corruptionCenter;


    // ============================================================
    // START
    // ============================================================

    private void Start()
    {
        MeshFilter meshFilter =
            GetComponent<MeshFilter>();

        meshCollider =
            GetComponent<MeshCollider>();


        // Get the actual instantiated mesh used by the MeshFilter.
        mesh =
            meshFilter.mesh;


        vertices =
            mesh.vertices;

        colors =
            mesh.colors;


        if (colors == null ||
            colors.Length != mesh.vertexCount)
        {
            Debug.LogError(
                "Plane has no valid vertex colors!",
                this
            );

            return;
        }


        // ========================================================
        // IMPORTANT
        //
        // Make the MeshCollider use the EXACT SAME mesh instance.
        // This means our placement system can read the vertex
        // colors from MeshCollider.sharedMesh.
        // ========================================================

        meshCollider.sharedMesh = null;
        meshCollider.sharedMesh = mesh;


        if (enableTest && testPoint != null)
        {
            StartCorruption(testPoint.position);
        }
    }


    // ============================================================
    // START CORRUPTION
    // ============================================================

    public void StartCorruption(Vector3 worldPosition)
    {
        currentRadius = 0f;
        corrupting = true;

        corruptionCenter = worldPosition;
    }


    // ============================================================
    // UPDATE
    // ============================================================

    private void Update()
    {
        if (!corrupting)
            return;


        currentRadius +=
            corruptionSpeed * Time.deltaTime;


        UpdateCorruption();


        if (currentRadius >= corruptionRadius)
        {
            currentRadius =
                corruptionRadius;

            UpdateCorruption();

            corrupting = false;
        }
    }


    // ============================================================
    // UPDATE VERTEX COLORS
    // ============================================================

    private void UpdateCorruption()
    {
        float outerEdge =
            currentRadius;


        float innerEdge =
            Mathf.Max(
                0f,
                currentRadius - edgeSoftness
            );


        for (int i = 0; i < vertices.Length; i++)
        {
            Vector3 worldVertex =
                transform.TransformPoint(
                    vertices[i]
                );


            float distance =
                Vector3.Distance(
                    worldVertex,
                    corruptionCenter
                );


            // ----------------------------------------------------
            // Outside corruption wave.
            // ----------------------------------------------------

            if (distance > outerEdge)
                continue;


            // ----------------------------------------------------
            // Fully corrupted.
            // ----------------------------------------------------

            if (distance <= innerEdge)
            {
                colors[i].r = 0f;
                continue;
            }


            // ----------------------------------------------------
            // Smooth transition.
            // ----------------------------------------------------

            float t =
                Mathf.InverseLerp(
                    innerEdge,
                    outerEdge,
                    distance
                );


            t =
                Mathf.SmoothStep(
                    0f,
                    1f,
                    t
                );


            // ----------------------------------------------------
            // R:
            //
            // 0 = corrupted
            // 1 = normal
            // ----------------------------------------------------

            colors[i].r = t;
        }


        // Apply the modified colors to our mesh.
        mesh.colors = colors;
    }


    // ============================================================
    // DEBUG
    // ============================================================

    private void OnDrawGizmosSelected()
    {
        if (!enableTest ||
            testPoint == null)
            return;


        Gizmos.color =
            Color.yellow;


        Gizmos.DrawWireSphere(
            testPoint.position,
            currentRadius
        );
    }
}
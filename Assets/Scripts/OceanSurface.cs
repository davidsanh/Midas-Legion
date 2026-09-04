using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class OceanSurface : MonoBehaviour
{
    // ============================================================
    // MAP MASK
    // ============================================================

    [Header("Coast Mask")]

    [Tooltip(
        "Black = Ocean\n" +
        "White = Land"
    )]
    [SerializeField]
    private Texture2D coastMask;


    [Tooltip(
        "Value at or above this is considered land."
    )]
    [SerializeField]
    [Range(0f, 1f)]
    private float landThreshold = 0.5f;


    // ============================================================
    // OCEAN
    // ============================================================

    [Header("Ocean")]

    [Tooltip("Size of the ocean surface.")]
    [SerializeField]
    private float worldSize = 100f;


    [Tooltip(
        "Vertical position of the ocean surface."
    )]
    [SerializeField]
    private float oceanHeight = 0f;


    // ============================================================
    // FADE
    // ============================================================

    [Header("Coast Fade")]

    [Tooltip(
        "Distance from the coastline over which the " +
        "ocean fades."
    )]
    [SerializeField]
    [Range(0f, 1f)]
    private float coastFade = 0.15f;


    [Tooltip(
        "Controls the softness of the coastline fade."
    )]
    [SerializeField]
    [Range(0.1f, 5f)]
    private float fadePower = 1f;


    // ============================================================
    // ORIENTATION
    // ============================================================


    public enum MapRotation
    {
        Rotation0,
        Rotation90,
        Rotation180,
        Rotation270
    }


    [SerializeField]
    private MapRotation mapRotation =
        MapRotation.Rotation0;


    [SerializeField]
    private bool flipHorizontal = false;


    [SerializeField]
    private bool flipVertical = false;


    // ============================================================
    // RESOLUTION
    // ============================================================

    [Header("Mesh Resolution")]

    [Tooltip(
        "Resolution of the ocean mesh.\n" +
        "Keep this relatively low."
    )]
    [SerializeField]
    [Range(2, 256)]
    private int resolution = 32;


    // ============================================================
    // GENERATION
    // ============================================================

    [Header("Generation")]

    [SerializeField]
    private bool autoUpdate = true;


    // ============================================================
    // INTERNAL
    // ============================================================

    private MeshFilter meshFilter;

    private Mesh generatedMesh;


    // ============================================================
    // LIFECYCLE
    // ============================================================

    private void OnEnable()
    {
        Initialize();

        if (autoUpdate)
            GenerateOcean();
    }


    private void OnValidate()
    {
        if (!autoUpdate)
            return;

        Initialize();
        GenerateOcean();
    }


    // ============================================================
    // INITIALIZE
    // ============================================================

    private void Initialize()
    {
        meshFilter =
            GetComponent<MeshFilter>();
    }


    // ============================================================
    // GENERATE
    // ============================================================

    [ContextMenu("Generate Ocean")]
    public void GenerateOcean()
    {
        Initialize();


        resolution =
            Mathf.Max(
                2,
                resolution
            );


        worldSize =
            Mathf.Max(
                0.01f,
                worldSize
            );


        // --------------------------------------------------------
        // CREATE MESH
        // --------------------------------------------------------

        int vertexCount =
            resolution *
            resolution;


        Vector3[] vertices =
            new Vector3[
                vertexCount
            ];


        Vector2[] uvs =
            new Vector2[
                vertexCount
            ];


        int[] triangles =
            new int[
                (resolution - 1) *
                (resolution - 1) *
                6
            ];


        // --------------------------------------------------------
        // VERTICES
        // --------------------------------------------------------

        int vertexIndex = 0;


        for (int z = 0;
             z < resolution;
             z++)
        {
            for (int x = 0;
                 x < resolution;
                 x++)
            {
                float u =
                    x /
                    (float)(resolution - 1);


                float v =
                    z /
                    (float)(resolution - 1);


                float worldX =
                    (u - 0.5f) *
                    worldSize;


                float worldZ =
                    (v - 0.5f) *
                    worldSize;


                vertices[
                    vertexIndex
                ] =
                    new Vector3(
                        worldX,
                        oceanHeight,
                        worldZ
                    );


                uvs[
                    vertexIndex
                ] =
                    new Vector2(
                        u,
                        v
                    );


                vertexIndex++;
            }
        }


        // --------------------------------------------------------
        // TRIANGLES
        // --------------------------------------------------------

        int triangleIndex = 0;


        for (int z = 0;
             z < resolution - 1;
             z++)
        {
            for (int x = 0;
                 x < resolution - 1;
                 x++)
            {
                int a =
                    z *
                    resolution +
                    x;


                int b =
                    a + 1;


                int c =
                    a +
                    resolution;


                int d =
                    c + 1;


                triangles[
                    triangleIndex++
                ] = a;


                triangles[
                    triangleIndex++
                ] = c;


                triangles[
                    triangleIndex++
                ] = d;


                triangles[
                    triangleIndex++
                ] = a;


                triangles[
                    triangleIndex++
                ] = d;


                triangles[
                    triangleIndex++
                ] = b;
            }
        }


        // --------------------------------------------------------
        // CREATE UNITY MESH
        // --------------------------------------------------------

        if (generatedMesh != null)
        {
            if (Application.isPlaying)
                Destroy(generatedMesh);
            else
                DestroyImmediate(
                    generatedMesh
                );
        }


        generatedMesh =
            new Mesh();


        generatedMesh.name =
            "Ocean Surface";


        generatedMesh.vertices =
            vertices;


        generatedMesh.uv =
            uvs;


        generatedMesh.triangles =
            triangles;


        generatedMesh.RecalculateNormals();
        generatedMesh.RecalculateBounds();


        meshFilter.sharedMesh =
            generatedMesh;
    }


    // ============================================================
    // PUBLIC ACCESS
    // ============================================================

    public Texture2D GetCoastMask()
    {
        return coastMask;
    }


    public float GetOceanHeight()
    {
        return oceanHeight;
    }


    public float GetCoastFade()
    {
        return coastFade;
    }


    public float GetFadePower()
    {
        return fadePower;
    }


    // ============================================================
    // MASK UV
    // ============================================================

    public Vector2 TransformUV(
        Vector2 uv)
    {
        float u =
            uv.x;


        float v =
            uv.y;


        if (flipHorizontal)
        {
            u =
                1f -
                u;
        }


        if (flipVertical)
        {
            v =
                1f -
                v;
        }


        switch (mapRotation)
        {
            case MapRotation.Rotation0:

                return new Vector2(
                    u,
                    v
                );


            case MapRotation.Rotation90:

                return new Vector2(
                    v,
                    1f - u
                );


            case MapRotation.Rotation180:

                return new Vector2(
                    1f - u,
                    1f - v
                );


            case MapRotation.Rotation270:

                return new Vector2(
                    1f - v,
                    u
                );
        }


        return new Vector2(
            u,
            v
        );
    }


    // ============================================================
    // EDITOR DEBUG
    // ============================================================

    private void OnDrawGizmosSelected()
    {
        Gizmos.DrawWireCube(
            transform.position +
            Vector3.up *
            oceanHeight,
            new Vector3(
                worldSize,
                0.01f,
                worldSize
            )
        );
    }
}
using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;

[ExecuteAlways]
[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class NormalMapTerrain : MonoBehaviour
{
    // ============================================================
    // NORMAL MAP
    // ============================================================

    [Header("Normal Map")]

    [Tooltip(
        "Tangent-space normal map.\n" +
        "Red = X slope.\n" +
        "Green = Y slope.\n" +
        "Blue = surface direction."
    )]
    [SerializeField]
    private Texture2D normalMap;


    [Tooltip(
        "Invert the green channel if the terrain slopes appear vertically inverted."
    )]
    [SerializeField]
    private bool invertGreen = false;


    // ============================================================
    // RESOLUTION
    // ============================================================

    [Header("Resolution")]

    [Tooltip("Number of subdivisions across the entire map.")]
    [Range(2, 2048)]
    [SerializeField]
    private int resolution = 256;


    // ============================================================
    // WORLD SIZE
    // ============================================================

    [Header("World Size")]

    [SerializeField]
    private float worldSize = 100f;


    // ============================================================
    // HEIGHT
    // ============================================================

    [Header("Height")]

    [Tooltip("Maximum reconstructed terrain height.")]
    [SerializeField]
    private float heightScale = 25f;


    [Tooltip("Moves the entire terrain vertically.")]
    [SerializeField]
    private float heightOffset = 0f;


    [Tooltip("Controls how strongly normal slopes affect reconstructed height.")]
    [Range(0.01f, 10f)]
    [SerializeField]
    private float normalStrength = 1f;


    [Tooltip(
        "Controls the amount of smoothing applied to the reconstructed height."
    )]
    [Range(0f, 1f)]
    [SerializeField]
    private float heightSmoothing = 0.1f;


    [Tooltip("Changes the distribution of the reconstructed height values.")]
    [Range(0.1f, 5f)]
    [SerializeField]
    private float heightPower = 1f;


    // ============================================================
    // HEIGHT CURVE
    // ============================================================

    [Header("Height Curve")]

    [Tooltip("Remaps the reconstructed height before applying height.")]
    [SerializeField]
    private AnimationCurve heightCurve =
        new AnimationCurve(
            new Keyframe(0f, 0f),
            new Keyframe(1f, 1f)
        );


    // ============================================================
    // SMOOTHING
    // ============================================================

    [Header("Smoothing")]

    [Tooltip("Number of smoothing passes applied to reconstructed height.")]
    [Range(0, 10)]
    [SerializeField]
    private int smoothingIterations = 0;


    [Tooltip("Strength of each smoothing pass.")]
    [Range(0f, 1f)]
    [SerializeField]
    private float smoothingStrength = 0.5f;


    // ============================================================
    // MATERIAL
    // ============================================================

    [Header("Material")]

    [SerializeField]
    private Material terrainMaterial;


    // ============================================================
    // COLLIDER
    // ============================================================

    [Header("Collider")]

    [SerializeField]
    private bool generateCollider = true;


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
    private MeshRenderer meshRenderer;
    private MeshCollider meshCollider;

    private Mesh generatedMesh;

    private float[,] reconstructedHeights;


    // ============================================================
    // LIFECYCLE
    // ============================================================

    private void OnEnable()
    {
        Initialize();

        if (autoUpdate)
            GenerateTerrain();
    }


    private void OnValidate()
    {
        Initialize();

        UpdateMaterial();

        if (autoUpdate)
            GenerateTerrain();
    }


    // ============================================================
    // INITIALIZE
    // ============================================================

    private void Initialize()
    {
        meshFilter =
            GetComponent<MeshFilter>();


        meshRenderer =
            GetComponent<MeshRenderer>();


        if (generateCollider)
        {
            meshCollider =
                GetComponent<MeshCollider>();


            if (meshCollider == null)
            {
                meshCollider =
                    gameObject.AddComponent<MeshCollider>();
            }
        }
    }


    // ============================================================
    // GENERATE TERRAIN
    // ============================================================

    [ContextMenu("Generate Terrain")]
    public void GenerateTerrain()
    {
        Initialize();


        if (normalMap == null)
        {
            Debug.LogWarning(
                "NormalMapTerrain: Normal Map is missing.",
                this
            );

            return;
        }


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


        // ========================================================
        // CLEAN OLD MESH
        // ========================================================

        if (generatedMesh != null)
        {
            if (Application.isPlaying)
                Destroy(generatedMesh);
            else
                DestroyImmediate(generatedMesh);
        }


        // ========================================================
        // RECONSTRUCT HEIGHT
        // ========================================================

        ReconstructHeightField();


        // ========================================================
        // CREATE MESH
        // ========================================================

        generatedMesh =
            new Mesh();


        generatedMesh.name =
            "Normal Map Terrain";


        int vertexCount =
            (resolution + 1) *
            (resolution + 1);


        if (vertexCount > 65535)
        {
            generatedMesh.indexFormat =
                IndexFormat.UInt32;
        }


        List<Vector3> vertices =
            new List<Vector3>(
                vertexCount
            );


        List<Vector2> uvs =
            new List<Vector2>(
                vertexCount
            );


        int quadCount =
            resolution *
            resolution;


        List<int> triangles =
            new List<int>(
                quadCount * 6
            );


        // ========================================================
        // VERTICES
        // ========================================================

        for (int z = 0;
             z <= resolution;
             z++)
        {
            float v =
                z /
                (float)resolution;


            for (int x = 0;
                 x <= resolution;
                 x++)
            {
                float u =
                    x /
                    (float)resolution;


                // ------------------------------------------------
                // SAMPLE RECONSTRUCTED HEIGHT
                // ------------------------------------------------

                float height =
                    SampleHeight(
                        u,
                        v
                    );


                // ------------------------------------------------
                // WORLD POSITION
                // ------------------------------------------------

                float worldX =
                    (u - 0.5f) *
                    worldSize;


                float worldZ =
                    (v - 0.5f) *
                    worldSize;


                float worldY =
                    height *
                    heightScale +
                    heightOffset;


                vertices.Add(
                    new Vector3(
                        worldX,
                        worldY,
                        worldZ
                    )
                );


                // ------------------------------------------------
                // UV
                // ------------------------------------------------

                uvs.Add(
                    new Vector2(
                        u,
                        v
                    )
                );
            }
        }


        // ========================================================
        // TRIANGLES
        // ========================================================

        for (int z = 0;
             z < resolution;
             z++)
        {
            for (int x = 0;
                 x < resolution;
                 x++)
            {
                int row =
                    resolution + 1;


                int a =
                    z *
                    row +
                    x;


                int b =
                    a + 1;


                int c =
                    a +
                    row;


                int d =
                    c + 1;


                // First triangle

                triangles.Add(a);
                triangles.Add(c);
                triangles.Add(d);


                // Second triangle

                triangles.Add(a);
                triangles.Add(d);
                triangles.Add(b);
            }
        }


        // ========================================================
        // APPLY MESH
        // ========================================================

        generatedMesh.SetVertices(
            vertices
        );


        generatedMesh.SetUVs(
            0,
            uvs
        );


        generatedMesh.SetTriangles(
            triangles,
            0
        );


        generatedMesh.RecalculateNormals();
        generatedMesh.RecalculateBounds();


        meshFilter.sharedMesh =
            generatedMesh;


        // ========================================================
        // MATERIAL
        // ========================================================

        UpdateMaterial();


        // ========================================================
        // COLLIDER
        // ========================================================

        UpdateCollider();


        // ========================================================
        // DEBUG
        // ========================================================

        Debug.Log(
            $"Normal Map Terrain generated.\n" +
            $"Resolution: {resolution} x {resolution}\n" +
            $"Vertices: {vertices.Count:N0}\n" +
            $"Triangles: {triangles.Count / 3:N0}",
            this
        );
    }


    // ============================================================
    // RECONSTRUCT HEIGHT FIELD
    //
    // A normal map does not contain height directly.
    //
    // Instead:
    //
    //     R/G -> surface slope
    //
    // We integrate those slopes across the texture to create
    // a relative height field.
    // ============================================================

    private void ReconstructHeightField()
    {
        int size =
            resolution + 1;


        reconstructedHeights =
            new float[
                size,
                size
            ];


        // ========================================================
        // STEP 1
        //
        // Integrate horizontally.
        // ========================================================

        for (int z = 0;
             z < size;
             z++)
        {
            reconstructedHeights[z, 0] =
                0f;


            for (int x = 1;
                 x < size;
                 x++)
            {
                float u =
                    x /
                    (float)resolution;


                float v =
                    z /
                    (float)resolution;


                Vector3 normal =
                    SampleNormal(
                        u,
                        v
                    );


                float nz =
                    Mathf.Max(
                        Mathf.Abs(normal.z),
                        0.001f
                    );


                float slopeX =
                    -normal.x /
                    nz;


                reconstructedHeights[z, x] =
                    reconstructedHeights[z, x - 1] +
                    slopeX *
                    normalStrength;
            }
        }


        // ========================================================
        // STEP 2
        //
        // Integrate vertically.
        //
        // This is averaged with the horizontal result to reduce
        // directional bias.
        // ========================================================

        float[,] verticalHeights =
            new float[
                size,
                size
            ];


        for (int x = 0;
             x < size;
             x++)
        {
            verticalHeights[0, x] =
                reconstructedHeights[0, x];


            for (int z = 1;
                 z < size;
                 z++)
            {
                float u =
                    x /
                    (float)resolution;


                float v =
                    z /
                    (float)resolution;


                Vector3 normal =
                    SampleNormal(
                        u,
                        v
                    );


                float nz =
                    Mathf.Max(
                        Mathf.Abs(normal.z),
                        0.001f
                    );


                float slopeZ =
                    -normal.y /
                    nz;


                verticalHeights[z, x] =
                    verticalHeights[z - 1, x] +
                    slopeZ *
                    normalStrength;
            }
        }


        // ========================================================
        // STEP 3
        //
        // Combine both integration directions.
        // ========================================================

        float min =
            float.MaxValue;


        float max =
            float.MinValue;


        for (int z = 0;
             z < size;
             z++)
        {
            for (int x = 0;
                 x < size;
                 x++)
            {
                float horizontal =
                    reconstructedHeights[z, x];


                float vertical =
                    verticalHeights[z, x];


                float height =
                    Mathf.Lerp(
                        horizontal,
                        vertical,
                        0.5f
                    );


                reconstructedHeights[z, x] =
                    height;


                min =
                    Mathf.Min(
                        min,
                        height
                    );


                max =
                    Mathf.Max(
                        max,
                        height
                    );
            }
        }


        // ========================================================
        // STEP 4
        //
        // Normalize to 0-1.
        // ========================================================

        float range =
            Mathf.Max(
                max - min,
                0.000001f
            );


        for (int z = 0;
             z < size;
             z++)
        {
            for (int x = 0;
                 x < size;
                 x++)
            {
                float height =
                    reconstructedHeights[z, x];


                height =
                    Mathf.InverseLerp(
                        min,
                        max,
                        height
                    );


                // ------------------------------------------------
                // POWER
                // ------------------------------------------------

                height =
                    Mathf.Pow(
                        height,
                        heightPower
                    );


                // ------------------------------------------------
                // CURVE
                // ------------------------------------------------

                height =
                    heightCurve.Evaluate(
                        height
                    );


                reconstructedHeights[z, x] =
                    height;
            }
        }


        // ========================================================
        // OPTIONAL SMOOTHING
        // ========================================================

        for (int iteration = 0;
             iteration < smoothingIterations;
             iteration++)
        {
            SmoothReconstructedHeightField();
        }
    }


    // ============================================================
    // SAMPLE NORMAL
    // ============================================================

    private Vector3 SampleNormal(
        float u,
        float v)
    {
        Color pixel =
            normalMap.GetPixelBilinear(
                Mathf.Clamp01(u),
                Mathf.Clamp01(v)
            );


        // --------------------------------------------------------
        // Decode tangent-space normal.
        // --------------------------------------------------------

        Vector3 normal =
            new Vector3(
                pixel.r * 2f - 1f,
                pixel.g * 2f - 1f,
                pixel.b * 2f - 1f
            );


        // --------------------------------------------------------
        // Optional green inversion.
        // --------------------------------------------------------

        if (invertGreen)
        {
            normal.y =
                -normal.y;
        }


        return
            normal.normalized;
    }


    // ============================================================
    // SAMPLE HEIGHT
    // ============================================================

    private float SampleHeight(
        float u,
        float v)
    {
        if (reconstructedHeights == null)
            return 0f;


        int size =
            resolution + 1;


        float x =
            Mathf.Clamp01(u) *
            (size - 1);


        float z =
            Mathf.Clamp01(v) *
            (size - 1);


        int x0 =
            Mathf.FloorToInt(x);


        int z0 =
            Mathf.FloorToInt(z);


        int x1 =
            Mathf.Min(
                x0 + 1,
                size - 1
            );


        int z1 =
            Mathf.Min(
                z0 + 1,
                size - 1
            );


        float tx =
            x -
            x0;


        float tz =
            z -
            z0;


        float a =
            Mathf.Lerp(
                reconstructedHeights[z0, x0],
                reconstructedHeights[z0, x1],
                tx
            );


        float b =
            Mathf.Lerp(
                reconstructedHeights[z1, x0],
                reconstructedHeights[z1, x1],
                tx
            );


        return
            Mathf.Lerp(
                a,
                b,
                tz
            );
    }


    // ============================================================
    // SMOOTH RECONSTRUCTED HEIGHT
    // ============================================================

    private void SmoothReconstructedHeightField()
    {
        if (reconstructedHeights == null)
            return;


        int size =
            resolution + 1;


        float[,] smoothed =
            new float[
                size,
                size
            ];


        for (int z = 0;
             z < size;
             z++)
        {
            for (int x = 0;
                 x < size;
                 x++)
            {
                float average =
                    0f;


                int count =
                    0;


                for (int offsetZ = -1;
                     offsetZ <= 1;
                     offsetZ++)
                {
                    for (int offsetX = -1;
                         offsetX <= 1;
                         offsetX++)
                    {
                        int sampleX =
                            Mathf.Clamp(
                                x + offsetX,
                                0,
                                size - 1
                            );


                        int sampleZ =
                            Mathf.Clamp(
                                z + offsetZ,
                                0,
                                size - 1
                            );


                        average +=
                            reconstructedHeights[
                                sampleZ,
                                sampleX
                            ];


                        count++;
                    }
                }


                average /=
                    count;


                smoothed[z, x] =
                    Mathf.Lerp(
                        reconstructedHeights[z, x],
                        average,
                        smoothingStrength
                    );
            }
        }


        reconstructedHeights =
            smoothed;
    }


    // ============================================================
    // MATERIAL
    // ============================================================

    private void UpdateMaterial()
    {
        if (meshRenderer == null)
            return;


        meshRenderer.sharedMaterial =
            terrainMaterial;
    }


    // ============================================================
    // COLLIDER
    // ============================================================

    private void UpdateCollider()
    {
        if (!generateCollider)
        {
            if (meshCollider != null)
            {
                meshCollider.sharedMesh =
                    null;
            }

            return;
        }


        if (meshCollider == null)
        {
            meshCollider =
                GetComponent<MeshCollider>();


            if (meshCollider == null)
            {
                meshCollider =
                    gameObject.AddComponent<MeshCollider>();
            }
        }


        meshCollider.sharedMesh =
            null;


        meshCollider.sharedMesh =
            generatedMesh;
    }


    // ============================================================
    // PUBLIC HEIGHT ACCESS
    // ============================================================

    public float GetHeightAtUV(
        Vector2 uv)
    {
        if (reconstructedHeights == null)
            return heightOffset;


        return
            SampleHeight(
                uv.x,
                uv.y
            ) *
            heightScale +
            heightOffset;
    }
}
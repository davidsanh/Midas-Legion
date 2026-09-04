using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[ExecuteAlways]
public class WorldMapGenerator : MonoBehaviour
{
    // ============================================================
    // HEIGHT MAP
    // ============================================================

    [Header("Height Map")]

    [Tooltip("Black = low terrain, White = high terrain.")]
    [SerializeField]
    private Texture2D heightMap;


    // ============================================================
    // LAND / OCEAN MASK
    // ============================================================

    [Header("Land / Ocean Mask")]

    [Tooltip("White = land, Black = ocean. Used only to determine land/ocean.")]
    [SerializeField]
    private Texture2D landOceanMask;


    // ============================================================
    // GLOBAL MASK
    // ============================================================

    [Header("Global Mask")]

    [Tooltip("Controls which areas of the entire world exist. White = keep, Black = remove.")]
    [SerializeField]
    private Texture2D globalMask;

    [Tooltip("Global mask values at or above this threshold are kept. Values below it are removed.")]
    [Range(0f, 1f)]
    [SerializeField]
    private float globalMaskThreshold = 0.5f;


    // ============================================================
    // BATHYMETRY
    // ============================================================

    [Header("Bathymetry")]

    [Tooltip("NASA bathymetry map. Black = no depth, White = maximum depth.")]
    [SerializeField]
    private Texture2D bathymetryMap;

    [Tooltip("Maximum amount the ocean floor is lowered by the bathymetry map.")]
    [Min(0f)]
    [SerializeField]
    private float oceanDepthScale = 25f;


    // ============================================================
    // RESOLUTION
    // ============================================================

    [Header("Resolution")]

    [Tooltip("Base resolution used for Land, Ocean, and OceanDepth.")]
    [Range(2, 2048)]
    [SerializeField]
    private int resolution = 256;


    // ============================================================
    // COASTLINE SUBDIVISION
    // ============================================================

    [Header("Coastline Subdivision")]

    [Tooltip("Number of recursive subdivision passes near the coastline.")]
    [Range(0, 8)]
    [SerializeField]
    private int coastSubdivisionIterations = 2;

    [Tooltip("How close a land/ocean mask value must be to 0.5 to trigger coastline subdivision.")]
    [Range(0.001f, 0.5f)]
    [SerializeField]
    private float coastThreshold = 0.1f;


    // ============================================================
    // WORLD SIZE
    // ============================================================

    [Header("World Size")]

    [Tooltip("Width and depth of the generated world.")]
    [Min(0.01f)]
    [SerializeField]
    private float worldSize = 100f;


    // ============================================================
    // HEIGHT
    // ============================================================

    [Header("Height")]

    [Tooltip("Maximum vertical terrain height.")]
    [Min(0f)]
    [SerializeField]
    private float heightScale = 25f;

    [Tooltip("Power applied to the sampled height.")]
    [Range(0.1f, 5f)]
    [SerializeField]
    private float heightPower = 1f;


    // ============================================================
    // HEIGHT CURVE
    // ============================================================

    [Header("Height Curve")]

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

    [Tooltip("Number of smoothing passes.")]
    [Range(0, 10)]
    [SerializeField]
    private int smoothingIterations = 0;

    [Tooltip("Strength of each smoothing pass.")]
    [Range(0f, 1f)]
    [SerializeField]
    private float smoothingStrength = 0.5f;


    // ============================================================
    // MATERIALS
    // ============================================================

    [Header("Materials")]

    [SerializeField]
    private Material landMaterial;

    [SerializeField]
    private Material oceanMaterial;

    [SerializeField]
    private Material oceanDepthMaterial;


    // ============================================================
    // COASTLINE TRACKING
    // ============================================================

    /*
     * These are the exact UVs generated when the land/ocean mask
     * crosses 0.5.
     *
     * These correspond to actual coastline vertices added to the
     * Ocean mesh.
     *
     * OceanDepth uses this set to prevent NASA bathymetry from
     * affecting those coastline vertices.
     */
    private readonly HashSet<VertexKey> oceanCoastVertices =
        new HashSet<VertexKey>();


    // ============================================================
    // REFERENCES
    // ============================================================

    private Transform landTransform;
    private Transform oceanTransform;
    private Transform oceanDepthTransform;

    private MeshFilter landMeshFilter;
    private MeshRenderer landMeshRenderer;

    private MeshFilter oceanMeshFilter;
    private MeshRenderer oceanMeshRenderer;

    private MeshFilter oceanDepthMeshFilter;
    private MeshRenderer oceanDepthMeshRenderer;

    private Mesh landMesh;
    private Mesh oceanMesh;
    private Mesh oceanDepthMesh;


    // ============================================================
    // ENABLE
    // ============================================================

    private void OnEnable()
    {
        Initialize();
    }


    // ============================================================
    // VALIDATION
    // ============================================================

    private void OnValidate()
    {
        if (!isActiveAndEnabled)
            return;

        Initialize();
    }


    // ============================================================
    // INITIALIZATION
    // ============================================================

    private void Initialize()
    {
        EnsureChildObjects();
    }


    private void EnsureChildObjects()
    {
        landTransform =
            GetOrCreateChild("Land");

        oceanTransform =
            GetOrCreateChild("Ocean");

        oceanDepthTransform =
            GetOrCreateChild("OceanDepth");


        landMeshFilter =
            GetOrAddComponent<MeshFilter>(
                landTransform.gameObject
            );

        landMeshRenderer =
            GetOrAddComponent<MeshRenderer>(
                landTransform.gameObject
            );


        oceanMeshFilter =
            GetOrAddComponent<MeshFilter>(
                oceanTransform.gameObject
            );

        oceanMeshRenderer =
            GetOrAddComponent<MeshRenderer>(
                oceanTransform.gameObject
            );


        oceanDepthMeshFilter =
            GetOrAddComponent<MeshFilter>(
                oceanDepthTransform.gameObject
            );

        oceanDepthMeshRenderer =
            GetOrAddComponent<MeshRenderer>(
                oceanDepthTransform.gameObject
            );
    }


    private T GetOrAddComponent<T>(
        GameObject obj
    ) where T : Component
    {
        T component =
            obj.GetComponent<T>();

        if (component == null)
        {
            component =
                obj.AddComponent<T>();
        }

        return component;
    }


    private Transform GetOrCreateChild(
        string childName)
    {
        Transform child =
            transform.Find(childName);

        if (child != null)
            return child;


        GameObject obj =
            new GameObject(childName);

        obj.transform.SetParent(transform);

        obj.transform.localPosition =
            Vector3.zero;

        obj.transform.localRotation =
            Quaternion.identity;

        obj.transform.localScale =
            Vector3.one;


        return obj.transform;
    }


    // ============================================================
    // GENERATION
    // ============================================================

    [ContextMenu("Generate Terrain")]
    public void GenerateTerrain()
    {
        if (!ValidateInputs())
            return;


        resolution =
            Mathf.Max(
                2,
                resolution
            );


        // --------------------------------------------------------
        // RESET COASTLINE TRACKING
        // --------------------------------------------------------

        oceanCoastVertices.Clear();


        // --------------------------------------------------------
        // CREATE LAND + OCEAN
        // --------------------------------------------------------

        CreateSurfaceMeshes(
            out landMesh,
            out oceanMesh
        );


        // --------------------------------------------------------
        // CREATE OCEAN DEPTH
        // --------------------------------------------------------

        CreateOceanDepthMesh(
            out oceanDepthMesh
        );


        // --------------------------------------------------------
        // ASSIGN MESHES
        // --------------------------------------------------------

        landMeshFilter.sharedMesh =
            landMesh;

        oceanMeshFilter.sharedMesh =
            oceanMesh;

        oceanDepthMeshFilter.sharedMesh =
            oceanDepthMesh;


        // --------------------------------------------------------
        // ASSIGN MATERIALS
        // --------------------------------------------------------

        landMeshRenderer.sharedMaterial =
            landMaterial;

        oceanMeshRenderer.sharedMaterial =
            oceanMaterial;

        oceanDepthMeshRenderer.sharedMaterial =
            oceanDepthMaterial;


        // --------------------------------------------------------
        // DEBUG
        // --------------------------------------------------------

        Debug.Log(
            $"WorldMapGenerator generated. " +
            $"Land: {landMesh.vertexCount} verts / " +
            $"{landMesh.triangles.Length / 3} tris | " +
            $"Ocean: {oceanMesh.vertexCount} verts / " +
            $"{oceanMesh.triangles.Length / 3} tris | " +
            $"Ocean Depth: {oceanDepthMesh.vertexCount} verts / " +
            $"{oceanDepthMesh.triangles.Length / 3} tris | " +
            $"Locked Coast Vertices: {oceanCoastVertices.Count}",
            this
        );
    }


    private bool ValidateInputs()
    {
        if (heightMap == null)
        {
            Debug.LogWarning(
                "WorldMapGenerator: Height Map is missing.",
                this
            );

            return false;
        }


        if (landOceanMask == null)
        {
            Debug.LogWarning(
                "WorldMapGenerator: Land/Ocean Mask is missing.",
                this
            );

            return false;
        }


        if (bathymetryMap == null)
        {
            Debug.LogWarning(
                "WorldMapGenerator: Bathymetry Map is missing.",
                this
            );

            return false;
        }


        return true;
    }


    // ============================================================
    // CREATE LAND / OCEAN
    // ============================================================

    private void CreateSurfaceMeshes(
        out Mesh land,
        out Mesh ocean)
    {
        List<Vector3> landVertices =
            new List<Vector3>();

        List<Vector2> landUVs =
            new List<Vector2>();

        List<int> landTriangles =
            new List<int>();


        List<Vector3> oceanVertices =
            new List<Vector3>();

        List<Vector2> oceanUVs =
            new List<Vector2>();

        List<int> oceanTriangles =
            new List<int>();


        Dictionary<VertexKey, int> landLookup =
            new Dictionary<VertexKey, int>();

        Dictionary<VertexKey, int> oceanLookup =
            new Dictionary<VertexKey, int>();


        float step =
            1f / resolution;


        for (int y = 0; y < resolution; y++)
        {
            for (int x = 0; x < resolution; x++)
            {
                Vector2 uv00 =
                    new Vector2(
                        x * step,
                        y * step
                    );

                Vector2 uv10 =
                    new Vector2(
                        (x + 1) * step,
                        y * step
                    );

                Vector2 uv01 =
                    new Vector2(
                        x * step,
                        (y + 1) * step
                    );

                Vector2 uv11 =
                    new Vector2(
                        (x + 1) * step,
                        (y + 1) * step
                    );


                // ------------------------------------------------
                // TRIANGLE 1
                // ------------------------------------------------

                ProcessSurfaceTriangle(
                    uv00,
                    uv01,
                    uv11,
                    0,

                    landVertices,
                    landUVs,
                    landTriangles,
                    landLookup,

                    oceanVertices,
                    oceanUVs,
                    oceanTriangles,
                    oceanLookup
                );


                // ------------------------------------------------
                // TRIANGLE 2
                // ------------------------------------------------

                ProcessSurfaceTriangle(
                    uv00,
                    uv11,
                    uv10,
                    0,

                    landVertices,
                    landUVs,
                    landTriangles,
                    landLookup,

                    oceanVertices,
                    oceanUVs,
                    oceanTriangles,
                    oceanLookup
                );
            }
        }


        land =
            CreateMesh(
                "LandMesh",
                landVertices,
                landUVs,
                landTriangles
            );


        ocean =
            CreateMesh(
                "OceanMesh",
                oceanVertices,
                oceanUVs,
                oceanTriangles
            );
    }


    // ============================================================
    // PROCESS SURFACE TRIANGLE
    // ============================================================

    private void ProcessSurfaceTriangle(
        Vector2 uv0,
        Vector2 uv1,
        Vector2 uv2,
        int depth,

        List<Vector3> landVertices,
        List<Vector2> landUVs,
        List<int> landTriangles,
        Dictionary<VertexKey, int> landLookup,

        List<Vector3> oceanVertices,
        List<Vector2> oceanUVs,
        List<int> oceanTriangles,
        Dictionary<VertexKey, int> oceanLookup)
    {
        // --------------------------------------------------------
        // GLOBAL MASK
        // --------------------------------------------------------

        float g0 =
            SampleGlobalMask(uv0);

        float g1 =
            SampleGlobalMask(uv1);

        float g2 =
            SampleGlobalMask(uv2);


        bool keep0 =
            g0 >= globalMaskThreshold;

        bool keep1 =
            g1 >= globalMaskThreshold;

        bool keep2 =
            g2 >= globalMaskThreshold;


        // --------------------------------------------------------
        // GLOBAL MASK CLIPPING
        // --------------------------------------------------------
        //
        // A triangle is retained only if all of its vertices are
        // inside the global mask.
        //
        // Coastline subdivision happens before this test, meaning
        // the global mask naturally benefits from the same base
        // resolution/subdivision structure.
        //
        // --------------------------------------------------------

        if (!keep0 || !keep1 || !keep2)
        {
            return;
        }


        // --------------------------------------------------------
        // LAND / OCEAN MASK
        // --------------------------------------------------------

        float m0 =
            SampleMask(uv0);

        float m1 =
            SampleMask(uv1);

        float m2 =
            SampleMask(uv2);


        bool l0 =
            m0 >= 0.5f;

        bool l1 =
            m1 >= 0.5f;

        bool l2 =
            m2 >= 0.5f;


        bool mixed =
            l0 != l1 ||
            l1 != l2 ||
            l2 != l0;


        Vector2 center =
            (uv0 + uv1 + uv2) / 3f;


        bool nearCoast =
            IsNearCoast(m0) ||
            IsNearCoast(m1) ||
            IsNearCoast(m2) ||
            IsNearCoast(
                SampleMask(center)
            );


        // --------------------------------------------------------
        // COAST SUBDIVISION
        // --------------------------------------------------------

        if (
            depth < coastSubdivisionIterations &&
            (mixed || nearCoast)
        )
        {
            Vector2 uv01 =
                (uv0 + uv1) * 0.5f;

            Vector2 uv12 =
                (uv1 + uv2) * 0.5f;

            Vector2 uv20 =
                (uv2 + uv0) * 0.5f;


            ProcessSurfaceTriangle(
                uv0,
                uv01,
                uv20,
                depth + 1,

                landVertices,
                landUVs,
                landTriangles,
                landLookup,

                oceanVertices,
                oceanUVs,
                oceanTriangles,
                oceanLookup
            );


            ProcessSurfaceTriangle(
                uv01,
                uv1,
                uv12,
                depth + 1,

                landVertices,
                landUVs,
                landTriangles,
                landLookup,

                oceanVertices,
                oceanUVs,
                oceanTriangles,
                oceanLookup
            );


            ProcessSurfaceTriangle(
                uv20,
                uv12,
                uv2,
                depth + 1,

                landVertices,
                landUVs,
                landTriangles,
                landLookup,

                oceanVertices,
                oceanUVs,
                oceanTriangles,
                oceanLookup
            );


            ProcessSurfaceTriangle(
                uv01,
                uv12,
                uv20,
                depth + 1,

                landVertices,
                landUVs,
                landTriangles,
                landLookup,

                oceanVertices,
                oceanUVs,
                oceanTriangles,
                oceanLookup
            );


            return;
        }


        // --------------------------------------------------------
        // LAND
        // --------------------------------------------------------

        ClipTriangle(
            uv0,
            m0,

            uv1,
            m1,

            uv2,
            m2,

            true,

            landVertices,
            landUVs,
            landTriangles,
            landLookup,

            null
        );


        // --------------------------------------------------------
        // OCEAN
        // --------------------------------------------------------

        ClipTriangle(
            uv0,
            m0,

            uv1,
            m1,

            uv2,
            m2,

            false,

            oceanVertices,
            oceanUVs,
            oceanTriangles,
            oceanLookup,

            oceanCoastVertices
        );
    }


    // ============================================================
    // CLIP TRIANGLE
    // ============================================================

    private void ClipTriangle(
        Vector2 uv0,
        float m0,

        Vector2 uv1,
        float m1,

        Vector2 uv2,
        float m2,

        bool keepLand,

        List<Vector3> vertices,
        List<Vector2> uvs,
        List<int> triangles,
        Dictionary<VertexKey, int> lookup,

        HashSet<VertexKey> coastVertices)
    {
        List<Vector2> polygon =
            new List<Vector2>(6);


        AddClippedVertex(
            uv0,
            m0,
            keepLand,
            polygon
        );


        AddEdgeIntersection(
            uv0,
            m0,
            uv1,
            m1,
            keepLand,
            polygon,
            coastVertices
        );


        AddClippedVertex(
            uv1,
            m1,
            keepLand,
            polygon
        );


        AddEdgeIntersection(
            uv1,
            m1,
            uv2,
            m2,
            keepLand,
            polygon,
            coastVertices
        );


        AddClippedVertex(
            uv2,
            m2,
            keepLand,
            polygon
        );


        AddEdgeIntersection(
            uv2,
            m2,
            uv0,
            m0,
            keepLand,
            polygon,
            coastVertices
        );


        RemoveDuplicatePolygonVertices(
            polygon
        );


        if (polygon.Count < 3)
            return;


        Vector2 root =
            polygon[0];


        for (
            int i = 1;
            i < polygon.Count - 1;
            i++)
        {
            AddTriangle(
                root,
                polygon[i],
                polygon[i + 1],

                vertices,
                uvs,
                triangles,
                lookup
            );
        }
    }


    // ============================================================
    // ADD CLIPPED VERTEX
    // ============================================================

    private void AddClippedVertex(
        Vector2 uv,
        float mask,
        bool keepLand,
        List<Vector2> polygon)
    {
        bool isLand =
            mask >= 0.5f;


        if (isLand == keepLand)
        {
            polygon.Add(uv);
        }
    }


    // ============================================================
    // EDGE INTERSECTION
    // ============================================================

    private void AddEdgeIntersection(
        Vector2 uvA,
        float maskA,

        Vector2 uvB,
        float maskB,

        bool keepLand,
        List<Vector2> polygon,

        HashSet<VertexKey> coastVertices)
    {
        bool landA =
            maskA >= 0.5f;

        bool landB =
            maskB >= 0.5f;


        if (landA == landB)
            return;


        float denominator =
            maskB - maskA;


        if (
            Mathf.Abs(
                denominator
            ) < 0.000001f)
        {
            return;
        }


        float t =
            (0.5f - maskA) /
            denominator;


        t =
            Mathf.Clamp01(t);


        Vector2 coastUV =
            Vector2.Lerp(
                uvA,
                uvB,
                t
            );


        polygon.Add(
            coastUV
        );


        // --------------------------------------------------------
        // RECORD ACTUAL OCEAN COAST VERTEX
        // --------------------------------------------------------

        if (
            !keepLand &&
            coastVertices != null
        )
        {
            coastVertices.Add(
                new VertexKey(
                    coastUV
                )
            );
        }
    }


    // ============================================================
    // REMOVE DUPLICATE POLYGON VERTICES
    // ============================================================

    private void RemoveDuplicatePolygonVertices(
        List<Vector2> polygon)
    {
        for (
            int i = polygon.Count - 1;
            i >= 0;
            i--)
        {
            int previous =
                (i - 1 + polygon.Count) %
                polygon.Count;


            if (
                Vector2.Distance(
                    polygon[i],
                    polygon[previous]
                ) < 0.000001f
            )
            {
                polygon.RemoveAt(i);
            }
        }
    }


    // ============================================================
    // CREATE OCEAN DEPTH
    // ============================================================

    private void CreateOceanDepthMesh(
        out Mesh mesh)
    {
        List<Vector3> vertices =
            new List<Vector3>();

        List<Vector2> uvs =
            new List<Vector2>();

        List<int> triangles =
            new List<int>();


        Dictionary<VertexKey, int> lookup =
            new Dictionary<VertexKey, int>();


        if (oceanMesh == null)
        {
            mesh =
                CreateMesh(
                    "OceanDepthMesh",
                    vertices,
                    uvs,
                    triangles
                );

            return;
        }


        // --------------------------------------------------------
        // GET OCEAN TOPOLOGY
        // --------------------------------------------------------

        Vector2[] sourceUVs =
            oceanMesh.uv;

        int[] sourceTriangles =
            oceanMesh.triangles;


        // --------------------------------------------------------
        // COPY OCEAN MESH
        // --------------------------------------------------------
        //
        // Ocean already contains the global mask clipping, so
        // OceanDepth automatically inherits the exact same
        // geographic boundaries.
        //
        // --------------------------------------------------------

        for (
            int i = 0;
            i < sourceTriangles.Length;
            i += 3)
        {
            Vector2 uv0 =
                sourceUVs[
                    sourceTriangles[i]
                ];

            Vector2 uv1 =
                sourceUVs[
                    sourceTriangles[i + 1]
                ];

            Vector2 uv2 =
                sourceUVs[
                    sourceTriangles[i + 2]
                ];


            AddOceanDepthTriangle(
                uv0,
                uv1,
                uv2,

                vertices,
                uvs,
                triangles,
                lookup
            );
        }


        // --------------------------------------------------------
        // APPLY BATHYMETRY
        // --------------------------------------------------------

        ApplyBathymetry(
            vertices,
            uvs
        );


        // --------------------------------------------------------
        // CREATE FINAL MESH
        // --------------------------------------------------------

        mesh =
            CreateMesh(
                "OceanDepthMesh",
                vertices,
                uvs,
                triangles
            );
    }


    // ============================================================
    // APPLY BATHYMETRY
    // ============================================================

    private void ApplyBathymetry(
        List<Vector3> vertices,
        List<Vector2> uvs)
    {
        int affectedCount = 0;
        int lockedCount = 0;


        for (int i = 0; i < vertices.Count; i++)
        {
            VertexKey key =
                new VertexKey(
                    uvs[i]
                );


            // ----------------------------------------------------
            // COASTLINE IS COMPLETELY LOCKED
            // ----------------------------------------------------

            if (
                oceanCoastVertices.Contains(
                    key
                )
            )
            {
                lockedCount++;
                continue;
            }


            // ----------------------------------------------------
            // NASA BATHYMETRY
            // ----------------------------------------------------

            Vector3 position =
                vertices[i];


            float bathymetry =
                SampleBathymetry(
                    uvs[i]
                );


            position.y -=
                bathymetry *
                oceanDepthScale;


            vertices[i] =
                position;


            affectedCount++;
        }


        Debug.Log(
            $"OceanDepth bathymetry applied. " +
            $"Affected: {affectedCount} | " +
            $"Locked Coast: {lockedCount}",
            this
        );
    }


    // ============================================================
    // ADD OCEAN DEPTH TRIANGLE
    // ============================================================

    private void AddOceanDepthTriangle(
        Vector2 uv0,
        Vector2 uv1,
        Vector2 uv2,

        List<Vector3> vertices,
        List<Vector2> uvs,
        List<int> triangles,
        Dictionary<VertexKey, int> lookup)
    {
        int i0 =
            AddOceanDepthVertex(
                uv0,
                vertices,
                uvs,
                lookup
            );

        int i1 =
            AddOceanDepthVertex(
                uv1,
                vertices,
                uvs,
                lookup
            );

        int i2 =
            AddOceanDepthVertex(
                uv2,
                vertices,
                uvs,
                lookup
            );


        triangles.Add(i0);
        triangles.Add(i1);
        triangles.Add(i2);
    }


    // ============================================================
    // ADD OCEAN DEPTH VERTEX
    // ============================================================

    private int AddOceanDepthVertex(
        Vector2 uv,

        List<Vector3> vertices,
        List<Vector2> uvs,

        Dictionary<VertexKey, int> lookup)
    {
        VertexKey key =
            new VertexKey(uv);


        if (
            lookup.TryGetValue(
                key,
                out int existing)
        )
        {
            return existing;
        }


        Vector3 position =
            GetWorldPosition(
                uv
            );


        int index =
            vertices.Count;


        vertices.Add(
            position
        );

        uvs.Add(
            uv
        );


        lookup.Add(
            key,
            index
        );


        return index;
    }


    // ============================================================
    // ADD SURFACE TRIANGLE
    // ============================================================

    private void AddTriangle(
        Vector2 uv0,
        Vector2 uv1,
        Vector2 uv2,

        List<Vector3> vertices,
        List<Vector2> uvs,
        List<int> triangles,
        Dictionary<VertexKey, int> lookup)
    {
        int i0 =
            AddSurfaceVertex(
                uv0,
                vertices,
                uvs,
                lookup
            );

        int i1 =
            AddSurfaceVertex(
                uv1,
                vertices,
                uvs,
                lookup
            );

        int i2 =
            AddSurfaceVertex(
                uv2,
                vertices,
                uvs,
                lookup
            );


        triangles.Add(i0);
        triangles.Add(i1);
        triangles.Add(i2);
    }


    // ============================================================
    // ADD SURFACE VERTEX
    // ============================================================

    private int AddSurfaceVertex(
        Vector2 uv,

        List<Vector3> vertices,
        List<Vector2> uvs,

        Dictionary<VertexKey, int> lookup)
    {
        VertexKey key =
            new VertexKey(uv);


        if (
            lookup.TryGetValue(
                key,
                out int existing)
        )
        {
            return existing;
        }


        Vector3 position =
            GetWorldPosition(
                uv
            );


        int index =
            vertices.Count;


        vertices.Add(
            position
        );

        uvs.Add(
            uv
        );


        lookup.Add(
            key,
            index
        );


        return index;
    }


    // ============================================================
    // WORLD POSITION
    // ============================================================

    private Vector3 GetWorldPosition(
        Vector2 uv)
    {
        float x =
            (uv.x - 0.5f) *
            worldSize;

        float z =
            (uv.y - 0.5f) *
            worldSize;


        float height =
            SampleHeight(
                uv
            );


        float y =
            height *
            heightScale;


        return new Vector3(
            x,
            y,
            z
        );
    }


    // ============================================================
    // SAMPLE HEIGHT
    // ============================================================

    private float SampleHeight(
        Vector2 uv)
    {
        float value =
            heightMap.GetPixelBilinear(
                Mathf.Clamp01(uv.x),
                Mathf.Clamp01(uv.y)
            ).grayscale;


        value =
            Mathf.Pow(
                Mathf.Clamp01(value),
                heightPower
            );


        if (
            smoothingIterations > 0 &&
            smoothingStrength > 0f
        )
        {
            value =
                SmoothHeight(
                    uv,
                    value
                );
        }


        if (heightCurve != null)
        {
            value =
                heightCurve.Evaluate(
                    Mathf.Clamp01(value)
                );
        }


        return Mathf.Clamp01(
            value
        );
    }


    // ============================================================
    // SMOOTH HEIGHT
    // ============================================================

    private float SmoothHeight(
        Vector2 uv,
        float originalValue)
    {
        float value =
            originalValue;


        for (
            int iteration = 0;
            iteration < smoothingIterations;
            iteration++)
        {
            float sum = 0f;
            int count = 0;


            for (
                int y = -1;
                y <= 1;
                y++)
            {
                for (
                    int x = -1;
                    x <= 1;
                    x++)
                {
                    Vector2 offset =
                        new Vector2(
                            (float)x /
                            heightMap.width,

                            (float)y /
                            heightMap.height
                        );


                    sum +=
                        heightMap.GetPixelBilinear(
                            Mathf.Clamp01(
                                uv.x + offset.x
                            ),

                            Mathf.Clamp01(
                                uv.y + offset.y
                            )
                        ).grayscale;


                    count++;
                }
            }


            float average =
                sum / count;


            value =
                Mathf.Lerp(
                    value,
                    average,
                    smoothingStrength
                );
        }


        return value;
    }


    // ============================================================
    // SAMPLE LAND / OCEAN MASK
    // ============================================================

    private float SampleMask(
        Vector2 uv)
    {
        return landOceanMask.GetPixelBilinear(
            Mathf.Clamp01(uv.x),
            Mathf.Clamp01(uv.y)
        ).grayscale;
    }


    // ============================================================
    // SAMPLE GLOBAL MASK
    // ============================================================

    private float SampleGlobalMask(
        Vector2 uv)
    {
        // --------------------------------------------------------
        // NO GLOBAL MASK = KEEP EVERYTHING
        // --------------------------------------------------------

        if (globalMask == null)
            return 1f;


        return globalMask.GetPixelBilinear(
            Mathf.Clamp01(uv.x),
            Mathf.Clamp01(uv.y)
        ).grayscale;
    }


    // ============================================================
    // SAMPLE BATHYMETRY
    // ============================================================

    private float SampleBathymetry(
        Vector2 uv)
    {
        if (bathymetryMap == null)
            return 0f;


        return bathymetryMap.GetPixelBilinear(
            Mathf.Clamp01(uv.x),
            Mathf.Clamp01(uv.y)
        ).grayscale;
    }


    // ============================================================
    // NEAR COAST
    // ============================================================

    private bool IsNearCoast(
        float maskValue)
    {
        return Mathf.Abs(
            maskValue - 0.5f
        ) <= coastThreshold;
    }


    // ============================================================
    // CREATE MESH
    // ============================================================

    private Mesh CreateMesh(
        string meshName,

        List<Vector3> vertices,
        List<Vector2> uvs,
        List<int> triangles)
    {
        Mesh mesh =
            new Mesh();


        mesh.name =
            meshName;


        if (vertices.Count > 65535)
        {
            mesh.indexFormat =
                IndexFormat.UInt32;
        }


        mesh.SetVertices(
            vertices
        );

        mesh.SetUVs(
            0,
            uvs
        );

        mesh.SetTriangles(
            triangles,
            0
        );


        mesh.RecalculateNormals();
        mesh.RecalculateBounds();


        return mesh;
    }


    // ============================================================
    // VERTEX KEY
    // ============================================================

    private readonly struct VertexKey :
        System.IEquatable<VertexKey>
    {
        private readonly int x;
        private readonly int y;


        private const float Precision =
            1000000f;


        public VertexKey(
            Vector2 uv)
        {
            x =
                Mathf.RoundToInt(
                    uv.x * Precision
                );

            y =
                Mathf.RoundToInt(
                    uv.y * Precision
                );
        }


        public bool Equals(
            VertexKey other)
        {
            return
                x == other.x &&
                y == other.y;
        }


        public override bool Equals(
            object obj)
        {
            return
                obj is VertexKey other &&
                Equals(other);
        }


        public override int GetHashCode()
        {
            unchecked
            {
                return
                    (x * 397) ^ y;
            }
        }
    }


    // ============================================================
    // ACCESSORS
    // ============================================================

    public Texture2D GetHeightMap()
    {
        return heightMap;
    }


    public Texture2D GetLandOceanMask()
    {
        return landOceanMask;
    }


    public Texture2D GetGlobalMask()
    {
        return globalMask;
    }


    public Texture2D GetBathymetryMap()
    {
        return bathymetryMap;
    }


    public Mesh GetLandMesh()
    {
        return landMesh;
    }


    public Mesh GetOceanMesh()
    {
        return oceanMesh;
    }


    public Mesh GetOceanDepthMesh()
    {
        return oceanDepthMesh;
    }


    public float GetHeightAtUV(
        Vector2 uv)
    {
        return GetWorldPosition(
            uv
        ).y;
    }


    public float GetOceanDepthAtUV(
        Vector2 uv)
    {
        Vector3 position =
            GetWorldPosition(
                uv
            );


        float bathymetry =
            SampleBathymetry(
                uv
            );


        position.y -=
            bathymetry *
            oceanDepthScale;


        return position.y;
    }
}
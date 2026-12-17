using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[ExecuteAlways]
public class WorldMapGenerator : MonoBehaviour
{
    [Header("Height Map")]

    [Tooltip("Black = low terrain, White = high terrain.")]
    [SerializeField]
    private Texture2D heightMap;


    [Header("Land / Ocean Mask")]

    [Tooltip("White = land, Black = ocean. Used only to determine land/ocean.")]
    [SerializeField]
    private Texture2D landOceanMask;


    [Header("Global Mask")]

    [Tooltip("Controls which areas of the entire world exist. White = keep, Black = remove.")]
    [SerializeField]
    private Texture2D globalMask;

    [Tooltip("Global mask values at or above this threshold are kept.")]
    [Range(0f, 1f)]
    [SerializeField]
    private float globalMaskThreshold = 0.5f;


    [Header("Bathymetry")]

    [Tooltip("NASA bathymetry map. Black = no depth, White = maximum depth.")]
    [SerializeField]
    private Texture2D bathymetryMap;

    [Tooltip("Maximum amount the ocean floor is lowered by the bathymetry map.")]
    [Min(0f)]
    [SerializeField]
    private float oceanDepthScale = 25f;


    [Header("Resolution")]

    [Tooltip("Resolution of the Land mesh.")]
    [Range(2, 2048)]
    [SerializeField]
    private int landResolution = 256;

    [Tooltip("Resolution of the Ocean mesh.")]
    [Range(2, 2048)]
    [SerializeField]
    private int oceanResolution = 256;

    [Tooltip("Resolution of the Ocean Depth mesh.")]
    [Range(2, 2048)]
    [SerializeField]
    private int oceanDepthResolution = 256;

    [Header("Vertex Reduction")]
    [SerializeField] private bool reduceFlatVertices = true;
    [Tooltip("Maximum height error in local units when simplifying land and the ocean surface.")]
    [SerializeField, Min(0f)] private float maximumVertexHeightError = .001f;
    [Tooltip("Maximum height error in local units when simplifying bathymetry away from the protected coastline.")]
    [SerializeField, Min(0f)] private float maximumOceanDepthHeightError = .004f;

    [Header("Coastline Subdivision")]

    [Tooltip("Number of recursive subdivision passes near the coastline.")]
    [Range(0, 8)]
    [SerializeField]
    private int coastSubdivisionIterations = 2;

    [Tooltip("How close a land/ocean mask value must be to 0.5 to trigger coastline subdivision.")]
    [Range(0.001f, 0.5f)]
    [SerializeField]
    private float coastThreshold = 0.1f;


    [Header("World Size")]

    [Tooltip("Width and depth of the generated world.")]
    [Min(0.01f)]
    [SerializeField]
    private float worldSize = 100f;


    [Header("Height")]

    [Tooltip("Maximum vertical terrain height.")]
    [Min(0f)]
    [SerializeField]
    private float heightScale = 25f;

    [Tooltip("Power applied to the sampled height.")]
    [Range(0.1f, 5f)]
    [SerializeField]
    private float heightPower = 1f;


    [Header("Height Curve")]

    [SerializeField]
    private AnimationCurve heightCurve =
        new AnimationCurve(
            new Keyframe(0f, 0f),
            new Keyframe(1f, 1f)
        );


    [Header("Smoothing")]

    [Tooltip("Number of smoothing passes.")]
    [Range(0, 10)]
    [SerializeField]
    private int smoothingIterations = 0;

    [Tooltip("Strength of each smoothing pass.")]
    [Range(0f, 1f)]
    [SerializeField]
    private float smoothingStrength = 0.5f;


    [Header("Materials")]

    [SerializeField]
    private Material landMaterial;

    [SerializeField]
    private Material oceanMaterial;

    [SerializeField]
    private Material oceanDepthMaterial;


    private readonly HashSet<VertexKey> oceanCoastVertices =
        new HashSet<VertexKey>();
    private readonly HashSet<VertexKey> protectedCoastVertices = new HashSet<VertexKey>();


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

    // Clipping completes before the next triangle is processed, so one buffer is sufficient.
    private readonly List<Vector2> clippingPolygon = new List<Vector2>(6);


    private void OnEnable()
    {
        Initialize();
    }


    private void OnValidate()
    {
        if (!isActiveAndEnabled)
            return;

        Initialize();
    }


    private void Initialize()
    {
        EnsureChildObjects();
    }


    private void EnsureChildObjects()
    {
        landTransform = GetOrCreateChild("Land");
        oceanTransform = GetOrCreateChild("Ocean");
        oceanDepthTransform = GetOrCreateChild("OceanDepth");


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


    [ContextMenu("Generate Terrain")]
    public void GenerateTerrain()
    {
        if (!ValidateInputs())
            return;

        Initialize();


        landResolution =
            Mathf.Max(
                2,
                landResolution
            );

        oceanResolution =
            Mathf.Max(
                2,
                oceanResolution
            );

        oceanDepthResolution =
            Mathf.Max(
                2,
                oceanDepthResolution
            );


        oceanCoastVertices.Clear();
        protectedCoastVertices.Clear();


        CreateLandMesh(
            out Mesh newLandMesh
        );


        CreateOceanMesh(
            out Mesh newOceanMesh
        );


        Mesh newOceanDepthMesh;
        if (oceanResolution == oceanDepthResolution)
            CreateOceanDepthFromSurface(newOceanMesh, out newOceanDepthMesh);
        else
            CreateOceanDepthMesh(out newOceanDepthMesh);

        uint oceanDepthTrianglesBeforeReduction = newOceanDepthMesh.GetIndexCount(0) / 3;
        if (reduceFlatVertices)
        {
            WorldMapVertexReducer.Reduce(newLandMesh, maximumVertexHeightError, IsProtectedCoastVertex);
            WorldMapVertexReducer.Reduce(newOceanMesh, maximumVertexHeightError, IsProtectedCoastVertex);
            WorldMapVertexReducer.Reduce(newOceanDepthMesh, maximumOceanDepthHeightError, IsProtectedCoastVertex);
        }

        // Only release meshes owned by this component, never imported or saved mesh assets.
        ReleaseGeneratedMesh(landMesh);
        ReleaseGeneratedMesh(oceanMesh);
        ReleaseGeneratedMesh(oceanDepthMesh);
        landMesh = newLandMesh;
        oceanMesh = newOceanMesh;
        oceanDepthMesh = newOceanDepthMesh;


        landMeshFilter.sharedMesh =
            landMesh;

        oceanMeshFilter.sharedMesh =
            oceanMesh;

        oceanDepthMeshFilter.sharedMesh =
            oceanDepthMesh;


        landMeshRenderer.sharedMaterial =
            landMaterial;

        oceanMeshRenderer.sharedMaterial =
            oceanMaterial;

        oceanDepthMeshRenderer.sharedMaterial =
            oceanDepthMaterial;


        Debug.Log(
            $"WorldMapGenerator generated. " +
            $"Land: {landMesh.vertexCount} verts / " +
            $"{landMesh.GetIndexCount(0) / 3} tris | " +
            $"Ocean: {oceanMesh.vertexCount} verts / " +
            $"{oceanMesh.GetIndexCount(0) / 3} tris | " +
            $"Ocean Depth: {oceanDepthMesh.vertexCount} verts / " +
            $"{oceanDepthTrianglesBeforeReduction} → {oceanDepthMesh.GetIndexCount(0) / 3} tris | " +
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


        if (!heightMap.isReadable || !landOceanMask.isReadable || !bathymetryMap.isReadable ||
            (globalMask != null && !globalMask.isReadable))
        {
            Debug.LogWarning("WorldMapGenerator: Enable Read/Write on all input textures.", this);
            return false;
        }

        return true;
    }


    private void CreateLandMesh(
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


        float step =
            1f / landResolution;


        for (int y = 0; y < landResolution; y++)
        {
            for (int x = 0; x < landResolution; x++)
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


                ProcessLandTriangle(
                    uv00,
                    uv01,
                    uv11,
                    0,

                    vertices,
                    uvs,
                    triangles,
                    lookup
                );


                ProcessLandTriangle(
                    uv00,
                    uv11,
                    uv10,
                    0,

                    vertices,
                    uvs,
                    triangles,
                    lookup
                );
            }
        }


        mesh =
            CreateMesh(
                "LandMesh",
                vertices,
                uvs,
                triangles
            );
    }


    private void CreateOceanMesh(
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


        float step =
            1f / oceanResolution;


        for (int y = 0; y < oceanResolution; y++)
        {
            for (int x = 0; x < oceanResolution; x++)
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


                ProcessOceanTriangle(
                    uv00,
                    uv01,
                    uv11,
                    0,

                    vertices,
                    uvs,
                    triangles,
                    lookup
                );


                ProcessOceanTriangle(
                    uv00,
                    uv11,
                    uv10,
                    0,

                    vertices,
                    uvs,
                    triangles,
                    lookup
                );
            }
        }


        mesh =
            CreateMesh(
                "OceanMesh",
                vertices,
                uvs,
                triangles
            );
    }


    private void ProcessLandTriangle(
        Vector2 uv0,
        Vector2 uv1,
        Vector2 uv2,
        int depth,

        List<Vector3> vertices,
        List<Vector2> uvs,
        List<int> triangles,
        Dictionary<VertexKey, int> lookup)
    {
        float g0 =
            SampleGlobalMask(uv0);

        float g1 =
            SampleGlobalMask(uv1);

        float g2 =
            SampleGlobalMask(uv2);


        if (
            g0 < globalMaskThreshold ||
            g1 < globalMaskThreshold ||
            g2 < globalMaskThreshold)
        {
            return;
        }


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


        int coastlineStart = reduceFlatVertices && (mixed || m0 == .5f || m1 == .5f || m2 == .5f)
            ? triangles.Count : -1;

        // No coastline proximity samples are needed once subdivision is exhausted.
        // Mixed triangles already require subdivision, so avoid their centroid sample too.
        if (depth < coastSubdivisionIterations &&
            (mixed || IsNearCoast(m0) || IsNearCoast(m1) || IsNearCoast(m2) ||
             IsNearCoast(SampleMask((uv0 + uv1 + uv2) / 3f))))
        {
            Vector2 uv01 =
                (uv0 + uv1) * 0.5f;

            Vector2 uv12 =
                (uv1 + uv2) * 0.5f;

            Vector2 uv20 =
                (uv2 + uv0) * 0.5f;


            ProcessLandTriangle(
                uv0,
                uv01,
                uv20,
                depth + 1,

                vertices,
                uvs,
                triangles,
                lookup
            );

            ProcessLandTriangle(
                uv01,
                uv1,
                uv12,
                depth + 1,

                vertices,
                uvs,
                triangles,
                lookup
            );

            ProcessLandTriangle(
                uv20,
                uv12,
                uv2,
                depth + 1,

                vertices,
                uvs,
                triangles,
                lookup
            );

            ProcessLandTriangle(
                uv01,
                uv12,
                uv20,
                depth + 1,

                vertices,
                uvs,
                triangles,
                lookup
            );

            ProtectCoastSubdivision(coastlineStart, triangles, uvs);
            return;
        }


        ClipTriangle(
            uv0,
            m0,

            uv1,
            m1,

            uv2,
            m2,

            true,

            vertices,
            uvs,
            triangles,
            lookup,

            null
        );
        ProtectCoastSubdivision(coastlineStart, triangles, uvs);
    }


    private void ProcessOceanTriangle(
        Vector2 uv0,
        Vector2 uv1,
        Vector2 uv2,
        int depth,

        List<Vector3> vertices,
        List<Vector2> uvs,
        List<int> triangles,
        Dictionary<VertexKey, int> lookup)
    {
        float g0 =
            SampleGlobalMask(uv0);

        float g1 =
            SampleGlobalMask(uv1);

        float g2 =
            SampleGlobalMask(uv2);


        if (
            g0 < globalMaskThreshold ||
            g1 < globalMaskThreshold ||
            g2 < globalMaskThreshold)
        {
            return;
        }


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


        int coastlineStart = reduceFlatVertices && (mixed || m0 == .5f || m1 == .5f || m2 == .5f)
            ? triangles.Count : -1;

        // No coastline proximity samples are needed once subdivision is exhausted.
        // Mixed triangles already require subdivision, so avoid their centroid sample too.
        if (depth < coastSubdivisionIterations &&
            (mixed || IsNearCoast(m0) || IsNearCoast(m1) || IsNearCoast(m2) ||
             IsNearCoast(SampleMask((uv0 + uv1 + uv2) / 3f))))
        {
            Vector2 uv01 =
                (uv0 + uv1) * 0.5f;

            Vector2 uv12 =
                (uv1 + uv2) * 0.5f;

            Vector2 uv20 =
                (uv2 + uv0) * 0.5f;


            ProcessOceanTriangle(
                uv0,
                uv01,
                uv20,
                depth + 1,

                vertices,
                uvs,
                triangles,
                lookup
            );

            ProcessOceanTriangle(
                uv01,
                uv1,
                uv12,
                depth + 1,

                vertices,
                uvs,
                triangles,
                lookup
            );

            ProcessOceanTriangle(
                uv20,
                uv12,
                uv2,
                depth + 1,

                vertices,
                uvs,
                triangles,
                lookup
            );

            ProcessOceanTriangle(
                uv01,
                uv12,
                uv20,
                depth + 1,

                vertices,
                uvs,
                triangles,
                lookup
            );

            ProtectCoastSubdivision(coastlineStart, triangles, uvs);
            return;
        }


        ClipTriangle(
            uv0,
            m0,

            uv1,
            m1,

            uv2,
            m2,

            false,

            vertices,
            uvs,
            triangles,
            lookup,

            oceanCoastVertices
        );
        ProtectCoastSubdivision(coastlineStart, triangles, uvs);
    }


    private bool IsProtectedCoastVertex(Vector2 uv) => protectedCoastVertices.Contains(new VertexKey(uv));

    private void ProtectCoastSubdivision(int firstIndex, List<int> triangles, List<Vector2> uvs)
    {
        if (firstIndex < 0)
            return;

        // Pin the actual emitted subdivision, including any vertices created during coastline clipping.
        for (int i = firstIndex; i < triangles.Count; i++)
            protectedCoastVertices.Add(new VertexKey(uvs[triangles[i]]));
    }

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
        List<Vector2> polygon = clippingPolygon;
        polygon.Clear();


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
                (polygon[i] - polygon[previous]).sqrMagnitude < 0.000000000001f
            )
            {
                polygon.RemoveAt(i);
            }
        }
    }


    private void CreateOceanDepthFromSurface(Mesh surface, out Mesh mesh)
    {
        // The two ocean generators use identical subdivision and clipping rules.
        // Reuse their topology when resolutions match, keeping the coast locks
        // recorded during surface generation before lowering interior vertices.
        var vertices = new List<Vector3>(surface.vertexCount);
        var uvs = new List<Vector2>(surface.vertexCount);
        var triangles = new List<int>((int)surface.GetIndexCount(0));
        surface.GetVertices(vertices);
        surface.GetUVs(0, uvs);
        surface.GetTriangles(triangles, 0);
        ApplyBathymetry(vertices, uvs);
        mesh = CreateMesh("OceanDepthMesh", vertices, uvs, triangles);
    }

    private void ReleaseGeneratedMesh(Mesh mesh)
    {
        if (mesh == null) return;
#if UNITY_EDITOR
        if (UnityEditor.EditorUtility.IsPersistent(mesh)) return;
#endif
        if (Application.isPlaying) Destroy(mesh);
        else DestroyImmediate(mesh);
    }

    private void OnDestroy()
    {
        ReleaseGeneratedMesh(landMesh);
        ReleaseGeneratedMesh(oceanMesh);
        ReleaseGeneratedMesh(oceanDepthMesh);
    }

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


        float step =
            1f / oceanDepthResolution;


        for (
            int y = 0;
            y < oceanDepthResolution;
            y++)
        {
            for (
                int x = 0;
                x < oceanDepthResolution;
                x++)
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


                ProcessOceanDepthTriangle(
                    uv00,
                    uv01,
                    uv11,
                    0,

                    vertices,
                    uvs,
                    triangles,
                    lookup
                );


                ProcessOceanDepthTriangle(
                    uv00,
                    uv11,
                    uv10,
                    0,

                    vertices,
                    uvs,
                    triangles,
                    lookup
                );
            }
        }


        ApplyBathymetry(
            vertices,
            uvs
        );


        mesh =
            CreateMesh(
                "OceanDepthMesh",
                vertices,
                uvs,
                triangles
            );
    }


    private void ProcessOceanDepthTriangle(
        Vector2 uv0,
        Vector2 uv1,
        Vector2 uv2,
        int depth,

        List<Vector3> vertices,
        List<Vector2> uvs,
        List<int> triangles,
        Dictionary<VertexKey, int> lookup)
    {
        float g0 =
            SampleGlobalMask(uv0);

        float g1 =
            SampleGlobalMask(uv1);

        float g2 =
            SampleGlobalMask(uv2);


        if (
            g0 < globalMaskThreshold ||
            g1 < globalMaskThreshold ||
            g2 < globalMaskThreshold)
        {
            return;
        }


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


        int coastlineStart = reduceFlatVertices && (mixed || m0 == .5f || m1 == .5f || m2 == .5f)
            ? triangles.Count : -1;

        // No coastline proximity samples are needed once subdivision is exhausted.
        // Mixed triangles already require subdivision, so avoid their centroid sample too.
        if (depth < coastSubdivisionIterations &&
            (mixed || IsNearCoast(m0) || IsNearCoast(m1) || IsNearCoast(m2) ||
             IsNearCoast(SampleMask((uv0 + uv1 + uv2) / 3f))))
        {
            Vector2 uv01 =
                (uv0 + uv1) * 0.5f;

            Vector2 uv12 =
                (uv1 + uv2) * 0.5f;

            Vector2 uv20 =
                (uv2 + uv0) * 0.5f;


            ProcessOceanDepthTriangle(
                uv0,
                uv01,
                uv20,
                depth + 1,

                vertices,
                uvs,
                triangles,
                lookup
            );

            ProcessOceanDepthTriangle(
                uv01,
                uv1,
                uv12,
                depth + 1,

                vertices,
                uvs,
                triangles,
                lookup
            );

            ProcessOceanDepthTriangle(
                uv20,
                uv12,
                uv2,
                depth + 1,

                vertices,
                uvs,
                triangles,
                lookup
            );

            ProcessOceanDepthTriangle(
                uv01,
                uv12,
                uv20,
                depth + 1,

                vertices,
                uvs,
                triangles,
                lookup
            );

            ProtectCoastSubdivision(coastlineStart, triangles, uvs);
            return;
        }


        ClipTriangle(
            uv0,
            m0,

            uv1,
            m1,

            uv2,
            m2,

            false,

            vertices,
            uvs,
            triangles,
            lookup,

            oceanCoastVertices
        );
        ProtectCoastSubdivision(coastlineStart, triangles, uvs);
    }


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


            if (
                oceanCoastVertices.Contains(
                    key
                )
            )
            {
                lockedCount++;
                continue;
            }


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


    private float SmoothHeight(Vector2 uv, float originalValue)
    {
        // Every pass blends toward the same neighborhood average. Sample it once,
        // retaining the original per-pass Lerp order and height-power behavior.
        float sum = 0f;
        float texelX = 1f / heightMap.width;
        float texelY = 1f / heightMap.height;
        for (int y = -1; y <= 1; y++)
        {
            for (int x = -1; x <= 1; x++)
            {
                sum += heightMap.GetPixelBilinear(
                    Mathf.Clamp01(uv.x + x * texelX),
                    Mathf.Clamp01(uv.y + y * texelY)).grayscale;
            }
        }

        float average = sum / 9;
        float value = originalValue;
        for (int iteration = 0; iteration < smoothingIterations; iteration++)
            value = Mathf.Lerp(value, average, smoothingStrength);
        return value;
    }

    private float SampleMask(
        Vector2 uv)
    {
        return landOceanMask.GetPixelBilinear(
            Mathf.Clamp01(uv.x),
            Mathf.Clamp01(uv.y)
        ).grayscale;
    }


    private float SampleGlobalMask(
        Vector2 uv)
    {
        if (globalMask == null)
            return 1f;


        return globalMask.GetPixelBilinear(
            Mathf.Clamp01(uv.x),
            Mathf.Clamp01(uv.y)
        ).grayscale;
    }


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


    private bool IsNearCoast(
        float maskValue)
    {
        return Mathf.Abs(
            maskValue - 0.5f
        ) <= coastThreshold;
    }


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
            0,
            false
        );


        mesh.RecalculateNormals();
        mesh.RecalculateBounds();


        return mesh;
    }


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

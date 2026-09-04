using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class EmpireTerritoryProjector : MonoBehaviour
{
    [Header("Territory Mask")]

    [Tooltip("White = territory, Black = empty.")]
    [SerializeField]
    private Texture2D territoryMask;

    [Range(0f, 1f)]
    [SerializeField]
    private float maskThreshold = 0.5f;


    [Header("World Bounds")]

    [Tooltip("Center of the territory projection in local X/Z space.")]
    [SerializeField]
    private Vector3 boundsCenter = Vector3.zero;

    [Tooltip("Size of the territory projection in local X/Z space.")]
    [SerializeField]
    private Vector2 boundsSize = new Vector2(100f, 100f);


    [Header("Resolution")]

    [Tooltip("Number of samples across the mask horizontally.")]
    [SerializeField]
    [Min(2)]
    private int resolutionX = 128;

    [Tooltip("Number of samples across the mask vertically.")]
    [SerializeField]
    [Min(2)]
    private int resolutionY = 128;


    [Header("Terrain Raycast")]

    [Tooltip("Height above the projection area where raycasts begin.")]
    [SerializeField]
    private float raycastHeight = 1000f;

    [Tooltip("Maximum distance each ray can travel downward.")]
    [SerializeField]
    private float raycastDistance = 2000f;

    [Tooltip("Layers considered terrain.")]
    [SerializeField]
    private LayerMask terrainLayerMask = ~0;


    [Header("Surface Offset")]

    [Tooltip("Raises the generated territory above the terrain to prevent z-fighting.")]
    [SerializeField]
    private float surfaceOffset = 0.05f;


    [Header("Material")]

    [SerializeField]
    private Material territoryMaterial;


    [Header("Mesh Settings")]

    [Tooltip("Generate normals for the territory mesh.")]
    [SerializeField]
    private bool generateNormals = true;

    [Tooltip("Generate UV coordinates from the territory mask.")]
    [SerializeField]
    private bool generateUVs = true;


    private MeshFilter meshFilter;
    private MeshRenderer meshRenderer;


    private void OnEnable()
    {
        CacheComponents();
    }


    private void OnValidate()
    {
        resolutionX = Mathf.Max(2, resolutionX);
        resolutionY = Mathf.Max(2, resolutionY);

        boundsSize.x = Mathf.Max(0.01f, boundsSize.x);
        boundsSize.y = Mathf.Max(0.01f, boundsSize.y);

        CacheComponents();

        if (meshRenderer != null)
        {
            meshRenderer.sharedMaterial = territoryMaterial;
        }
    }


    private void CacheComponents()
    {
        if (meshFilter == null)
        {
            meshFilter = GetComponent<MeshFilter>();
        }

        if (meshRenderer == null)
        {
            meshRenderer = GetComponent<MeshRenderer>();
        }
    }


    [ContextMenu("Generate Territory")]
    public void GenerateTerritory()
    {
        CacheComponents();

        if (territoryMask == null)
        {
            Debug.LogWarning(
                "EmpireTerritoryProjector: No territory mask assigned.",
                this
            );

            return;
        }

        if (!territoryMask.isReadable)
        {
            Debug.LogError(
                "EmpireTerritoryProjector: The territory mask must have Read/Write enabled in its import settings.",
                this
            );

            return;
        }

        ClearTerritory();

        Vector3[] vertices = new Vector3[resolutionX * resolutionY];
        Vector2[] uvs = generateUVs
            ? new Vector2[resolutionX * resolutionY]
            : null;

        bool[] validVertices = new bool[resolutionX * resolutionY];

        float width = boundsSize.x;
        float depth = boundsSize.y;

        float startX = boundsCenter.x - width * 0.5f;
        float startZ = boundsCenter.z - depth * 0.5f;

        int validVertexCount = 0;

        for (int y = 0; y < resolutionY; y++)
        {
            float v = resolutionY <= 1
                ? 0f
                : (float)y / (resolutionY - 1);

            float localZ = startZ + v * depth;

            for (int x = 0; x < resolutionX; x++)
            {
                float u = resolutionX <= 1
                    ? 0f
                    : (float)x / (resolutionX - 1);

                float localX = startX + u * width;

                int index = y * resolutionX + x;

                if (uvs != null)
                {
                    uvs[index] = new Vector2(u, v);
                }

                Color maskColor = territoryMask.GetPixelBilinear(u, v);

                bool belongsToTerritory =
                    maskColor.grayscale >= maskThreshold;

                if (!belongsToTerritory)
                {
                    vertices[index] = Vector3.zero;
                    validVertices[index] = false;
                    continue;
                }

                Vector3 localOrigin = new Vector3(
                    localX,
                    raycastHeight,
                    localZ
                );

                Vector3 worldOrigin = transform.TransformPoint(localOrigin);

                Ray ray = new Ray(
                    worldOrigin,
                    -transform.up
                );

                if (Physics.Raycast(
                    ray,
                    out RaycastHit hit,
                    raycastDistance,
                    terrainLayerMask,
                    QueryTriggerInteraction.Ignore))
                {
                    Vector3 worldPosition =
                        hit.point + hit.normal * surfaceOffset;

                    Vector3 localPosition =
                        transform.InverseTransformPoint(worldPosition);

                    vertices[index] = localPosition;
                    validVertices[index] = true;

                    validVertexCount++;
                }
                else
                {
                    vertices[index] = Vector3.zero;
                    validVertices[index] = false;
                }
            }
        }

        if (validVertexCount == 0)
        {
            Debug.LogWarning(
                "EmpireTerritoryProjector: No terrain was hit by the projection rays.",
                this
            );

            return;
        }

        int[] triangles = BuildTriangles(validVertices);

        if (triangles.Length == 0)
        {
            Debug.LogWarning(
                "EmpireTerritoryProjector: No valid terrain triangles were generated.",
                this
            );

            return;
        }

        Mesh mesh = new Mesh();

        mesh.name = gameObject.name + "_Territory";

        if (vertices.Length > 65535)
        {
            mesh.indexFormat =
                UnityEngine.Rendering.IndexFormat.UInt32;
        }

        mesh.vertices = vertices;
        mesh.triangles = triangles;

        if (uvs != null)
        {
            mesh.uv = uvs;
        }

        if (generateNormals)
        {
            mesh.RecalculateNormals();
        }

        mesh.RecalculateBounds();

        meshFilter.sharedMesh = mesh;

        if (meshRenderer != null)
        {
            meshRenderer.sharedMaterial = territoryMaterial;
        }

        Debug.Log(
            "EmpireTerritoryProjector: Territory generated. " +
            validVertexCount +
            " valid terrain samples.",
            this
        );
    }


    private int[] BuildTriangles(bool[] validVertices)
    {
        int cellCountX = resolutionX - 1;
        int cellCountY = resolutionY - 1;

        int[] triangles =
            new int[cellCountX * cellCountY * 6];

        int triangleIndex = 0;

        for (int y = 0; y < cellCountY; y++)
        {
            for (int x = 0; x < cellCountX; x++)
            {
                int bottomLeft =
                    y * resolutionX + x;

                int bottomRight =
                    bottomLeft + 1;

                int topLeft =
                    (y + 1) * resolutionX + x;

                int topRight =
                    topLeft + 1;

                bool valid =
                    validVertices[bottomLeft] &&
                    validVertices[bottomRight] &&
                    validVertices[topLeft] &&
                    validVertices[topRight];

                if (!valid)
                {
                    continue;
                }

                triangles[triangleIndex++] = bottomLeft;
                triangles[triangleIndex++] = topLeft;
                triangles[triangleIndex++] = topRight;

                triangles[triangleIndex++] = bottomLeft;
                triangles[triangleIndex++] = topRight;
                triangles[triangleIndex++] = bottomRight;
            }
        }

        if (triangleIndex == triangles.Length)
        {
            return triangles;
        }

        int[] trimmedTriangles =
            new int[triangleIndex];

        System.Array.Copy(
            triangles,
            trimmedTriangles,
            triangleIndex
        );

        return trimmedTriangles;
    }


    [ContextMenu("Clear Territory")]
    public void ClearTerritory()
    {
        CacheComponents();

        if (meshFilter == null)
        {
            return;
        }

        Mesh existingMesh = meshFilter.sharedMesh;

        meshFilter.sharedMesh = null;

        if (existingMesh != null)
        {
            if (Application.isPlaying)
            {
                Destroy(existingMesh);
            }
            else
            {
                DestroyImmediate(existingMesh);
            }
        }
    }


    private void OnDestroy()
    {
        if (meshFilter == null)
        {
            return;
        }

        Mesh mesh = meshFilter.sharedMesh;

        if (mesh == null)
        {
            return;
        }

        if (Application.isPlaying)
        {
            Destroy(mesh);
        }
        else
        {
            DestroyImmediate(mesh);
        }
    }
}
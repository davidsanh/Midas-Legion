using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class WorldCloudLayerController : MonoBehaviour
{
    [Header("Source")]

    [SerializeField]
    private Mesh sourceMesh;

    [SerializeField]
    private Material cloudMaterial;


    [Header("Layers")]

    [SerializeField]
    [Min(1)]
    private int layerCount = 6;

    [SerializeField]
    private Vector3 layerOffsetDirection = Vector3.up;

    [SerializeField]
    private float layerHeight = 0.5f;

    [SerializeField]
    [Range(0f, 1f)]
    private float layerOpacityFalloff = 0.15f;


    [Header("Noise")]

    [SerializeField]
    private float noiseOffsetPerLayer = 0.08f;


    private MeshFilter meshFilter;
    private MeshRenderer meshRenderer;

    private Mesh generatedMesh;


    private void OnEnable()
    {
        CacheComponents();
    }


    private void OnValidate()
    {
        layerCount = Mathf.Max(1, layerCount);

        CacheComponents();
    }


    private void CacheComponents()
    {
        if (meshFilter == null)
        {
            meshFilter =
                GetComponent<MeshFilter>();
        }

        if (meshRenderer == null)
        {
            meshRenderer =
                GetComponent<MeshRenderer>();
        }
    }


    [ContextMenu("Generate Cloud Layers")]
    public void GenerateCloudLayers()
    {
        CacheComponents();

        if (sourceMesh == null)
        {
            Debug.LogWarning(
                "WorldCloudLayerController: No source mesh assigned.",
                this
            );

            return;
        }

        if (cloudMaterial == null)
        {
            Debug.LogWarning(
                "WorldCloudLayerController: No cloud material assigned.",
                this
            );

            return;
        }


        Vector3[] sourceVertices =
            sourceMesh.vertices;

        Vector3[] sourceNormals =
            sourceMesh.normals;

        Vector2[] sourceUV =
            sourceMesh.uv;

        int[] sourceTriangles =
            sourceMesh.triangles;


        int sourceVertexCount =
            sourceVertices.Length;


        int totalVertexCount =
            sourceVertexCount *
            layerCount;


        if (sourceVertexCount == 0)
        {
            Debug.LogWarning(
                "WorldCloudLayerController: Source mesh contains no vertices.",
                this
            );

            return;
        }


        ClearGeneratedMesh();


        Vector3[] vertices =
            new Vector3[totalVertexCount];

        Vector3[] normals =
            new Vector3[totalVertexCount];

        Vector2[] uv =
            new Vector2[totalVertexCount];

        Vector2[] uv2 =
            new Vector2[totalVertexCount];

        int[] triangles =
            new int[
                sourceTriangles.Length *
                layerCount
            ];


        Vector3 normalizedOffsetDirection =
            layerOffsetDirection.sqrMagnitude > 0.000001f
                ? layerOffsetDirection.normalized
                : Vector3.up;


        for (int layer = 0;
             layer < layerCount;
             layer++)
        {
            int vertexOffset =
                layer *
                sourceVertexCount;


            Vector3 layerOffset =
                normalizedOffsetDirection *
                (layer * layerHeight);


            float noiseOffset =
                layer *
                noiseOffsetPerLayer;


            for (int vertex = 0;
                 vertex < sourceVertexCount;
                 vertex++)
            {
                int index =
                    vertexOffset +
                    vertex;


                Vector3 position =
                    sourceVertices[vertex];


                position +=
                    layerOffset;


                vertices[index] =
                    position;


                if (sourceNormals != null &&
                    sourceNormals.Length ==
                    sourceVertexCount)
                {
                    normals[index] =
                        sourceNormals[vertex];
                }
                else
                {
                    normals[index] =
                        Vector3.up;
                }


                if (sourceUV != null &&
                    sourceUV.Length ==
                    sourceVertexCount)
                {
                    uv[index] =
                        sourceUV[vertex];
                }
                else
                {
                    uv[index] =
                        Vector2.zero;
                }


                uv2[index] =
                    new Vector2(
                        layer,
                        noiseOffset
                    );
            }


            int triangleOffset =
                layer *
                sourceTriangles.Length;


            for (int triangle = 0;
                 triangle < sourceTriangles.Length;
                 triangle++)
            {
                triangles[
                    triangleOffset +
                    triangle
                ] =
                    sourceTriangles[triangle] +
                    vertexOffset;
            }
        }


        Mesh combinedMesh =
            new Mesh();

        combinedMesh.name =
            gameObject.name +
            "_CloudLayers";


        if (totalVertexCount > 65535)
        {
            combinedMesh.indexFormat =
                UnityEngine.Rendering.IndexFormat.UInt32;
        }


        combinedMesh.vertices =
            vertices;

        combinedMesh.normals =
            normals;

        combinedMesh.uv =
            uv;

        combinedMesh.uv2 =
            uv2;

        combinedMesh.triangles =
            triangles;


        combinedMesh.RecalculateBounds();


        generatedMesh =
            combinedMesh;

        meshFilter.sharedMesh =
            generatedMesh;

        meshRenderer.sharedMaterial =
            cloudMaterial;


        Debug.Log(
            $"WorldCloudLayerController: Generated {layerCount} cloud layers into one mesh. " +
            $"Vertices: {totalVertexCount:N0}, " +
            $"Triangles: {triangles.Length / 3:N0}.",
            this
        );
    }


    [ContextMenu("Clear Generated Mesh")]
    public void ClearGeneratedMesh()
    {
        CacheComponents();


        if (generatedMesh == null)
        {
            return;
        }


        if (meshFilter.sharedMesh ==
            generatedMesh)
        {
            meshFilter.sharedMesh =
                null;
        }


        Mesh meshToDestroy =
            generatedMesh;

        generatedMesh =
            null;


        if (Application.isPlaying)
        {
            Destroy(meshToDestroy);
        }
        else
        {
            DestroyImmediate(meshToDestroy);
        }
    }


    private void OnDestroy()
    {
        if (generatedMesh == null)
        {
            return;
        }


        Mesh meshToDestroy =
            generatedMesh;

        generatedMesh =
            null;


        if (Application.isPlaying)
        {
            Destroy(meshToDestroy);
        }
        else
        {
            DestroyImmediate(meshToDestroy);
        }
    }
}
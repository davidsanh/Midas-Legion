using System.Collections.Generic;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

[ExecuteAlways]
public class WorldChunkSlicer : MonoBehaviour
{
    [Header("World Reference")]
    [SerializeField]
    private Transform worldRoot;

[Header("Grid Settings")]
    [Min(1)]
    [SerializeField]
    private int xSlices = 4;

    [Min(1)]
    [SerializeField]
    private int zSlices = 3;

    [Header("Output")]
    [SerializeField]
    private string chunkParentName = "WORLD_CHUNKS";

    [SerializeField]
    private bool clearPreviousChunks = true;

    [SerializeField]
    private bool disableOriginalWorld = false;

    [Header("Mesh Assets")]
    [Tooltip("Project folder where generated chunk mesh assets will be saved.")]
    [SerializeField]
    private string meshAssetFolder = "Assets/World/Chunks";

    [SerializeField]
    private bool saveMeshAssets = true;

    [Header("Materials")]
    [SerializeField]
    private Material landMaterial;

    [SerializeField]
    private Material oceanMaterial;

    [SerializeField]
    private Material oceanDepthMaterial;

    [Header("Grid Preview")]
    [SerializeField]
    private bool showGrid = true;

    [SerializeField]
    private bool showLabels = true;

    [Min(0f)]
    [SerializeField]
    private float gizmoHeight = 100f;

    [Header("Grid Offset")]
    [SerializeField]
    private float xOffset = 0f;

    [SerializeField]
    private float zOffset = 0f;

    [Header("Test")]
    [Tooltip("Optional test chunk coordinates used by Slice Selected Chunk.")]
    [Min(0)]
    [SerializeField]
    private int testChunkX = 0;

    [Min(0)]
    [SerializeField]
    private int testChunkZ = 0;

    [ContextMenu("Slice Selected Chunk")]
    public void SliceSelectedChunk()
    {
        if (!PrepareForSlicing(out Bounds worldBounds))
            return;

        int columns =
            Mathf.Max(1, xSlices);

        int rows =
            Mathf.Max(1, zSlices);

        testChunkX =
            Mathf.Clamp(
                testChunkX,
                0,
                columns - 1
            );

        testChunkZ =
            Mathf.Clamp(
                testChunkZ,
                0,
                rows - 1
            );

        if (clearPreviousChunks)
            ClearChunkOutput();

        Transform chunksParent =
            GetOrCreateChunkParent();

        int chunkIndex =
            testChunkZ * columns +
            testChunkX;

        Bounds chunkBounds =
            GetChunkBounds(
                worldBounds,
                testChunkX,
                testChunkZ
            );

        GameObject chunkObject =
            CreateChunkObject(
                chunksParent,
                chunkIndex
            );

        int generatedMeshes =
            GenerateChunk(
                chunkObject.transform,
                chunkBounds,
                chunkIndex
            );

        if (disableOriginalWorld)
            worldRoot.gameObject.SetActive(false);

        Debug.Log(
            $"WorldChunkSlicer: Generated test Chunk {chunkIndex:00} " +
            $"(X {testChunkX}, Z {testChunkZ}) with {generatedMeshes} meshes.",
            this
        );
    }

    [ContextMenu("Bake All Chunks")]
    public void BakeAllChunks()
    {
        if (!PrepareForSlicing(out Bounds worldBounds))
            return;

        int columns =
            Mathf.Max(1, xSlices);

        int rows =
            Mathf.Max(1, zSlices);

        if (clearPreviousChunks)
            ClearChunkOutput();

        Transform chunksParent =
            GetOrCreateChunkParent();

        int totalChunks =
            columns * rows;

        int generatedChunks = 0;
        int generatedMeshes = 0;

        for (int z = 0;
             z < rows;
             z++)
        {
            for (int x = 0;
                 x < columns;
                 x++)
            {
                int chunkIndex =
                    z * columns +
                    x;

                Bounds chunkBounds =
                    GetChunkBounds(
                        worldBounds,
                        x,
                        z
                    );

                GameObject chunkObject =
                    CreateChunkObject(
                        chunksParent,
                        chunkIndex
                    );

                int meshCount =
                    GenerateChunk(
                        chunkObject.transform,
                        chunkBounds,
                        chunkIndex
                    );

                if (meshCount > 0)
                {
                    generatedChunks++;
                    generatedMeshes += meshCount;
                }
                else
                {
                    DestroyImmediateSafe(
                        chunkObject
                    );
                }
            }
        }

#if UNITY_EDITOR

    if (saveMeshAssets)
        {
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

#endif

    if (disableOriginalWorld)
            worldRoot.gameObject.SetActive(false);

        Debug.Log(
            $"WorldChunkSlicer: Finished baking {generatedChunks}/{totalChunks} chunks " +
            $"with {generatedMeshes} total meshes.",
            this
        );
    }

    [ContextMenu("Clear Generated Chunks")]
    public void ClearGeneratedChunks()
    {
        ClearChunkOutput();
    }

    private bool PrepareForSlicing(
        out Bounds worldBounds)
    {
        worldBounds = default;

        if (worldRoot == null)
        {
            Debug.LogError(
                "WorldChunkSlicer: World Root is not assigned.",
                this
            );

            return false;
        }

#if UNITY_EDITOR

    if (saveMeshAssets &&
        !IsValidAssetFolder(meshAssetFolder))
        {
            Debug.LogError(
                $"WorldChunkSlicer: Mesh Asset Folder does not exist: {meshAssetFolder}",
                this
            );

            return false;
        }

#endif

    if (!TryGetWorldBounds(
        out worldBounds))
        {
            Debug.LogError(
                "WorldChunkSlicer: Could not find any Renderers under World Root.",
                this
            );

            return false;
        }

        return true;
    }

    private int GenerateChunk(
        Transform chunkParent,
        Bounds chunkBounds,
        int chunkIndex)
    {
        int generatedMeshes = 0;

        if (CreateChunkMesh(
            worldRoot,
            chunkParent,
            ChunkMeshType.Land,
            chunkBounds,
            chunkIndex))
        {
            generatedMeshes++;
        }

        if (CreateChunkMesh(
            worldRoot,
            chunkParent,
            ChunkMeshType.Ocean,
            chunkBounds,
            chunkIndex))
        {
            generatedMeshes++;
        }

        if (CreateChunkMesh(
            worldRoot,
            chunkParent,
            ChunkMeshType.OceanDepth,
            chunkBounds,
            chunkIndex))
        {
            generatedMeshes++;
        }

        return generatedMeshes;
    }

    private GameObject CreateChunkObject(
        Transform chunksParent,
        int chunkIndex)
    {
        GameObject chunkObject =
            new GameObject(
                $"Chunk_{chunkIndex:00}"
            );

        chunkObject.transform.SetParent(
            chunksParent,
            false
        );

        return chunkObject;
    }

    private bool CreateChunkMesh(
        Transform sourceRoot,
        Transform chunkParent,
        ChunkMeshType meshType,
        Bounds chunkBounds,
        int chunkIndex)
    {
        Transform sourceObject =
            FindSourceObject(
                sourceRoot,
                meshType
            );

        if (sourceObject == null)
        {
            Debug.LogWarning(
                $"WorldChunkSlicer: Could not find '{GetMeshTypeName(meshType)}' under World Root.",
                this
            );

            return false;
        }

        MeshFilter sourceFilter =
            sourceObject.GetComponent<MeshFilter>();

        MeshRenderer sourceRenderer =
            sourceObject.GetComponent<MeshRenderer>();

        if (sourceFilter == null)
        {
            Debug.LogWarning(
                $"WorldChunkSlicer: '{sourceObject.name}' has no MeshFilter.",
                sourceObject
            );

            return false;
        }

        if (sourceRenderer == null)
        {
            Debug.LogWarning(
                $"WorldChunkSlicer: '{sourceObject.name}' has no MeshRenderer.",
                sourceObject
            );

            return false;
        }

        Mesh sourceMesh =
            sourceFilter.sharedMesh;

        if (sourceMesh == null)
        {
            Debug.LogWarning(
                $"WorldChunkSlicer: '{sourceObject.name}' has no mesh.",
                sourceObject
            );

            return false;
        }

        Mesh chunkMesh =
            BuildChunkMesh(
                sourceObject,
                sourceMesh,
                chunkBounds,
                meshType == ChunkMeshType.OceanDepth
            );

        if (chunkMesh == null ||
            chunkMesh.vertexCount == 0 ||
            chunkMesh.triangles.Length == 0)
        {
            DestroyImmediateSafe(chunkMesh);

            return false;
        }

#if UNITY_EDITOR

    if (saveMeshAssets)
        {
            chunkMesh =
                SaveMeshAsset(
                    chunkMesh,
                    chunkIndex,
                    meshType
                );

            if (chunkMesh == null)
                return false;
        }

#endif

    GameObject chunkMeshObject =
        new GameObject(
            GetMeshTypeName(meshType)
        );

        chunkMeshObject.transform.SetParent(
            chunkParent,
            false
        );

        MeshFilter meshFilter =
            chunkMeshObject.AddComponent<MeshFilter>();

        MeshRenderer meshRenderer =
            chunkMeshObject.AddComponent<MeshRenderer>();

        meshFilter.sharedMesh =
            chunkMesh;

        meshRenderer.sharedMaterial =
            GetMaterial(
                meshType,
                sourceRenderer.sharedMaterial
            );

        return true;
    }

    private Transform FindSourceObject(
        Transform sourceRoot,
        ChunkMeshType meshType)
    {
        string requiredName =
            GetMeshTypeName(meshType);

        Transform[] children =
            sourceRoot.GetComponentsInChildren<Transform>(
                true
            );

        foreach (Transform child in children)
        {
            if (child == sourceRoot)
                continue;

            if (string.Equals(
                child.name,
                requiredName,
                System.StringComparison.OrdinalIgnoreCase))
            {
                return child;
            }
        }

        return null;
    }

    private Mesh BuildChunkMesh(
        Transform sourceTransform,
        Mesh sourceMesh,
        Bounds chunkBounds,
        bool shareVertices)
    {
        Vector3[] sourceVertices =
            sourceMesh.vertices;

        Vector2[] sourceUVs =
            sourceMesh.uv;

        int[] sourceTriangles =
            sourceMesh.triangles;

        if (sourceVertices == null ||
            sourceVertices.Length == 0)
        {
            return null;
        }

        if (sourceTriangles == null ||
            sourceTriangles.Length == 0)
        {
            return null;
        }

        List<Vector3> vertices =
            new List<Vector3>();

        List<Vector2> uvs =
            new List<Vector2>();

        List<int> triangles =
            new List<int>();

        var sharedIndices = shareVertices
            ? new Dictionary<(Vector3 position, Vector2 uv), int>()
            : null;

        for (int i = 0;
             i < sourceTriangles.Length;
             i += 3)
        {
            int indexA =
                sourceTriangles[i];

            int indexB =
                sourceTriangles[i + 1];

            int indexC =
                sourceTriangles[i + 2];

            Vector3 worldA =
                sourceTransform.TransformPoint(
                    sourceVertices[indexA]
                );

            Vector3 worldB =
                sourceTransform.TransformPoint(
                    sourceVertices[indexB]
                );

            Vector3 worldC =
                sourceTransform.TransformPoint(
                    sourceVertices[indexC]
                );

            VertexData a =
                new VertexData(
                    worldA,
                    GetUV(sourceUVs, indexA)
                );

            VertexData b =
                new VertexData(
                    worldB,
                    GetUV(sourceUVs, indexB)
                );

            VertexData c =
                new VertexData(
                    worldC,
                    GetUV(sourceUVs, indexC)
                );

            List<VertexData> polygon =
                new List<VertexData>
                {
                a,
                b,
                c
                };

            polygon =
                ClipPolygon(
                    polygon,
                    chunkBounds.min.x,
                    chunkBounds.max.x,
                    chunkBounds.min.z,
                    chunkBounds.max.z
                );

            if (polygon.Count < 3)
                continue;

            AddPolygon(
                polygon,
                vertices,
                uvs,
                triangles,
                sharedIndices
            );
        }

        if (vertices.Count == 0)
            return null;

        for (int i = 0;
             i < vertices.Count;
             i++)
        {
            vertices[i] =
                transform.InverseTransformPoint(
                    vertices[i]
                );
        }

        Mesh mesh =
            new Mesh();

        mesh.name =
            "ChunkMesh";

        mesh.indexFormat =
            vertices.Count > 65535
                ? UnityEngine.Rendering.IndexFormat.UInt32
                : UnityEngine.Rendering.IndexFormat.UInt16;

        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);

        mesh.RecalculateBounds();
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();

        return mesh;
    }

    private Bounds GetChunkBounds(
        Bounds worldBounds,
        int x,
        int z)
    {
        int columns =
            Mathf.Max(1, xSlices);

        int rows =
            Mathf.Max(1, zSlices);

        float cellWidth =
            worldBounds.size.x /
            columns;

        float cellDepth =
            worldBounds.size.z /
            rows;

        float minX =
            worldBounds.min.x +
            xOffset +
            cellWidth * x;

        float maxX =
            minX +
            cellWidth;

        float minZ =
            worldBounds.min.z +
            zOffset +
            cellDepth * z;

        float maxZ =
            minZ +
            cellDepth;

        Bounds chunkBounds =
            new Bounds();

        chunkBounds.SetMinMax(
            new Vector3(
                minX,
                worldBounds.min.y - 100000f,
                minZ
            ),
            new Vector3(
                maxX,
                worldBounds.max.y + 100000f,
                maxZ
            )
        );

        return chunkBounds;
    }

    private List<VertexData> ClipPolygon(
        List<VertexData> polygon,
        float minX,
        float maxX,
        float minZ,
        float maxZ)
    {
        polygon =
            ClipAgainstX(
                polygon,
                minX,
                true
            );

        polygon =
            ClipAgainstX(
                polygon,
                maxX,
                false
            );

        polygon =
            ClipAgainstZ(
                polygon,
                minZ,
                true
            );

        polygon =
            ClipAgainstZ(
                polygon,
                maxZ,
                false
            );

        return polygon;
    }

    private List<VertexData> ClipAgainstX(
        List<VertexData> input,
        float boundary,
        bool keepGreater)
    {
        List<VertexData> output =
            new List<VertexData>();

        if (input.Count == 0)
            return output;

        for (int i = 0;
             i < input.Count;
             i++)
        {
            VertexData current =
                input[i];

            VertexData previous =
                input[
                    (i + input.Count - 1) %
                    input.Count
                ];

            bool currentInside =
                keepGreater
                    ? current.position.x >= boundary
                    : current.position.x <= boundary;

            bool previousInside =
                keepGreater
                    ? previous.position.x >= boundary
                    : previous.position.x <= boundary;

            if (currentInside != previousInside)
            {
                output.Add(
                    InterpolateAtX(
                        previous,
                        current,
                        boundary
                    )
                );
            }

            if (currentInside)
                output.Add(current);
        }

        return output;
    }

    private List<VertexData> ClipAgainstZ(
        List<VertexData> input,
        float boundary,
        bool keepGreater)
    {
        List<VertexData> output =
            new List<VertexData>();

        if (input.Count == 0)
            return output;

        for (int i = 0;
             i < input.Count;
             i++)
        {
            VertexData current =
                input[i];

            VertexData previous =
                input[
                    (i + input.Count - 1) %
                    input.Count
                ];

            bool currentInside =
                keepGreater
                    ? current.position.z >= boundary
                    : current.position.z <= boundary;

            bool previousInside =
                keepGreater
                    ? previous.position.z >= boundary
                    : previous.position.z <= boundary;

            if (currentInside != previousInside)
            {
                output.Add(
                    InterpolateAtZ(
                        previous,
                        current,
                        boundary
                    )
                );
            }

            if (currentInside)
                output.Add(current);
        }

        return output;
    }

    private VertexData InterpolateAtX(
        VertexData a,
        VertexData b,
        float x)
    {
        // Evaluate shared edges in the same direction in both incident triangles.
        if (a.position.x > b.position.x)
            (a, b) = (b, a);

        float denominator =
            b.position.x -
            a.position.x;

        if (Mathf.Abs(denominator) < 0.000001f)
            return a;

        float t =
            (x - a.position.x) /
            denominator;

        t =
            Mathf.Clamp01(t);

        return new VertexData(
            Vector3.Lerp(
                a.position,
                b.position,
                t
            ),
            Vector2.Lerp(
                a.uv,
                b.uv,
                t
            )
        );
    }

    private VertexData InterpolateAtZ(
        VertexData a,
        VertexData b,
        float z)
    {
        if (a.position.z > b.position.z)
            (a, b) = (b, a);

        float denominator =
            b.position.z -
            a.position.z;

        if (Mathf.Abs(denominator) < 0.000001f)
            return a;

        float t =
            (z - a.position.z) /
            denominator;

        t =
            Mathf.Clamp01(t);

        return new VertexData(
            Vector3.Lerp(
                a.position,
                b.position,
                t
            ),
            Vector2.Lerp(
                a.uv,
                b.uv,
                t
            )
        );
    }

    private void AddPolygon(
        List<VertexData> polygon,
        List<Vector3> vertices,
        List<Vector2> uvs,
        List<int> triangles,
        Dictionary<(Vector3 position, Vector2 uv), int> sharedIndices)
    {
        if (sharedIndices != null)
        {
            int first = GetSharedIndex(polygon[0]);
            int previous = GetSharedIndex(polygon[1]);
            for (int i = 2; i < polygon.Count; i++)
            {
                int current = GetSharedIndex(polygon[i]);
                if (first != previous && previous != current && current != first)
                {
                    triangles.Add(first);
                    triangles.Add(previous);
                    triangles.Add(current);
                }
                previous = current;
            }
            return;
        }

        int startIndex =
            vertices.Count;

        for (int i = 0;
             i < polygon.Count;
             i++)
        {
            vertices.Add(
                polygon[i].position
            );

            uvs.Add(
                polygon[i].uv
            );
        }

        for (int i = 1;
             i < polygon.Count - 1;
             i++)
        {
            triangles.Add(startIndex);
            triangles.Add(startIndex + i);
            triangles.Add(startIndex + i + 1);
        }

        int GetSharedIndex(VertexData vertex)
        {
            var key = (vertex.position, vertex.uv);
            if (sharedIndices.TryGetValue(key, out int index))
                return index;

            index = vertices.Count;
            sharedIndices.Add(key, index);
            vertices.Add(vertex.position);
            uvs.Add(vertex.uv);
            return index;
        }
    }

    private Vector2 GetUV(
        Vector2[] uvs,
        int index)
    {
        if (uvs == null ||
            uvs.Length == 0 ||
            index < 0 ||
            index >= uvs.Length)
        {
            return Vector2.zero;
        }

        return uvs[index];
    }

    private Material GetMaterial(
        ChunkMeshType meshType,
        Material originalMaterial)
    {
        switch (meshType)
        {
            case ChunkMeshType.Land:
                return landMaterial != null
                    ? landMaterial
                    : originalMaterial;

            case ChunkMeshType.Ocean:
                return oceanMaterial != null
                    ? oceanMaterial
                    : originalMaterial;

            case ChunkMeshType.OceanDepth:
                return oceanDepthMaterial != null
                    ? oceanDepthMaterial
                    : originalMaterial;
        }

        return originalMaterial;
    }

    private string GetMeshTypeName(
        ChunkMeshType meshType)
    {
        switch (meshType)
        {
            case ChunkMeshType.Land:
                return "Land";

            case ChunkMeshType.Ocean:
                return "Ocean";

            case ChunkMeshType.OceanDepth:
                return "OceanDepth";
        }

        return "Mesh";
    }

#if UNITY_EDITOR

private bool IsValidAssetFolder(
    string folder)
    {
        if (string.IsNullOrWhiteSpace(folder))
            return false;

        return AssetDatabase.IsValidFolder(
            folder
        );
    }

    private Mesh SaveMeshAsset(
        Mesh mesh,
        int chunkIndex,
        ChunkMeshType meshType)
    {
        if (mesh == null)
            return null;

        string folder =
            meshAssetFolder.TrimEnd('/');

        string chunkFolder =
            $"{folder}/Chunk_{chunkIndex:00}";

        if (!AssetDatabase.IsValidFolder(
            chunkFolder))
        {
            EnsureFolderExists(
                chunkFolder
            );
        }

        string assetPath =
            $"{chunkFolder}/Chunk_{chunkIndex:00}_{GetMeshTypeName(meshType)}.asset";

        Mesh existingMesh =
            AssetDatabase.LoadAssetAtPath<Mesh>(
                assetPath
            );

        if (existingMesh != null)
        {
            EditorUtility.CopySerialized(
                mesh,
                existingMesh
            );

            EditorUtility.SetDirty(
                existingMesh
            );

            DestroyImmediateSafe(
                mesh
            );

            return existingMesh;
        }

        AssetDatabase.CreateAsset(
            mesh,
            assetPath
        );

        EditorUtility.SetDirty(
            mesh
        );

        return AssetDatabase.LoadAssetAtPath<Mesh>(
            assetPath
        );
    }

    private void EnsureFolderExists(
        string folderPath)
    {
        string[] parts =
            folderPath.Split('/');

        if (parts.Length == 0)
            return;

        string currentPath =
            parts[0];

        for (int i = 1;
             i < parts.Length;
             i++)
        {
            string nextPath =
                $"{currentPath}/{parts[i]}";

            if (!AssetDatabase.IsValidFolder(
                nextPath))
            {
                AssetDatabase.CreateFolder(
                    currentPath,
                    parts[i]
                );
            }

            currentPath =
                nextPath;
        }
    }

#endif

private Transform GetOrCreateChunkParent()
    {
        Transform parent =
            transform.Find(
                chunkParentName
            );

        if (parent != null)
            return parent;

        GameObject parentObject =
            new GameObject(
                chunkParentName
            );

        parent =
            parentObject.transform;

        parent.SetParent(
            transform,
            false
        );

        return parent;
    }

    private void ClearChunkOutput()
    {
        Transform parent =
            transform.Find(
                chunkParentName
            );

        if (parent == null)
            return;

        for (int i = parent.childCount - 1;
             i >= 0;
             i--)
        {
            DestroyImmediateSafe(
                parent.GetChild(i).gameObject
            );
        }
    }

    private bool TryGetWorldBounds(
        out Bounds bounds)
    {
        Renderer[] renderers =
            worldRoot.GetComponentsInChildren<Renderer>(
                true
            );

        bounds = default;

        if (renderers == null ||
            renderers.Length == 0)
        {
            return false;
        }

        bool initialized = false;

        foreach (Renderer renderer in renderers)
        {
            if (renderer == null)
                continue;

            if (!initialized)
            {
                bounds =
                    renderer.bounds;

                initialized = true;
            }
            else
            {
                bounds.Encapsulate(
                    renderer.bounds
                );
            }
        }

        return initialized;
    }

    private void DestroyImmediateSafe(
        Object target)
    {
        if (target == null)
            return;

#if UNITY_EDITOR

    if (!Application.isPlaying)
        {
            DestroyImmediate(
                target
            );

            return;
        }

#endif

    Destroy(target);
    }

    private void OnDrawGizmos()
    {
        if (!showGrid)
            return;

        if (worldRoot == null)
            return;

        if (!TryGetWorldBounds(
            out Bounds bounds))
        {
            return;
        }

        DrawGrid(bounds);
    }

    private void DrawGrid(
        Bounds bounds)
    {
        int columns =
            Mathf.Max(1, xSlices);

        int rows =
            Mathf.Max(1, zSlices);

        float cellWidth =
            bounds.size.x /
            columns;

        float cellDepth =
            bounds.size.z /
            rows;

        float minX =
            bounds.min.x +
            xOffset;

        float minZ =
            bounds.min.z +
            zOffset;

        float maxX =
            minX +
            bounds.size.x;

        float maxZ =
            minZ +
            bounds.size.z;

        float bottomY =
            bounds.min.y;

        float topY =
            bounds.max.y +
            gizmoHeight;

        for (int x = 0;
             x <= columns;
             x++)
        {
            float xPosition =
                minX +
                cellWidth * x;

            Gizmos.DrawLine(
                new Vector3(
                    xPosition,
                    bottomY,
                    minZ
                ),
                new Vector3(
                    xPosition,
                    topY,
                    maxZ
                )
            );
        }

        for (int z = 0;
             z <= rows;
             z++)
        {
            float zPosition =
                minZ +
                cellDepth * z;

            Gizmos.DrawLine(
                new Vector3(
                    minX,
                    bottomY,
                    zPosition
                ),
                new Vector3(
                    maxX,
                    topY,
                    zPosition
                )
            );
        }

#if UNITY_EDITOR

    if (showLabels)
        {
            int index = 0;

            for (int z = 0;
                 z < rows;
                 z++)
            {
                for (int x = 0;
                     x < columns;
                     x++)
                {
                    float centerX =
                        minX +
                        cellWidth * x +
                        cellWidth * 0.5f;

                    float centerZ =
                        minZ +
                        cellDepth * z +
                        cellDepth * 0.5f;

                    GUIStyle style =
                        new GUIStyle(
                            EditorStyles.boldLabel
                        );

                    if (x == testChunkX &&
                        z == testChunkZ)
                    {
                        style.fontSize = 14;
                    }

                    Handles.Label(
                        new Vector3(
                            centerX,
                            topY,
                            centerZ
                        ),
                        $"Chunk {index:00}",
                        style
                    );

                    index++;
                }
            }
        }

#endif
}


private enum ChunkMeshType
    {
        Land,
        Ocean,
        OceanDepth
    }

    private struct VertexData
    {
        public Vector3 position;
        public Vector2 uv;

        public VertexData(
            Vector3 position,
            Vector2 uv)
        {
            this.position = position;
            this.uv = uv;
        }
    }

}

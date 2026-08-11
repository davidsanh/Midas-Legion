using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
public class ProceduralMountains : MonoBehaviour
{
    // ============================================================
    // MATERIAL
    // ============================================================

    [Header("Material")]

    [SerializeField]
    private Material cliffMaterial;


    // ============================================================
    // REFERENCES
    // ============================================================

    private MeshFilter islandMesh;


    // ============================================================
    // BORDER DETECTION
    // ============================================================

    [Header("Border Detection")]

    [Tooltip("Vertices with blue >= this value are treated as the island border.")]
    [Range(0f, 1f)]
    [SerializeField]
    private float blueThreshold = 0.5f;

    [Tooltip("Maximum allowed distance between consecutive border vertices.")]
    [Min(0.001f)]
    [SerializeField]
    private float maximumNeighborDistance = 4f;

    [Tooltip(
        "Number of connected border vertices considered when choosing " +
        "the next border vertex."
    )]
    [Range(1, 10)]
    [SerializeField]
    private int neighborCandidates = 3;

    [Tooltip(
        "When enabled, border ordering only follows vertices that are " +
        "connected by an actual mesh edge."
    )]
    [SerializeField]
    private bool requireMeshEdgeConnection = true;

    [Tooltip(
        "If no connected border vertex can be found, allow the system " +
        "to fall back to spatial nearest-neighbor searching."
    )]
    [SerializeField]
    private bool allowSpatialFallback = false;


    // ============================================================
    // SHAPE
    // ============================================================

    [Header("Shape")]

    [Tooltip("Total distance the mountain travels downward.")]
    [Min(0f)]
    [SerializeField]
    private float height = 10f;

    [Tooltip("Controls the vertical progression from the plane to the bottom.")]
    [SerializeField]
    private AnimationCurve heightCurve =
        new AnimationCurve(
            new Keyframe(0f, 0f),
            new Keyframe(1f, 1f)
        );


    // ============================================================
    // RINGS
    // ============================================================

    [Header("Rings")]

    [Tooltip("Number of generated rings BELOW the original plane border.")]
    [Range(1, 30)]
    [SerializeField]
    private int ringCount = 8;

    [Tooltip("Maximum amount the lowest ring is inset from the original border.")]
    [Min(0f)]
    [SerializeField]
    private float bottomRingSize = 3f;

    [Tooltip("Controls how quickly the rings move toward the final inset.")]
    [SerializeField]
    private AnimationCurve ringsCurve =
        new AnimationCurve(
            new Keyframe(0f, 0f),
            new Keyframe(0.25f, 0.2f),
            new Keyframe(0.6f, 0.65f),
            new Keyframe(1f, 1f)
        );

    [Tooltip(
        "Maximum allowed miter length relative to the requested ring " +
        "offset. Higher values allow sharper corners."
    )]
    [Min(1f)]
    [SerializeField]
    private float miterLimit = 4f;


    // ============================================================
    // VERTEX MERGING
    // ============================================================

    [Header("Vertex Merging")]

    [Tooltip(
        "Base distance used when deciding whether vertices on a " +
        "generated ring should merge."
    )]
    [Min(0f)]
    [SerializeField]
    private float mergeDistance = 0.5f;

    [Tooltip(
        "Maximum multiplier applied to the merge distance at the " +
        "bottom ring."
    )]
    [Min(0f)]
    [SerializeField]
    private float ringDistanceMultiplier = 3f;

    [Tooltip(
        "Controls how the additional merge distance increases " +
        "from the top ring to the bottom ring."
    )]
    [SerializeField]
    private AnimationCurve ringDistanceCurve =
        new AnimationCurve(
            new Keyframe(0f, 0f),
            new Keyframe(1f, 1f)
        );

    [Tooltip(
        "Merging is always performed separately on each generated ring."
    )]
    [SerializeField]
    private bool mergePerRing = true;


    // ============================================================
    // NORMALS
    // ============================================================

    [Header("Normals")]

    [Tooltip(
        "When enabled, Unity recalculates the mountain normals after " +
        "all rings and merged vertices have been finalized."
    )]
    [SerializeField]
    private bool bakeNormals = true;


    // ============================================================
    // CONSTANTS
    // ============================================================

    private const string GeneratedObjectName =
        "Generated Underside";

    private const float Epsilon =
        0.000001f;


    // ============================================================
    // GENERATE
    // ============================================================

    [ContextMenu("Generate")]
    public void GenerateUnderside()
    {
        CacheReferences();

        if (!ValidateReferences())
            return;


        Mesh sourceMesh =
            islandMesh.sharedMesh;

        Color[] colors =
            sourceMesh.colors;


        if (!HasValidVertexColors(
                sourceMesh,
                colors))
        {
            return;
        }


        // --------------------------------------------------------
        // Find original plane border.
        // --------------------------------------------------------

        List<int> borderVertices =
            FindBlueVertices(colors);


        if (borderVertices.Count < 3)
        {
            Debug.LogError(
                "ProceduralMountains: " +
                $"Only found {borderVertices.Count} blue vertices.",
                this
            );

            return;
        }


        // --------------------------------------------------------
        // Build mesh topology lookup.
        // --------------------------------------------------------

        Dictionary<int, HashSet<int>> meshNeighbors =
            BuildMeshNeighborMap(
                sourceMesh
            );


        // --------------------------------------------------------
        // Order original plane border.
        // --------------------------------------------------------

        List<int> orderedBoundary =
            OrderBoundary(
                sourceMesh,
                borderVertices,
                meshNeighbors
            );


        if (orderedBoundary.Count < 3)
        {
            Debug.LogError(
                "ProceduralMountains: " +
                "Could not create a valid border.",
                this
            );

            return;
        }


        // --------------------------------------------------------
        // Convert original plane border to local space.
        // --------------------------------------------------------

        List<Vector3> boundary =
            ConvertBoundaryToLocalSpace(
                sourceMesh,
                orderedBoundary
            );


        // --------------------------------------------------------
        // Build generated underside.
        // --------------------------------------------------------

        Mesh generatedMesh =
            BuildMountainMesh(
                boundary
            );


        if (generatedMesh == null)
            return;


        // --------------------------------------------------------
        // Create generated object.
        // --------------------------------------------------------

        GameObject mountainObject =
            CreateMountainObject();


        MeshFilter meshFilter =
            mountainObject.GetComponent<MeshFilter>();

        MeshRenderer meshRenderer =
            mountainObject.GetComponent<MeshRenderer>();


        meshFilter.sharedMesh =
            generatedMesh;


        if (cliffMaterial != null)
        {
            meshRenderer.sharedMaterial =
                cliffMaterial;
        }
    }


    // ============================================================
    // REFERENCES
    // ============================================================

    private void CacheReferences()
    {
        if (islandMesh == null)
        {
            islandMesh =
                GetComponent<MeshFilter>();
        }
    }


    // ============================================================
    // VALIDATION
    // ============================================================

    private bool ValidateReferences()
    {
        if (islandMesh == null)
        {
            Debug.LogError(
                "ProceduralMountains: " +
                "Island Mesh is missing.",
                this
            );

            return false;
        }


        if (islandMesh.sharedMesh == null)
        {
            Debug.LogError(
                "ProceduralMountains: " +
                "Island Mesh has no mesh.",
                this
            );

            return false;
        }


        if (ringCount < 1)
        {
            ringCount = 1;
        }


        if (neighborCandidates < 1)
        {
            neighborCandidates = 1;
        }


        if (miterLimit < 1f)
        {
            miterLimit = 1f;
        }


        return true;
    }


    private bool HasValidVertexColors(
        Mesh mesh,
        Color[] colors)
    {
        if (colors == null ||
            colors.Length != mesh.vertexCount)
        {
            Debug.LogError(
                "ProceduralMountains: " +
                "Mesh does not contain usable vertex colors.",
                this
            );

            return false;
        }


        return true;
    }


    // ============================================================
    // FIND BORDER VERTICES
    // ============================================================

    private List<int> FindBlueVertices(
        Color[] colors)
    {
        List<int> result =
            new List<int>();


        for (int i = 0;
             i < colors.Length;
             i++)
        {
            if (colors[i].b >= blueThreshold)
            {
                result.Add(i);
            }
        }


        return result;
    }


    // ============================================================
    // BUILD MESH NEIGHBOR MAP
    // ============================================================

    private Dictionary<int, HashSet<int>> BuildMeshNeighborMap(
        Mesh mesh)
    {
        Dictionary<int, HashSet<int>> neighbors =
            new Dictionary<int, HashSet<int>>();


        Vector3[] vertices =
            mesh.vertices;


        for (int i = 0;
             i < vertices.Length;
             i++)
        {
            neighbors[i] =
                new HashSet<int>();
        }


        int[] triangles =
            mesh.triangles;


        for (int i = 0;
             i < triangles.Length;
             i += 3)
        {
            int a =
                triangles[i];

            int b =
                triangles[i + 1];

            int c =
                triangles[i + 2];


            AddMeshEdge(
                neighbors,
                a,
                b
            );


            AddMeshEdge(
                neighbors,
                b,
                c
            );


            AddMeshEdge(
                neighbors,
                c,
                a
            );
        }


        return neighbors;
    }


    // ============================================================
    // ADD MESH EDGE
    // ============================================================

    private void AddMeshEdge(
        Dictionary<int, HashSet<int>> neighbors,
        int a,
        int b)
    {
        if (!neighbors.ContainsKey(a))
        {
            neighbors[a] =
                new HashSet<int>();
        }


        if (!neighbors.ContainsKey(b))
        {
            neighbors[b] =
                new HashSet<int>();
        }


        neighbors[a].Add(b);
        neighbors[b].Add(a);
    }


    // ============================================================
    // ORDER BORDER
    // ============================================================

    private List<int> OrderBoundary(
        Mesh mesh,
        List<int> vertices,
        Dictionary<int, HashSet<int>> meshNeighbors)
    {
        Vector3[] meshVertices =
            mesh.vertices;


        HashSet<int> borderSet =
            new HashSet<int>(
                vertices
            );


        List<int> remaining =
            new List<int>(vertices);


        List<int> ordered =
            new List<int>(
                vertices.Count
            );


        int current =
            FindLeftMostVertex(
                meshVertices,
                remaining
            );


        ordered.Add(current);
        remaining.Remove(current);


        Vector3 previousDirection =
            Vector3.zero;


        int safety =
            vertices.Count * 2;


        while (remaining.Count > 0 &&
               safety-- > 0)
        {
            List<int> candidates =
                FindConnectedBorderCandidates(
                    meshVertices,
                    current,
                    remaining,
                    borderSet,
                    meshNeighbors
                );


            if (candidates.Count == 0 &&
                !requireMeshEdgeConnection)
            {
                candidates =
                    FindNearestCandidates(
                        meshVertices,
                        current,
                        remaining
                    );
            }
            else if (candidates.Count == 0 &&
                     allowSpatialFallback)
            {
                candidates =
                    FindNearestCandidates(
                        meshVertices,
                        current,
                        remaining
                    );


                if (candidates.Count > 0)
                {
                    Debug.LogWarning(
                        "ProceduralMountains: " +
                        $"No connected border neighbor found for " +
                        $"vertex {current}. Using spatial fallback.",
                        this
                    );
                }
            }


            if (candidates.Count == 0)
            {
                Debug.LogWarning(
                    "ProceduralMountains: " +
                    $"Could not find a connected next border vertex " +
                    $"from vertex {current}.",
                    this
                );

                break;
            }


            int next =
                ChooseBestCandidate(
                    meshVertices,
                    current,
                    candidates,
                    previousDirection
                );


            Vector3 difference =
                meshVertices[next] -
                meshVertices[current];


            float distance =
                difference.magnitude;


            if (distance >
                maximumNeighborDistance)
            {
                Debug.LogWarning(
                    "ProceduralMountains: " +
                    $"Border gap of {distance:F3} exceeds " +
                    $"Maximum Neighbor Distance.",
                    this
                );

                break;
            }


            previousDirection =
                difference.normalized;


            ordered.Add(next);
            remaining.Remove(next);


            current =
                next;
        }


        if (ordered.Count != vertices.Count)
        {
            Debug.LogWarning(
                "ProceduralMountains: " +
                $"Only traced {ordered.Count} / " +
                $"{vertices.Count} border vertices.",
                this
            );
        }


        return ordered;
    }


    // ============================================================
    // FIND CONNECTED BORDER CANDIDATES
    // ============================================================

    private List<int> FindConnectedBorderCandidates(
        Vector3[] vertices,
        int current,
        List<int> remaining,
        HashSet<int> borderSet,
        Dictionary<int, HashSet<int>> meshNeighbors)
    {
        List<VertexDistance> distances =
            new List<VertexDistance>();


        if (!meshNeighbors.TryGetValue(
                current,
                out HashSet<int> connected))
        {
            return new List<int>();
        }


        for (int i = 0;
             i < remaining.Count;
             i++)
        {
            int candidate =
                remaining[i];


            if (!borderSet.Contains(candidate))
                continue;


            if (!connected.Contains(candidate))
                continue;


            Vector3 difference =
                vertices[candidate] -
                vertices[current];


            distances.Add(
                new VertexDistance(
                    candidate,
                    difference.sqrMagnitude
                )
            );
        }


        distances.Sort(
            (a, b) =>
                a.distance.CompareTo(
                    b.distance
                )
        );


        int count =
            Mathf.Min(
                neighborCandidates,
                distances.Count
            );


        List<int> result =
            new List<int>(count);


        for (int i = 0;
             i < count;
             i++)
        {
            result.Add(
                distances[i].vertex
            );
        }


        return result;
    }


    // ============================================================
    // FIND LEFTMOST VERTEX
    // ============================================================

    private int FindLeftMostVertex(
        Vector3[] vertices,
        List<int> indices)
    {
        int best =
            indices[0];


        for (int i = 1;
             i < indices.Count;
             i++)
        {
            int candidate =
                indices[i];


            if (vertices[candidate].x <
                vertices[best].x)
            {
                best =
                    candidate;
            }
        }


        return best;
    }


    // ============================================================
    // FIND NEAREST CANDIDATES
    // ============================================================

    private List<int> FindNearestCandidates(
        Vector3[] vertices,
        int current,
        List<int> remaining)
    {
        List<VertexDistance> distances =
            new List<VertexDistance>(
                remaining.Count
            );


        Vector3 currentPosition =
            vertices[current];


        for (int i = 0;
             i < remaining.Count;
             i++)
        {
            int vertex =
                remaining[i];


            Vector3 difference =
                vertices[vertex] -
                currentPosition;


            distances.Add(
                new VertexDistance(
                    vertex,
                    difference.sqrMagnitude
                )
            );
        }


        distances.Sort(
            (a, b) =>
                a.distance.CompareTo(
                    b.distance
                )
        );


        int count =
            Mathf.Min(
                neighborCandidates,
                distances.Count
            );


        List<int> result =
            new List<int>(count);


        for (int i = 0;
             i < count;
             i++)
        {
            result.Add(
                distances[i].vertex
            );
        }


        return result;
    }


    // ============================================================
    // CHOOSE BEST CANDIDATE
    // ============================================================

    private int ChooseBestCandidate(
        Vector3[] vertices,
        int current,
        List<int> candidates,
        Vector3 previousDirection)
    {
        if (previousDirection == Vector3.zero)
            return candidates[0];


        Vector3 currentPosition =
            vertices[current];


        int best =
            candidates[0];


        float bestScore =
            float.MaxValue;


        for (int i = 0;
             i < candidates.Count;
             i++)
        {
            int candidate =
                candidates[i];


            Vector3 difference =
                vertices[candidate] -
                currentPosition;


            float distance =
                difference.magnitude;


            if (distance <= Epsilon)
                continue;


            Vector3 direction =
                difference /
                distance;


            float directionDifference =
                1f -
                Vector3.Dot(
                    previousDirection,
                    direction
                );


            float score =
                distance +
                directionDifference *
                distance;


            if (score < bestScore)
            {
                bestScore =
                    score;

                best =
                    candidate;
            }
        }


        return best;
    }


    // ============================================================
    // CONVERT BORDER TO LOCAL SPACE
    // ============================================================

    private List<Vector3> ConvertBoundaryToLocalSpace(
        Mesh mesh,
        List<int> orderedBoundary)
    {
        Vector3[] vertices =
            mesh.vertices;


        List<Vector3> boundary =
            new List<Vector3>(
                orderedBoundary.Count
            );


        for (int i = 0;
             i < orderedBoundary.Count;
             i++)
        {
            Vector3 worldPosition =
                islandMesh.transform.TransformPoint(
                    vertices[
                        orderedBoundary[i]
                    ]
                );


            Vector3 localPosition =
                transform.InverseTransformPoint(
                    worldPosition
                );


            boundary.Add(
                localPosition
            );
        }


        return boundary;
    }


    // ============================================================
    // BUILD MOUNTAIN MESH
    // ============================================================

    private Mesh BuildMountainMesh(
        List<Vector3> boundary)
    {
        int boundaryCount =
            boundary.Count;


        Vector3 axis =
            Vector3.forward;


        Vector3 reference =
            Mathf.Abs(
                Vector3.Dot(
                    axis,
                    Vector3.up
                )
            ) < 0.99f
            ? Vector3.up
            : Vector3.right;


        Vector3 right =
            Vector3.Cross(
                reference,
                axis
            ).normalized;


        Vector3 forward =
            Vector3.Cross(
                axis,
                right
            ).normalized;


        Vector2[] points =
            new Vector2[
                boundaryCount
            ];


        for (int i = 0;
             i < boundaryCount;
             i++)
        {
            points[i] =
                new Vector2(
                    Vector3.Dot(
                        boundary[i],
                        right
                    ),
                    Vector3.Dot(
                        boundary[i],
                        forward
                    )
                );
        }


        bool clockwise =
            SignedArea(points) < 0f;


        int totalRings =
            ringCount + 1;


        List<Vector3[]> rings =
            new List<Vector3[]>(
                totalRings
            );


        // --------------------------------------------------------
        // RING 0 — ORIGINAL BORDER
        // --------------------------------------------------------

        Vector3[] topRing =
            new Vector3[
                boundaryCount
            ];


        for (int i = 0;
             i < boundaryCount;
             i++)
        {
            topRing[i] =
                boundary[i];
        }


        rings.Add(topRing);


        // --------------------------------------------------------
        // GENERATED RINGS
        // --------------------------------------------------------

        for (int ring = 1;
             ring < totalRings;
             ring++)
        {
            float t =
                ring /
                (float)ringCount;


            float inset =
                bottomRingSize *
                ringsCurve.Evaluate(t);


            Vector2[] insetPoints =
                OffsetPolygon(
                    points,
                    inset,
                    clockwise
                );


            float heightT =
                heightCurve.Evaluate(t);


            Vector3[] ringVertices =
                new Vector3[
                    boundaryCount
                ];


            for (int i = 0;
                 i < boundaryCount;
                 i++)
            {
                Vector2 point =
                    insetPoints[i];


                float originalHeight =
                    Vector3.Dot(
                        boundary[i],
                        axis
                    );


                float bottomHeight =
                    originalHeight -
                    height;


                float ringHeight =
                    Mathf.Lerp(
                        originalHeight,
                        bottomHeight,
                        heightT
                    );


                ringVertices[i] =
                    right * point.x +
                    forward * point.y +
                    axis * ringHeight;
            }


            // ----------------------------------------------------
            // Ring-specific merge distance.
            // ----------------------------------------------------

            float mergeT =
                ringDistanceCurve.Evaluate(t);


            float ringMergeMultiplier =
                Mathf.Lerp(
                    1f,
                    ringDistanceMultiplier,
                    mergeT
                );


            float ringMergeDistance =
                mergeDistance *
                ringMergeMultiplier;


            if (mergePerRing &&
                ringMergeDistance > 0f)
            {
                ringVertices =
                    MergeRingVertices(
                        ringVertices,
                        ringMergeDistance
                    );
            }


            rings.Add(
                ringVertices
            );
        }


        // --------------------------------------------------------
        // Build vertices.
        // --------------------------------------------------------

        List<Vector3> vertices =
            new List<Vector3>(
                boundaryCount *
                totalRings
            );


        for (int ring = 0;
             ring < rings.Count;
             ring++)
        {
            vertices.AddRange(
                rings[ring]
            );
        }


        // --------------------------------------------------------
        // Build triangles.
        // --------------------------------------------------------

        List<int> triangles =
            new List<int>(
                boundaryCount *
                (totalRings - 1) *
                6
            );


        for (int ring = 0;
             ring < totalRings - 1;
             ring++)
        {
            int currentStart =
                ring *
                boundaryCount;


            int nextStart =
                (ring + 1) *
                boundaryCount;


            for (int i = 0;
                 i < boundaryCount;
                 i++)
            {
                int next =
                    (i + 1) %
                    boundaryCount;


                int a =
                    currentStart +
                    i;


                int b =
                    currentStart +
                    next;


                int c =
                    nextStart +
                    i;


                int d =
                    nextStart +
                    next;


                if (!IsDegenerateTriangle(
                        vertices[a],
                        vertices[b],
                        vertices[c]))
                {
                    triangles.Add(a);
                    triangles.Add(b);
                    triangles.Add(c);
                }


                if (!IsDegenerateTriangle(
                        vertices[b],
                        vertices[d],
                        vertices[c]))
                {
                    triangles.Add(b);
                    triangles.Add(d);
                    triangles.Add(c);
                }
            }
        }


        // --------------------------------------------------------
        // Create mesh.
        // --------------------------------------------------------

        Mesh mesh =
            new Mesh
            {
                name =
                    "Generated Mountain"
            };


        if (vertices.Count > 65535)
        {
            mesh.indexFormat =
                UnityEngine.Rendering.IndexFormat.UInt32;
        }


        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);


        // --------------------------------------------------------
        // Flip winding.
        // --------------------------------------------------------

        FlipTriangleWinding(mesh);


        // --------------------------------------------------------
        // Normals AFTER all geometry is finalized.
        // --------------------------------------------------------

        if (bakeNormals)
        {
            mesh.RecalculateNormals();
        }


        mesh.RecalculateBounds();


        return mesh;
    }


    // ============================================================
    // MERGE GENERATED RING VERTICES
    // ============================================================

    private Vector3[] MergeRingVertices(
        Vector3[] input,
        float currentMergeDistance)
    {
        int count =
            input.Length;


        if (count < 2)
            return input;


        float mergeDistanceSqr =
            currentMergeDistance *
            currentMergeDistance;


        Vector3[] result =
            new Vector3[count];


        bool[] merged =
            new bool[count];


        for (int i = 0;
             i < count;
             i++)
        {
            if (merged[i])
                continue;


            Vector3 accumulated =
                input[i];


            int mergeCount =
                1;


            merged[i] =
                true;


            for (int j = i + 1;
                 j < count;
                 j++)
            {
                if (merged[j])
                    continue;


                float distanceSqr =
                    (
                        input[j] -
                        input[i]
                    ).sqrMagnitude;


                if (distanceSqr <=
                    mergeDistanceSqr)
                {
                    accumulated +=
                        input[j];

                    mergeCount++;

                    merged[j] =
                        true;
                }
            }


            Vector3 mergedPosition =
                accumulated /
                mergeCount;


            for (int j = i;
                 j < count;
                 j++)
            {
                if (merged[j] &&
                    (
                        input[j] -
                        input[i]
                    ).sqrMagnitude <=
                    mergeDistanceSqr)
                {
                    result[j] =
                        mergedPosition;
                }
            }
        }


        for (int i = 0;
             i < count;
             i++)
        {
            if (result[i] == Vector3.zero &&
                input[i] != Vector3.zero)
            {
                result[i] =
                    input[i];
            }
        }


        return result;
    }


    // ============================================================
    // DEGENERATE TRIANGLE CHECK
    // ============================================================

    private bool IsDegenerateTriangle(
        Vector3 a,
        Vector3 b,
        Vector3 c)
    {
        Vector3 cross =
            Vector3.Cross(
                b - a,
                c - a
            );


        return cross.sqrMagnitude <=
               Epsilon * Epsilon;
    }


    // ============================================================
    // FLIP TRIANGLE WINDING
    // ============================================================

    private void FlipTriangleWinding(
        Mesh mesh)
    {
        int[] triangles =
            mesh.triangles;


        for (int i = 0;
             i < triangles.Length;
             i += 3)
        {
            int temp =
                triangles[i];


            triangles[i] =
                triangles[i + 1];


            triangles[i + 1] =
                temp;
        }


        mesh.triangles =
            triangles;
    }


    // ============================================================
    // POLYGON OFFSET
    // ============================================================
    //
    // IMPORTANT:
    //
    // This version protects against the offset accidentally
    // sending a vertex toward the polygon center.
    //
    // The calculated miter is accepted only when:
    //
    // 1. It actually moves outward.
    // 2. It isn't excessively long.
    //
    // Otherwise we use the averaged outward normal.
    //
    // ============================================================

    private Vector2[] OffsetPolygon(
        Vector2[] polygon,
        float distance,
        bool clockwise)
    {
        int count =
            polygon.Length;


        Vector2[] result =
            new Vector2[count];


        if (distance <= 0f)
        {
            for (int i = 0;
                 i < count;
                 i++)
            {
                result[i] =
                    polygon[i];
            }

            return result;
        }


        for (int i = 0;
             i < count;
             i++)
        {
            int previous =
                (i - 1 + count) %
                count;


            int next =
                (i + 1) %
                count;


            Vector2 current =
                polygon[i];


            Vector2 previousPoint =
                polygon[previous];


            Vector2 nextPoint =
                polygon[next];


            Vector2 edgeA =
                (
                    current -
                    previousPoint
                ).normalized;


            Vector2 edgeB =
                (
                    nextPoint -
                    current
                ).normalized;


            Vector2 normalA;
            Vector2 normalB;


            if (clockwise)
            {
                normalA =
                    new Vector2(
                        -edgeA.y,
                        edgeA.x
                    );


                normalB =
                    new Vector2(
                        -edgeB.y,
                        edgeB.x
                    );
            }
            else
            {
                normalA =
                    new Vector2(
                        edgeA.y,
                        -edgeA.x
                    );


                normalB =
                    new Vector2(
                        edgeB.y,
                        -edgeB.x
                    );
            }


            Vector2 averageNormal =
                (
                    normalA +
                    normalB
                );


            if (averageNormal.sqrMagnitude <=
                Epsilon)
            {
                averageNormal =
                    normalA;
            }
            else
            {
                averageNormal.Normalize();
            }


            // ----------------------------------------------------
            // Offset both edge lines.
            // ----------------------------------------------------

            Vector2 linePointA =
                current +
                normalA *
                distance;


            Vector2 linePointB =
                current +
                normalB *
                distance;


            Vector2 intersection;


            bool success =
                LineIntersection(
                    linePointA,
                    edgeA,
                    linePointB,
                    edgeB,
                    out intersection
                );


            bool validMiter =
                success;


            if (validMiter)
            {
                Vector2 offset =
                    intersection -
                    current;


                // ------------------------------------------------
                // Check direction.
                //
                // Dot must be positive:
                //
                // intersection is actually outward.
                // ------------------------------------------------

                float outwardAmount =
                    Vector2.Dot(
                        offset,
                        averageNormal
                    );


                if (outwardAmount <=
                    Epsilon)
                {
                    validMiter =
                        false;
                }


                // ------------------------------------------------
                // Prevent extreme miter spikes.
                // ------------------------------------------------

                float maximumMiterDistance =
                    distance *
                    miterLimit;


                if (offset.sqrMagnitude >
                    maximumMiterDistance *
                    maximumMiterDistance)
                {
                    validMiter =
                        false;
                }
            }


            if (validMiter)
            {
                result[i] =
                    intersection;
            }
            else
            {
                // ------------------------------------------------
                // Safe fallback.
                //
                // This is guaranteed to move the vertex outward
                // instead of toward the polygon center.
                // ------------------------------------------------

                result[i] =
                    current +
                    averageNormal *
                    distance;
            }
        }


        return result;
    }


    // ============================================================
    // LINE INTERSECTION
    // ============================================================

    private bool LineIntersection(
        Vector2 p1,
        Vector2 d1,
        Vector2 p2,
        Vector2 d2,
        out Vector2 intersection)
    {
        float cross =
            d1.x * d2.y -
            d1.y * d2.x;


        if (Mathf.Abs(cross) <
            Epsilon)
        {
            intersection =
                Vector2.zero;

            return false;
        }


        Vector2 difference =
            p2 - p1;


        float t =
            (
                difference.x * d2.y -
                difference.y * d2.x
            ) /
            cross;


        intersection =
            p1 +
            d1 *
            t;


        return true;
    }


    // ============================================================
    // SIGNED AREA
    // ============================================================

    private float SignedArea(
        Vector2[] polygon)
    {
        float area =
            0f;


        for (int i = 0;
             i < polygon.Length;
             i++)
        {
            int next =
                (i + 1) %
                polygon.Length;


            area +=
                polygon[i].x *
                polygon[next].y -
                polygon[next].x *
                polygon[i].y;
        }


        return area * 0.5f;
    }


    // ============================================================
    // CREATE GENERATED OBJECT
    // ============================================================

    private GameObject CreateMountainObject()
    {
        Transform existing =
            transform.Find(
                GeneratedObjectName
            );


        if (existing != null)
        {
            if (Application.isPlaying)
            {
                Destroy(
                    existing.gameObject
                );
            }
            else
            {
                DestroyImmediate(
                    existing.gameObject
                );
            }
        }


        GameObject mountain =
            new GameObject(
                GeneratedObjectName
            );


        mountain.transform.SetParent(
            transform,
            false
        );


        mountain.transform.localPosition =
            Vector3.zero;


        mountain.transform.localRotation =
            Quaternion.identity;


        mountain.transform.localScale =
            Vector3.one;


        mountain.AddComponent<MeshFilter>();
        mountain.AddComponent<MeshRenderer>();


        return mountain;
    }


    // ============================================================
    // VERTEX DISTANCE
    // ============================================================

    private struct VertexDistance
    {
        public int vertex;
        public float distance;


        public VertexDistance(
            int vertex,
            float distance)
        {
            this.vertex =
                vertex;


            this.distance =
                distance;
        }
    }
}
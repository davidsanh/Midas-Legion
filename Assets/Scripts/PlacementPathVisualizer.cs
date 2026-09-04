using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class PlacementPathVisualizer : MonoBehaviour
{
    // ============================================================
    // MATERIAL
    // ============================================================

    [Header("Path Material")]

    [Tooltip("Your URP Unlit path material.")]
    [SerializeField]
    private Material pathMaterial;

    [Tooltip("Color used when the path is valid.")]
    [SerializeField]
    private Color validColor = Color.green;

    [Tooltip("Color used when the path is invalid.")]
    [SerializeField]
    private Color invalidColor = Color.red;

    // IMPORTANT:
    // URP Unlit uses _BaseColor.
    // This has NOTHING to do with the skeleton's _GoldColor.
    private static readonly int BaseColorProperty =
        Shader.PropertyToID("_BaseColor");


    // ============================================================
    // PATH SHAPE
    // ============================================================

    [Header("Path Shape")]

    [SerializeField, Min(0.01f)]
    private float pathWidth = 0.8f;

    [Tooltip("How far the center rises above the borders.")]
    [SerializeField, Min(0f)]
    private float centerHeight = 0.12f;

    [SerializeField]
    private float groundOffset = 0.025f;

    [SerializeField, Min(0)]
    private int subdivisionsPerSegment = 3;


    // ============================================================
    // GROUND FOLLOWING
    // ============================================================

    [Header("Ground Following")]

    [SerializeField]
    private LayerMask groundMask;

    [SerializeField, Min(0.1f)]
    private float groundRaycastHeight = 5f;

    [SerializeField, Min(0.1f)]
    private float groundRaycastDistance = 20f;

    [SerializeField]
    private float groundProbeOffset = 0.025f;


    // ============================================================
    // MITER
    // ============================================================

    [Header("Mitered Corners")]

    [SerializeField, Min(1f)]
    private float miterLimit = 4f;


    // ============================================================
    // UV
    // ============================================================

    [Header("UV")]

    [SerializeField, Min(0.01f)]
    private float uvRepeatDistance = 1f;

    [SerializeField, Min(0.01f)]
    private float uvWidthScale = 1f;


    // ============================================================
    // TAPER
    // ============================================================

    [Header("Tapered Ends")]

    [SerializeField, Range(0f, 1f)]
    private float endTaper = 0.65f;

    [SerializeField, Min(0)]
    private int startTaperSamples = 1;

    [SerializeField, Min(0)]
    private int endTaperSamples = 1;


    // ============================================================
    // DEBUG
    // ============================================================

    [Header("Debug")]

    [SerializeField]
    private bool debugLogs = false;


    // ============================================================
    // COMPONENTS
    // ============================================================

    private MeshFilter meshFilter;

    private MeshRenderer meshRenderer;

    private Mesh pathMesh;

    private MaterialPropertyBlock materialPropertyBlock;


    // ============================================================
    // STATE
    // ============================================================

    private bool pathVisible;

    private bool placementValid;


    // ============================================================
    // UNITY
    // ============================================================

    private void Awake()
    {
        meshFilter =
            GetComponent<MeshFilter>();

        meshRenderer =
            GetComponent<MeshRenderer>();


        materialPropertyBlock =
            new MaterialPropertyBlock();


        // --------------------------------------------------------
        // Runtime mesh
        // --------------------------------------------------------

        pathMesh =
            new Mesh();

        pathMesh.name =
            "Placement Path Mesh";

        pathMesh.MarkDynamic();


        meshFilter.sharedMesh =
            pathMesh;


        // --------------------------------------------------------
        // Assign the path's own URP Unlit material.
        // --------------------------------------------------------

        if (pathMaterial != null)
        {
            meshRenderer.sharedMaterial =
                pathMaterial;
        }


        UpdateMaterialColor();


        HidePath();
    }


    private void OnDestroy()
    {
        if (pathMesh != null)
        {
            Destroy(pathMesh);
        }
    }


    // ============================================================
    // VISIBILITY
    // ============================================================

    public void ShowPath()
    {
        pathVisible =
            true;


        gameObject.SetActive(
            true
        );


        UpdateMaterialColor();
    }


    public void HidePath()
    {
        pathVisible =
            false;


        // --------------------------------------------------------
        // Do not destroy the mesh.
        //
        // This is useful because if we simply hide the path and
        // then start another aiming operation, the old mesh can
        // remain stored until a new valid path replaces it.
        //
        // The GameObject itself is what controls visibility.
        // --------------------------------------------------------

        gameObject.SetActive(
            false
        );
    }


    // ============================================================
    // PATH COLOR
    // ============================================================

    public void SetPlacementValidity(
        bool valid)
    {
        placementValid =
            valid;


        UpdateMaterialColor();
    }


    private void UpdateMaterialColor()
    {
        if (meshRenderer == null)
            return;


        if (materialPropertyBlock == null)
        {
            materialPropertyBlock =
                new MaterialPropertyBlock();
        }


        Color color =
            placementValid
            ? validColor
            : invalidColor;


        meshRenderer.GetPropertyBlock(
            materialPropertyBlock
        );


        // --------------------------------------------------------
        // IMPORTANT:
        //
        // The path is URP Unlit.
        //
        // We change _BaseColor.
        //
        // We NEVER touch _GoldColor here.
        // --------------------------------------------------------

        materialPropertyBlock.SetColor(
            BaseColorProperty,
            color
        );


        meshRenderer.SetPropertyBlock(
            materialPropertyBlock
        );
    }


    // ============================================================
    // UPDATE PATH
    // ============================================================

    /// <summary>
    /// Attempts to create a complete NavMesh path.
    ///
    /// Returns TRUE when a new valid path was generated.
    ///
    /// Returns FALSE when no valid complete path exists.
    ///
    /// IMPORTANT:
    /// A failed attempt does NOT destroy the previous successful
    /// path. This allows the player to keep seeing the last
    /// available route while moving the mouse into invalid areas.
    /// </summary>
    public bool UpdatePath(
        Vector3 start,
        Vector3 end)
    {
        NavMeshPath navPath =
            new NavMeshPath();


        // --------------------------------------------------------
        // START
        // --------------------------------------------------------

        if (!NavMesh.SamplePosition(
            start,
            out NavMeshHit startHit,
            2f,
            NavMesh.AllAreas))
        {
            return false;
        }


        // --------------------------------------------------------
        // END
        // --------------------------------------------------------

        if (!NavMesh.SamplePosition(
            end,
            out NavMeshHit endHit,
            2f,
            NavMesh.AllAreas))
        {
            return false;
        }


        // --------------------------------------------------------
        // CALCULATE NAVMESH PATH
        // --------------------------------------------------------

        bool calculated =
            NavMesh.CalculatePath(
                startHit.position,
                endHit.position,
                NavMesh.AllAreas,
                navPath
            );


        if (!calculated)
        {
            return false;
        }


        // --------------------------------------------------------
        // NEED AT LEAST TWO CORNERS
        // --------------------------------------------------------

        if (navPath.corners == null ||
            navPath.corners.Length < 2)
        {
            return false;
        }


        // --------------------------------------------------------
        // PARTIAL PATH = INVALID
        //
        // This is important for placement.
        // --------------------------------------------------------

        if (navPath.status !=
            NavMeshPathStatus.PathComplete)
        {
            return false;
        }


        // --------------------------------------------------------
        // SUBDIVIDE
        // --------------------------------------------------------

        Vector3[] densePath =
            SubdividePath(
                navPath.corners
            );


        if (densePath == null ||
            densePath.Length < 2)
        {
            return false;
        }


        // --------------------------------------------------------
        // FOLLOW GROUND
        // --------------------------------------------------------

        SnapPathToGround(
            densePath
        );


        // --------------------------------------------------------
        // BUILD MESH
        //
        // This is only reached for a valid path.
        //
        // Therefore a failed path calculation never overwrites
        // the previous visible path mesh.
        // --------------------------------------------------------

        BuildPathMesh(
            densePath
        );


        ShowPath();


        return true;
    }


    // ============================================================
    // SUBDIVIDE
    // ============================================================

    private Vector3[] SubdividePath(
        Vector3[] corners)
    {
        if (corners == null ||
            corners.Length < 2)
        {
            return null;
        }


        List<Vector3> result =
            new List<Vector3>();


        result.Add(
            corners[0]
        );


        for (int i = 0;
             i < corners.Length - 1;
             i++)
        {
            Vector3 a =
                corners[i];

            Vector3 b =
                corners[i + 1];


            int steps =
                subdivisionsPerSegment + 1;


            for (int s = 1;
                 s <= steps;
                 s++)
            {
                float t =
                    s /
                    (float)steps;


                Vector3 point =
                    Vector3.Lerp(
                        a,
                        b,
                        t
                    );


                result.Add(
                    point
                );
            }
        }


        return result.ToArray();
    }


    // ============================================================
    // GROUND SNAP
    // ============================================================

    private void SnapPathToGround(
        Vector3[] points)
    {
        if (points == null)
            return;


        for (int i = 0;
             i < points.Length;
             i++)
        {
            Vector3 point =
                points[i];


            Vector3 rayOrigin =
                point +
                Vector3.up *
                groundRaycastHeight;


            if (Physics.Raycast(
                rayOrigin,
                Vector3.down,
                out RaycastHit groundHit,
                groundRaycastDistance,
                groundMask,
                QueryTriggerInteraction.Ignore))
            {
                point.y =
                    groundHit.point.y +
                    groundProbeOffset;
            }
            else
            {
                point.y +=
                    groundOffset;
            }


            points[i] =
                point;
        }
    }


    // ============================================================
    // BUILD MESH
    // ============================================================

    private void BuildPathMesh(
        Vector3[] points)
    {
        if (points == null ||
            points.Length < 2)
        {
            return;
        }


        int count =
            points.Length;


        // --------------------------------------------------------
        // Three vertices per sample:
        //
        // LEFT
        // CENTER
        // RIGHT
        //
        // The center is raised to create the puddle-like shape.
        // --------------------------------------------------------

        const int verticesPerSample = 3;


        Vector3[] vertices =
            new Vector3[
                count *
                verticesPerSample
            ];


        Vector2[] uvs =
            new Vector2[
                vertices.Length
            ];


        float accumulatedDistance =
            0f;


        for (int i = 0;
             i < count;
             i++)
        {
            Vector3 point =
                points[i];


            Vector3 forward =
                GetPathForward(
                    points,
                    i
                );


            Vector3 right =
                Vector3.Cross(
                    Vector3.up,
                    forward
                ).normalized;


            Vector3 miter =
                GetMiterDirection(
                    points,
                    i,
                    forward,
                    right
                );


            float miterScale =
                GetMiterScale(
                    points,
                    i,
                    miter
                );


            float halfWidth =
                pathWidth *
                0.5f;


            float taper =
                GetEndTaper(
                    i,
                    count
                );


            halfWidth *=
                taper;


            Vector3 left =
                point -
                miter *
                halfWidth *
                miterScale;


            Vector3 rightPoint =
                point +
                miter *
                halfWidth *
                miterScale;


            // ----------------------------------------------------
            // Raised center.
            // ----------------------------------------------------

            Vector3 center =
                point +
                Vector3.up *
                (
                    centerHeight *
                    taper
                );


            if (i > 0)
            {
                accumulatedDistance +=
                    Vector3.Distance(
                        points[i - 1],
                        points[i]
                    );
            }


            float u =
                accumulatedDistance /
                uvRepeatDistance;


            int baseIndex =
                i *
                verticesPerSample;


            vertices[baseIndex] =
                left;


            vertices[baseIndex + 1] =
                center;


            vertices[baseIndex + 2] =
                rightPoint;


            // ----------------------------------------------------
            // Repeating UVs along path.
            // ----------------------------------------------------

            uvs[baseIndex] =
                new Vector2(
                    u,
                    0f
                );


            uvs[baseIndex + 1] =
                new Vector2(
                    u,
                    0.5f *
                    uvWidthScale
                );


            uvs[baseIndex + 2] =
                new Vector2(
                    u,
                    1f *
                    uvWidthScale
                );
        }


        // ========================================================
        // TRIANGLES
        // ========================================================

        List<int> triangles =
            new List<int>();


        for (int i = 0;
             i < count - 1;
             i++)
        {
            int current =
                i *
                verticesPerSample;


            int next =
                (i + 1) *
                verticesPerSample;


            // ----------------------------------------------------
            // LEFT -> CENTER
            // ----------------------------------------------------

            AddQuad(
                triangles,
                current,
                current + 1,
                next,
                next + 1
            );


            // ----------------------------------------------------
            // CENTER -> RIGHT
            // ----------------------------------------------------

            AddQuad(
                triangles,
                current + 1,
                current + 2,
                next + 1,
                next + 2
            );
        }


        // ========================================================
        // APPLY MESH
        // ========================================================

        pathMesh.Clear();


        pathMesh.vertices =
            vertices;


        pathMesh.uv =
            uvs;


        pathMesh.triangles =
            triangles.ToArray();


        // --------------------------------------------------------
        // Normals
        // --------------------------------------------------------

        pathMesh.RecalculateNormals();


        // --------------------------------------------------------
        // Bounds
        // --------------------------------------------------------

        pathMesh.RecalculateBounds();


        // --------------------------------------------------------
        // Tangents
        //
        // Useful if the material is later changed to a lit
        // shader, and harmless for the Unlit material.
        // --------------------------------------------------------

        RecalculateTangents(
            pathMesh
        );


        meshFilter.sharedMesh =
            pathMesh;
    }


    // ============================================================
    // QUAD
    // ============================================================

    private void AddQuad(
        List<int> triangles,
        int a,
        int b,
        int c,
        int d)
    {
        // --------------------------------------------------------
        // Upward-facing winding.
        // --------------------------------------------------------

        triangles.Add(a);
        triangles.Add(c);
        triangles.Add(b);

        triangles.Add(b);
        triangles.Add(c);
        triangles.Add(d);
    }


    // ============================================================
    // PATH FORWARD
    // ============================================================

    private Vector3 GetPathForward(
        Vector3[] points,
        int index)
    {
        Vector3 forward;


        if (index == 0)
        {
            forward =
                points[1] -
                points[0];
        }
        else if (index ==
                 points.Length - 1)
        {
            forward =
                points[index] -
                points[index - 1];
        }
        else
        {
            Vector3 previous =
                points[index] -
                points[index - 1];


            Vector3 next =
                points[index + 1] -
                points[index];


            forward =
                previous.normalized +
                next.normalized;
        }


        forward.y = 0f;


        if (forward.sqrMagnitude <
            0.0001f)
        {
            forward =
                Vector3.forward;
        }


        return forward.normalized;
    }


    // ============================================================
    // MITER
    // ============================================================

    private Vector3 GetMiterDirection(
        Vector3[] points,
        int index,
        Vector3 forward,
        Vector3 currentRight)
    {
        if (index == 0 ||
            index == points.Length - 1)
        {
            return currentRight;
        }


        Vector3 previous =
            points[index] -
            points[index - 1];


        Vector3 next =
            points[index + 1] -
            points[index];


        previous.y = 0f;
        next.y = 0f;


        if (previous.sqrMagnitude <
            0.0001f ||
            next.sqrMagnitude <
            0.0001f)
        {
            return currentRight;
        }


        previous.Normalize();
        next.Normalize();


        Vector3 previousRight =
            Vector3.Cross(
                Vector3.up,
                previous
            ).normalized;


        Vector3 nextRight =
            Vector3.Cross(
                Vector3.up,
                next
            ).normalized;


        Vector3 miter =
            previousRight +
            nextRight;


        if (miter.sqrMagnitude <
            0.0001f)
        {
            return currentRight;
        }


        return miter.normalized;
    }


    private float GetMiterScale(
        Vector3[] points,
        int index,
        Vector3 miter)
    {
        if (index == 0 ||
            index == points.Length - 1)
        {
            return 1f;
        }


        Vector3 forward =
            GetPathForward(
                points,
                index
            );


        Vector3 miterNormal =
            miter.normalized;


        float denominator =
            Vector3.Dot(
                miterNormal,
                Vector3.Cross(
                    Vector3.up,
                    forward
                ).normalized
            );


        if (Mathf.Abs(denominator) <
            0.001f)
        {
            return miterLimit;
        }


        float scale =
            1f /
            Mathf.Abs(denominator);


        return Mathf.Min(
            scale,
            miterLimit
        );
    }


    // ============================================================
    // TAPER
    // ============================================================

    private float GetEndTaper(
        int index,
        int count)
    {
        if (count <= 1)
            return 1f;


        float taper =
            1f;


        if (startTaperSamples > 0 &&
            index < startTaperSamples)
        {
            float t =
                index /
                (float)startTaperSamples;


            taper =
                Mathf.Lerp(
                    endTaper,
                    1f,
                    t
                );
        }


        if (endTaperSamples > 0 &&
            index >=
            count - endTaperSamples)
        {
            float t =
                (count - 1 - index) /
                (float)endTaperSamples;


            float endValue =
                Mathf.Lerp(
                    endTaper,
                    1f,
                    t
                );


            taper =
                Mathf.Min(
                    taper,
                    endValue
                );
        }


        return Mathf.Clamp01(
            taper
        );
    }


    // ============================================================
    // TANGENTS
    // ============================================================

    private void RecalculateTangents(
        Mesh mesh)
    {
        Vector3[] vertices =
            mesh.vertices;

        Vector3[] normals =
            mesh.normals;

        Vector2[] uv =
            mesh.uv;

        int[] triangles =
            mesh.triangles;


        Vector4[] tangents =
            new Vector4[
                vertices.Length
            ];


        Vector3[] tan1 =
            new Vector3[
                vertices.Length
            ];


        Vector3[] tan2 =
            new Vector3[
                vertices.Length
            ];


        for (int i = 0;
             i < triangles.Length;
             i += 3)
        {
            int i1 =
                triangles[i];

            int i2 =
                triangles[i + 1];

            int i3 =
                triangles[i + 2];


            Vector3 v1 =
                vertices[i1];

            Vector3 v2 =
                vertices[i2];

            Vector3 v3 =
                vertices[i3];


            Vector2 w1 =
                uv[i1];

            Vector2 w2 =
                uv[i2];

            Vector2 w3 =
                uv[i3];


            float x1 =
                v2.x - v1.x;

            float x2 =
                v3.x - v1.x;

            float y1 =
                v2.y - v1.y;

            float y2 =
                v3.y - v1.y;

            float z1 =
                v2.z - v1.z;

            float z2 =
                v3.z - v1.z;


            float s1 =
                w2.x - w1.x;

            float s2 =
                w3.x - w1.x;

            float t1 =
                w2.y - w1.y;

            float t2 =
                w3.y - w1.y;


            float denominator =
                s1 * t2 -
                s2 * t1;


            if (Mathf.Abs(denominator) <
                0.000001f)
            {
                continue;
            }


            float r =
                1f /
                denominator;


            Vector3 sdir =
                new Vector3(
                    (t2 * x1 -
                     t1 * x2) * r,

                    (t2 * y1 -
                     t1 * y2) * r,

                    (t2 * z1 -
                     t1 * z2) * r
                );


            Vector3 tdir =
                new Vector3(
                    (s1 * x2 -
                     s2 * x1) * r,

                    (s1 * y2 -
                     s2 * y1) * r,

                    (s1 * z2 -
                     s2 * z1) * r
                );


            tan1[i1] += sdir;
            tan1[i2] += sdir;
            tan1[i3] += sdir;


            tan2[i1] += tdir;
            tan2[i2] += tdir;
            tan2[i3] += tdir;
        }


        for (int i = 0;
             i < vertices.Length;
             i++)
        {
            Vector3 n =
                normals[i];


            Vector3 t =
                tan1[i];


            Vector3 tangent =
                (
                    t -
                    n *
                    Vector3.Dot(
                        n,
                        t
                    )
                ).normalized;


            float handedness =
                Vector3.Dot(
                    Vector3.Cross(
                        n,
                        tangent
                    ),
                    tan2[i]
                ) < 0f
                ? -1f
                : 1f;


            tangents[i] =
                new Vector4(
                    tangent.x,
                    tangent.y,
                    tangent.z,
                    handedness
                );
        }


        mesh.tangents =
            tangents;
    }
}
using System.Collections.Generic;
using UnityEngine;

public class WorldRevealArea : MonoBehaviour
{
    // ============================================================
    // AREA
    // ============================================================

    [Header("Area")]

    [SerializeField]
    private int areaID = 1;


    // ============================================================
    // POINTS
    // ============================================================

    [Header("Boundary Points")]

    [Tooltip(
        "Original boundary control points. " +
        "Order does not matter."
    )]
    [SerializeField]
    private List<Transform> points =
        new List<Transform>();


    // ============================================================
    // JAGGED BORDER
    // ============================================================

    [Header("Jagged Border")]

    [Tooltip(
        "Approximate distance between generated jagged vertices."
    )]
    [SerializeField]
    private float vertexSpacing = 2f;

    [Tooltip(
        "Maximum sideways displacement of generated vertices."
    )]
    [SerializeField]
    private float jaggedness = 0.75f;

    [Tooltip(
        "Seed used to generate the same border every time."
    )]
    [SerializeField]
    private int randomSeed = 12345;


    // ============================================================
    // PROPERTIES
    // ============================================================

    public int AreaID =>
        areaID;

    public List<Transform> Points =>
        points;


    // ============================================================
    // SORT POINTS
    // ============================================================

    public List<Transform> GetSortedPoints()
    {
        List<Transform> validPoints =
            new List<Transform>();


        foreach (
            Transform point
            in points
        )
        {
            if (
                point != null
            )
            {
                validPoints.Add(
                    point
                );
            }
        }


        if (
            validPoints.Count <= 2
        )
        {
            return validPoints;
        }


        // --------------------------------------------------------
        // Calculate center.
        // --------------------------------------------------------

        Vector3 center =
            Vector3.zero;


        foreach (
            Transform point
            in validPoints
        )
        {
            center +=
                point.position;
        }


        center /=
            validPoints.Count;


        // --------------------------------------------------------
        // Start with point closest to center.
        // --------------------------------------------------------

        Transform current =
            validPoints[0];


        float bestDistance =
            Vector3.SqrMagnitude(
                current.position -
                center
            );


        for (
            int i = 1;
            i < validPoints.Count;
            i++
        )
        {
            float distance =
                Vector3.SqrMagnitude(
                    validPoints[i].position -
                    center
            );


            if (
                distance <
                bestDistance
            )
            {
                bestDistance =
                    distance;

                current =
                    validPoints[i];
            }
        }


        // --------------------------------------------------------
        // Connect nearest points.
        // --------------------------------------------------------

        List<Transform> sorted =
            new List<Transform>();


        List<Transform> remaining =
            new List<Transform>(
                validPoints
            );


        sorted.Add(
            current
        );


        remaining.Remove(
            current
        );


        while (
            remaining.Count > 0
        )
        {
            Transform closest =
                null;


            float closestDistance =
                float.MaxValue;


            foreach (
                Transform candidate
                in remaining
            )
            {
                float distance =
                    Vector3.SqrMagnitude(
                        candidate.position -
                        current.position
                    );


                if (
                    distance <
                    closestDistance
                )
                {
                    closestDistance =
                        distance;

                    closest =
                        candidate;
                }
            }


            if (
                closest == null
            )
            {
                break;
            }


            sorted.Add(
                closest
            );


            remaining.Remove(
                closest
            );


            current =
                closest;
        }


        return sorted;
    }


    // ============================================================
    // GENERATE JAGGED POINTS
    // ============================================================

    public List<Vector3> GetJaggedPoints()
    {
        List<Transform> sorted =
            GetSortedPoints();


        List<Vector3> jaggedPoints =
            new List<Vector3>();


        if (
            sorted.Count < 2
        )
        {
            return jaggedPoints;
        }


        // --------------------------------------------------------
        // No jagged generation.
        // --------------------------------------------------------

        if (
            vertexSpacing <= 0f ||
            jaggedness <= 0f
        )
        {
            foreach (
                Transform point
                in sorted
            )
            {
                jaggedPoints.Add(
                    point.position
                );
            }


            return jaggedPoints;
        }


        System.Random random =
            new System.Random(
                randomSeed
            );


        // ========================================================
        // GENERATE EVERY EDGE
        // ========================================================

        for (
            int i = 0;
            i < sorted.Count;
            i++
        )
        {
            Vector3 start =
                sorted[i].position;


            Vector3 end =
                sorted[
                    (i + 1) %
                    sorted.Count
                ].position;


            Vector3 direction =
                end - start;


            float length =
                direction.magnitude;


            if (
                length <= 0.001f
            )
            {
                continue;
            }


            direction /=
                length;


            // ----------------------------------------------------
            // Perpendicular direction on XZ plane.
            // ----------------------------------------------------

            Vector3 perpendicular =
                new Vector3(
                    -direction.z,
                    0f,
                    direction.x
                );


            // ----------------------------------------------------
            // Add original corner.
            // ----------------------------------------------------

            jaggedPoints.Add(
                start
            );


            // ----------------------------------------------------
            // Calculate subdivisions.
            // ----------------------------------------------------

            int subdivisions =
                Mathf.Max(
                    1,
                    Mathf.CeilToInt(
                        length /
                        vertexSpacing
                    )
                );


            // ----------------------------------------------------
            // Generate intermediate vertices.
            // ----------------------------------------------------

            for (
                int j = 1;
                j < subdivisions;
                j++
            )
            {
                float t =
                    (float)j /
                    subdivisions;


                Vector3 position =
                    Vector3.Lerp(
                        start,
                        end,
                        t
                    );


                float offset =
                    Mathf.Lerp(
                        -jaggedness,
                        jaggedness,
                        (float)random.NextDouble()
                    );


                position +=
                    perpendicular *
                    offset;


                jaggedPoints.Add(
                    position
                );
            }
        }


        return jaggedPoints;
    }


    // ============================================================
    // GIZMOS
    // ============================================================

    private void OnDrawGizmos()
    {
        List<Vector3> jagged =
            GetJaggedPoints();


        if (
            jagged.Count < 2
        )
        {
            return;
        }


        // --------------------------------------------------------
        // Jagged border.
        // --------------------------------------------------------

        Gizmos.color =
            Color.red;


        for (
            int i = 0;
            i < jagged.Count;
            i++
        )
        {
            Vector3 current =
                jagged[i];


            Vector3 next =
                jagged[
                    (i + 1) %
                    jagged.Count
                ];


            Gizmos.DrawLine(
                current,
                next
            );
        }


        // --------------------------------------------------------
        // Generated vertices.
        // --------------------------------------------------------

        Gizmos.color =
            Color.red;


        foreach (
            Vector3 point
            in jagged
        )
        {
            Gizmos.DrawWireSphere(
                point,
                0.12f
            );
        }


        // --------------------------------------------------------
        // Original control points.
        // --------------------------------------------------------

        Gizmos.color =
            Color.cyan;


        List<Transform> sorted =
            GetSortedPoints();


        foreach (
            Transform point
            in sorted
        )
        {
            if (
                point == null
            )
            {
                continue;
            }


            Gizmos.DrawWireSphere(
                point.position,
                0.25f
            );
        }
    }
}
#if UNITY_EDITOR

using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(WorldRevealManager))]
public class WorldRevealMeshGeneratorEditor : Editor
{
    private WorldRevealManager manager;


    // ============================================================
    // ENABLE
    // ============================================================

    private void OnEnable()
    {
        manager =
            target as WorldRevealManager;
    }


    // ============================================================
    // INSPECTOR
    // ============================================================

    public override void OnInspectorGUI()
    {
        if (
            manager == null
        )
        {
            EditorGUILayout.HelpBox(
                "WorldRevealManager target is missing.",
                MessageType.Error
            );

            return;
        }


        serializedObject.Update();


        // --------------------------------------------------------
        // NORMAL MANAGER PROPERTIES
        // --------------------------------------------------------

        DrawPropertiesExcluding(
            serializedObject,
            "m_Script"
        );


        EditorGUILayout.Space(15);


        // ========================================================
        // BAKE
        // ========================================================

        EditorGUILayout.LabelField(
            "World Reveal Mesh",
            EditorStyles.boldLabel
        );


        EditorGUILayout.HelpBox(
            "Boundary points are converted into baked geometry. " +
            "The generated jagged vertices are included in the mesh.",
            MessageType.Info
        );


        EditorGUILayout.Space(5);


        if (
            GUILayout.Button(
                "BAKE REVEAL MESH",
                GUILayout.Height(40)
            )
        )
        {
            BakeMesh();
        }


        EditorGUILayout.Space(15);


        // ========================================================
        // AREA INFORMATION
        // ========================================================

        EditorGUILayout.LabelField(
            "Configured Areas",
            EditorStyles.boldLabel
        );


        if (
            manager.Areas == null ||
            manager.Areas.Count == 0
        )
        {
            EditorGUILayout.HelpBox(
                "No WorldRevealArea components are assigned.",
                MessageType.Warning
            );
        }
        else
        {
            foreach (
                WorldRevealArea area
                in manager.Areas
            )
            {
                if (
                    area == null
                )
                {
                    continue;
                }


                EditorGUILayout.BeginHorizontal();


                EditorGUILayout.LabelField(
                    area.name
                );


                EditorGUILayout.LabelField(
                    "ID: " +
                    area.AreaID,
                    GUILayout.Width(70)
                );


                int pointCount =
                    area.Points != null
                        ? area.Points.Count
                        : 0;


                EditorGUILayout.LabelField(
                    pointCount +
                    " points",
                    GUILayout.Width(70)
                );


                EditorGUILayout.EndHorizontal();
            }
        }


        serializedObject.ApplyModifiedProperties();
    }


    // ============================================================
    // BAKE MESH
    // ============================================================

    private void BakeMesh()
    {
        if (
            manager == null
        )
        {
            return;
        }


        if (
            manager.Areas == null ||
            manager.Areas.Count == 0
        )
        {
            EditorUtility.DisplayDialog(
                "World Reveal",
                "There are no WorldRevealArea components assigned.",
                "OK"
            );

            return;
        }


        string assetPath =
            EditorUtility.SaveFilePanelInProject(
                "Save World Reveal Mesh",
                "WorldRevealMesh",
                "asset",
                "Choose where to save the baked reveal mesh."
            );


        if (
            string.IsNullOrEmpty(
                assetPath
            )
        )
        {
            return;
        }


        // ========================================================
        // CREATE ROOT ASSET
        // ========================================================

        WorldRevealMeshAsset asset =
            ScriptableObject.CreateInstance<
                WorldRevealMeshAsset
            >();


        bool createdAnyArea =
            false;


        // ========================================================
        // BAKE EACH AREA
        // ========================================================

        foreach (
            WorldRevealArea area
            in manager.Areas
        )
        {
            if (
                area == null
            )
            {
                continue;
            }


            // ----------------------------------------------------
            // GET GENERATED JAGGED POINTS
            // ----------------------------------------------------

            List<Vector3> points =
                area.GetJaggedPoints();


            if (
                points == null ||
                points.Count < 3
            )
            {
                Debug.LogWarning(
                    "World Reveal: " +
                    area.name +
                    " needs at least 3 generated points."
                );

                continue;
            }


            Debug.Log(
                "World Reveal: Baking " +
                area.name +
                " with " +
                points.Count +
                " generated boundary vertices."
            );


            Mesh mesh =
                CreateAreaMesh(
                    points,
                    manager.BorderWidth
                );


            if (
                mesh == null
            )
            {
                continue;
            }


            string meshPath =
                assetPath.Replace(
                    ".asset",
                    "_Area" +
                    area.AreaID +
                    ".asset"
                );


            // ----------------------------------------------------
            // Delete old mesh asset.
            // ----------------------------------------------------

            Mesh existingMesh =
                AssetDatabase.LoadAssetAtPath<Mesh>(
                    meshPath
                );


            if (
                existingMesh != null
            )
            {
                AssetDatabase.DeleteAsset(
                    meshPath
                );
            }


            // ----------------------------------------------------
            // Save mesh.
            // ----------------------------------------------------

            AssetDatabase.CreateAsset(
                mesh,
                meshPath
            );


            asset.Areas.Add(
                new WorldRevealMeshAsset.AreaData
                {
                    areaID = area.AreaID,
                    mesh = mesh
                }
            );


            createdAnyArea =
                true;
        }


        // ========================================================
        // NOTHING BAKED
        // ========================================================

        if (
            !createdAnyArea
        )
        {
            DestroyImmediate(
                asset
            );


            EditorUtility.DisplayDialog(
                "World Reveal",
                "No valid areas were baked.",
                "OK"
            );

            return;
        }


        // ========================================================
        // REPLACE ROOT ASSET
        // ========================================================

        WorldRevealMeshAsset existingAsset =
            AssetDatabase.LoadAssetAtPath<
                WorldRevealMeshAsset
            >(
                assetPath
            );


        if (
            existingAsset != null
        )
        {
            AssetDatabase.DeleteAsset(
                assetPath
            );
        }


        AssetDatabase.CreateAsset(
            asset,
            assetPath
        );


        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();


        // ========================================================
        // SELECT ASSET
        // ========================================================

        Selection.activeObject =
            asset;


        EditorGUIUtility.PingObject(
            asset
        );


        Debug.Log(
            "World Reveal: " +
            "Jagged reveal mesh baked successfully."
        );
    }


    // ============================================================
    // CREATE AREA MESH
    // ============================================================

    private Mesh CreateAreaMesh(
        List<Vector3> points,
        float borderWidth
    )
    {
        int count =
            points.Count;


        if (
            count < 3
        )
        {
            return null;
        }


        List<Vector3> vertices =
            new List<Vector3>();


        List<Color> colors =
            new List<Color>();


        List<int> triangles =
            new List<int>();


        // ========================================================
        // INNER RING
        // ========================================================

        for (
            int i = 0;
            i < count;
            i++
        )
        {
            Vector3 position =
                points[i];


            vertices.Add(
                position
            );


            colors.Add(
                new Color(
                    1f,
                    0f,
                    0f,
                    1f
                )
            );
        }


        // ========================================================
        // OUTER RING
        // ========================================================

        for (
            int i = 0;
            i < count;
            i++
        )
        {
            Vector3 current =
                points[i];


            Vector3 previous =
                points[
                    (i - 1 + count) %
                    count
                ];


            Vector3 next =
                points[
                    (i + 1) %
                    count
                ];


            Vector3 directionA =
                (
                    current -
                    previous
                ).normalized;


            Vector3 directionB =
                (
                    next -
                    current
                ).normalized;


            Vector3 normalA =
                new Vector3(
                    -directionA.z,
                    0f,
                    directionA.x
                );


            Vector3 normalB =
                new Vector3(
                    -directionB.z,
                    0f,
                    directionB.x
                );


            Vector3 normal =
                (
                    normalA +
                    normalB
                ).normalized;


            if (
                normal.sqrMagnitude <
                0.001f
            )
            {
                normal =
                    normalA;
            }


            Vector3 outer =
                current +
                normal *
                borderWidth;


            vertices.Add(
                outer
            );


            colors.Add(
                new Color(
                    0f,
                    0f,
                    0f,
                    0f
                )
            );
        }


        // ========================================================
        // BORDER
        // ========================================================

        for (
            int i = 0;
            i < count;
            i++
        )
        {
            int next =
                (i + 1) %
                count;


            int innerA =
                i;


            int innerB =
                next;


            int outerA =
                count +
                i;


            int outerB =
                count +
                next;


            // ----------------------------------------------------
            // Triangle 1
            // ----------------------------------------------------

            triangles.Add(
                innerA
            );

            triangles.Add(
                outerA
            );

            triangles.Add(
                outerB
            );


            // ----------------------------------------------------
            // Triangle 2
            // ----------------------------------------------------

            triangles.Add(
                innerA
            );

            triangles.Add(
                outerB
            );

            triangles.Add(
                innerB
            );
        }


        // ========================================================
        // INNER AREA
        // ========================================================
        //
        // Fan triangulation.
        //
        // This works for simple convex polygons.
        //
        // ========================================================

        for (
            int i = 1;
            i < count - 1;
            i++
        )
        {
            triangles.Add(
                0
            );

            triangles.Add(
                i
            );

            triangles.Add(
                i + 1
            );
        }


        // ========================================================
        // CREATE MESH
        // ========================================================

        Mesh mesh =
            new Mesh();


        mesh.name =
            "WorldReveal_Area";


        mesh.SetVertices(
            vertices
        );


        mesh.SetColors(
            colors
        );


        mesh.SetTriangles(
            triangles,
            0
        );


        mesh.RecalculateBounds();


        return mesh;
    }
}

#endif
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class GroundSurfaceGeometryControls
{
    public static void Draw(SerializedObject serialized, Action rebuild)
    {
        var points = serialized.FindProperty("boundary");
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Geometry (This Surface Only)", EditorStyles.boldLabel);
        var component = (Component)serialized.targetObject;
        var mesh = component.GetComponent<MeshFilter>().sharedMesh;
        long triangles = 0;
        if (mesh != null)
            for (int i = 0; i < mesh.subMeshCount; i++) triangles += mesh.GetIndexCount(i) / 3;
        EditorGUILayout.LabelField("Current Geometry", $"{points.arraySize} outline points / {(mesh != null ? mesh.vertexCount : 0)} mesh vertices / {triangles} triangles");
        var target = serialized.FindProperty("targetOutlineVertices");
        target.intValue = Mathf.Clamp(EditorGUILayout.IntField("Target Outline Vertices", target.intValue), 3, Mathf.Max(3, points.arraySize));
        serialized.ApplyModifiedProperties();
        EditorGUILayout.HelpBox("Reduce removes the least significant corners first and may change the outline. Undo restores it. Each surface keeps its own target and outline. Shift-click a Scene vertex, or select its number and press Delete in the Scene view, to remove it. Minimum: 3 points.", MessageType.Info);
        using (new EditorGUI.DisabledScope(points.arraySize <= target.intValue))
            if (GUILayout.Button("Reduce This Surface"))
            {
                Write(points, GroundSurfaceOutlineUtility.Reduce(Read(points), target.intValue));
                Apply(serialized, rebuild);
            }
    }

    public static bool Delete(SerializedObject serialized, int index, Action rebuild)
    {
        var points = serialized.FindProperty("boundary");
        if (!GroundSurfaceOutlineUtility.TryRemove(Read(points), index, out var reduced))
        {
            Debug.LogWarning("Cannot delete this vertex: a surface needs at least three points and an outline without crossing edges.", serialized.targetObject);
            return false;
        }
        Write(points, reduced);
        Apply(serialized, rebuild);
        return true;
    }

    private static List<Vector2> Read(SerializedProperty points)
    {
        var result = new List<Vector2>(points.arraySize);
        for (int i = 0; i < points.arraySize; i++) result.Add(points.GetArrayElementAtIndex(i).vector2Value);
        return result;
    }

    private static void Write(SerializedProperty points, List<Vector2> values)
    {
        points.arraySize = values.Count;
        for (int i = 0; i < values.Count; i++) points.GetArrayElementAtIndex(i).vector2Value = values[i];
    }

    private static void Apply(SerializedObject serialized, Action rebuild)
    {
        serialized.ApplyModifiedProperties();
        rebuild();
        SceneView.RepaintAll();
    }
}

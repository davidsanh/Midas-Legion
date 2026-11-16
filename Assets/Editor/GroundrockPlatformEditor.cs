using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(GroundrockPlatform))]
public sealed class GroundrockPlatformEditor : Editor
{
    private bool editBoundary = true;
    private int selectedPoint;

    private void OnEnable() => Undo.undoRedoPerformed += OnUndo;
    private void OnDisable() => Undo.undoRedoPerformed -= OnUndo;
    private void OnUndo()
    {
        if (target == null) return;
        ((GroundrockPlatform)target).Rebuild();
        Repaint();
        SceneView.RepaintAll();
    }

    public override void OnInspectorGUI()
    {
        var platform = (GroundrockPlatform)target;
        EditorGUILayout.HelpBox("Drag numbered points to reshape the flat top. Click + to add points. Rock bevels extend beyond this outline. Adjust Stylized Rock Borders for uneven bevels and facets; assign your seamless texture on the top material.", MessageType.Info);
        editBoundary = EditorGUILayout.Toggle("Edit Boundary in Scene", editBoundary);
        serializedObject.Update();
        DrawPropertiesExcluding(serializedObject, "m_Script");
        if (serializedObject.ApplyModifiedProperties() && platform.autoRebuild) platform.Rebuild();
        serializedObject.Update();
        var points = serializedObject.FindProperty("boundary");
        selectedPoint = Mathf.Clamp(selectedPoint, 0, Mathf.Max(0, points.arraySize - 1));
        selectedPoint = EditorGUILayout.IntSlider("Selected Point", selectedPoint, 0, Mathf.Max(0, points.arraySize - 1));
        using (new EditorGUILayout.HorizontalScope())
        {
            using (new EditorGUI.DisabledScope(points.arraySize < 2 || points.arraySize >= 512))
            {
                if (GUILayout.Button("Split Selected Edge")) InsertPoint(selectedPoint);
            }
            using (new EditorGUI.DisabledScope(points.arraySize <= 3))
            {
                if (GUILayout.Button("Delete Selected Vertex"))
                {
                    GroundSurfaceGeometryControls.Delete(serializedObject, selectedPoint, () => { platform.Rebuild(); });
                }
            }
        }
        GroundSurfaceGeometryControls.Draw(serializedObject, () => { platform.Rebuild(); });
        if (GUILayout.Button("Rebuild Platform")) platform.Rebuild();
        if (GUILayout.Button("Add Median Texture")) DirtSurfaceAssets.AddToPlatform(platform);
        if (GUILayout.Button("Add Top Texture")) GrassSurfaceAssets.AddToPlatform(platform);
        if (GUILayout.Button("Add Bottom Texture")) BottomSurfaceAssets.AddToPlatform(platform);
        using (new EditorGUI.DisabledScope(!platform.stylizedEdges))
        {
            if (GUILayout.Button("New Rock Variation"))
            {
                Undo.RecordObject(platform, "Change Rock Variation");
                platform.rockSeed = unchecked(platform.rockSeed + 7919);
                platform.Rebuild();
                EditorUtility.SetDirty(platform);
                PrefabUtility.RecordPrefabInstancePropertyModifications(platform);
            }
        }
        if (!string.IsNullOrEmpty(platform.ValidationMessage))
            EditorGUILayout.HelpBox(platform.ValidationMessage + " The invalid mesh and collider have been cleared.", MessageType.Error);
    }

    private void InsertPoint(int edge)
    {
        serializedObject.Update();
        var points = serializedObject.FindProperty("boundary");
        if (points.arraySize < 2 || points.arraySize >= 512) return;
        Vector2 a = points.GetArrayElementAtIndex(edge).vector2Value;
        Vector2 b = points.GetArrayElementAtIndex((edge + 1) % points.arraySize).vector2Value;
        points.InsertArrayElementAtIndex(edge + 1);
        points.GetArrayElementAtIndex(edge + 1).vector2Value = (a + b) * 0.5f;
        selectedPoint = edge + 1;
        ApplyBoundaryChanges();
    }

    private void ApplyBoundaryChanges()
    {
        serializedObject.ApplyModifiedProperties();
        ((GroundrockPlatform)target).Rebuild();
        SceneView.RepaintAll();
        Repaint();
    }

    private void OnSceneGUI()
    {
        var platform = (GroundrockPlatform)target;
        if (!editBoundary || platform.Boundary.Count < 2) return;
        serializedObject.Update();
        var points = serializedObject.FindProperty("boundary");
        Vector3 center = Vector3.zero;
        selectedPoint = Mathf.Clamp(selectedPoint, 0, points.arraySize - 1);
        if (Event.current.type == EventType.KeyDown && (Event.current.keyCode == KeyCode.Delete || Event.current.keyCode == KeyCode.Backspace))
        {
            GroundSurfaceGeometryControls.Delete(serializedObject, selectedPoint, () => { platform.Rebuild(); });
            Event.current.Use(); Repaint(); return;
        }
        float scale = Mathf.Max(0.0001f, platform.transform.lossyScale.magnitude / Mathf.Sqrt(3));
        using (new Handles.DrawingScope(platform.transform.localToWorldMatrix))
        {
            for (int i = 0; i < points.arraySize; i++)
            {
                Vector2 p = points.GetArrayElementAtIndex(i).vector2Value;
                Vector2 q = points.GetArrayElementAtIndex((i + 1) % points.arraySize).vector2Value;
                Vector3 a = new Vector3(p.x, platform.topHeight, p.y);
                Vector3 b = new Vector3(q.x, platform.topHeight, q.y);
                Vector3 bottom = new Vector3(p.x, platform.bottomHeight, p.y);
                center += a / points.arraySize;
                Handles.color = new Color(1f, 0.75f, 0.2f);
                Handles.DrawAAPolyLine(3, a, b);
                Handles.color = new Color(0.7f, 0.7f, 0.7f, 0.8f);
                Handles.DrawLine(a, bottom);
                Handles.DrawLine(bottom, new Vector3(q.x, platform.bottomHeight, q.y));
                Handles.Label(a + Vector3.up * 0.12f, i.ToString());
                if (Event.current.alt) continue;
                float size = HandleUtility.GetHandleSize(platform.transform.TransformPoint(a)) * 0.075f / scale;
                Handles.color = i == selectedPoint ? Color.white : new Color(1f, 0.75f, 0.2f);
                if (Event.current.shift)
                {
                    Handles.color = Color.red;
                    if (Handles.Button(a, Quaternion.identity, size, size, Handles.DotHandleCap))
                    {
                        selectedPoint = i;
                        GroundSurfaceGeometryControls.Delete(serializedObject, i, () => { platform.Rebuild(); });
                        Repaint(); return;
                    }
                    continue;
                }
                EditorGUI.BeginChangeCheck();
                Vector3 moved = Handles.Slider2D(a, Vector3.up, Vector3.right, Vector3.forward, size, Handles.DotHandleCap, 0f);
                if (EditorGUI.EndChangeCheck())
                {
                    selectedPoint = i;
                    points.GetArrayElementAtIndex(i).vector2Value = new Vector2(moved.x, moved.z);
                    ApplyBoundaryChanges();
                    return;
                }
                Vector3 midpoint = (a + b) * 0.5f;
                Handles.color = new Color(0.4f, 1f, 0.6f);
                if (points.arraySize < 512 && Handles.Button(midpoint, Quaternion.identity, size * 0.55f, size * 0.7f, Handles.SphereHandleCap))
                { InsertPoint(i); return; }
                Handles.Label(midpoint + Vector3.up * 0.08f, "+");
            }
            if (Event.current.alt) return;
            EditHeight(platform, center, true, scale);
            center.y = platform.bottomHeight;
            EditHeight(platform, center, false, scale);
        }
    }

    private void EditHeight(GroundrockPlatform platform, Vector3 position, bool top, float scale)
    {
        Handles.color = top ? Color.cyan : new Color(0.6f, 0.6f, 1f);
        Handles.Label(position + Vector3.right * 0.15f, top ? "Top Height" : "Wall Bottom");
        float size = HandleUtility.GetHandleSize(platform.transform.TransformPoint(position)) * 0.18f / scale;
        EditorGUI.BeginChangeCheck();
        Vector3 moved = Handles.Slider(position, top ? Vector3.up : Vector3.down, size, Handles.ArrowHandleCap, 0f);
        if (!EditorGUI.EndChangeCheck()) return;
        Undo.RecordObject(platform, top ? "Raise Platform" : "Change Platform Wall Depth");
        if (top) platform.topHeight = Mathf.Max(moved.y, platform.bottomHeight + 0.001f);
        else platform.bottomHeight = Mathf.Min(moved.y, platform.topHeight - 0.001f);
        platform.Rebuild();
        EditorUtility.SetDirty(platform);
        PrefabUtility.RecordPrefabInstancePropertyModifications(platform);
        Repaint();
    }
}

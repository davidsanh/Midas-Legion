using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(DirtSurface))]
public sealed class DirtSurfaceEditor : Editor
{
    private bool editOutline = true;
    private int selectedPoint;
    private void OnEnable() => Undo.undoRedoPerformed += OnUndo;
    private void OnDisable() => Undo.undoRedoPerformed -= OnUndo;
    private void OnUndo()
    {
        if (target == null) return;
        ((DirtSurface)target).Rebuild(); Repaint(); SceneView.RepaintAll();
    }
    public override void OnInspectorGUI()
    {
        var dirt = (DirtSurface)target;
        EditorGUILayout.HelpBox("Drag numbered Scene handles to reshape this surface. Click + to add points. Edit the texture, Opacity, Border Fade Width and Border Irregularity on its Surface Material. Border Seed varies the pattern per patch. This overlay has no walls or collider.",MessageType.Info);
        editOutline = EditorGUILayout.Toggle("Edit Outline in Scene",editOutline);
        serializedObject.Update();
        DrawPropertiesExcluding(serializedObject,"m_Script","dirtMaterial","borderWidth","innerOverlap");
        if (dirt.isBottomSurface)
        {
            EditorGUILayout.PropertyField(serializedObject.FindProperty("borderWidth"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("innerOverlap"));
            EditorGUILayout.HelpBox("Bottom Texture follows the platform's bottom border. Border Width extends it outward. Drag the cyan Bottom Height arrow in the Scene view to fit the terrain; negative offsets are allowed.", MessageType.Info);
        }
        string layerName = dirt.isBottomSurface ? "Bottom Texture" : dirt.dirtMaterial != null && dirt.dirtMaterial.renderQueue >= 3010
            ? "Top Texture" : "Median Texture";
        EditorGUILayout.PropertyField(serializedObject.FindProperty("dirtMaterial"), new GUIContent(layerName));
        if (serializedObject.ApplyModifiedProperties() && dirt.autoRebuild) dirt.Rebuild();
        serializedObject.Update();
        var points = serializedObject.FindProperty("boundary");
        selectedPoint = Mathf.Clamp(selectedPoint,0,Mathf.Max(0,points.arraySize-1));
        selectedPoint = EditorGUILayout.IntSlider("Selected Point",selectedPoint,0,Mathf.Max(0,points.arraySize-1));
        using (new EditorGUILayout.HorizontalScope())
        {
            using (new EditorGUI.DisabledScope(points.arraySize<2 || points.arraySize>=512))
                if (GUILayout.Button("Split Selected Edge")) InsertPoint(selectedPoint);
            using (new EditorGUI.DisabledScope(points.arraySize<=3))
                if (GUILayout.Button("Delete Selected Vertex")) GroundSurfaceGeometryControls.Delete(serializedObject, selectedPoint, () => { dirt.Rebuild(); });
        }
        GroundSurfaceGeometryControls.Draw(serializedObject, () => { dirt.Rebuild(); });
        using (new EditorGUI.DisabledScope(dirt.platform==null))
            if (GUILayout.Button("Copy Base Texture Outline"))
            {
                Undo.RecordObject(dirt,"Copy Rock Outline"); dirt.CopyPlatformOutline();
                EditorUtility.SetDirty(dirt); PrefabUtility.RecordPrefabInstancePropertyModifications(dirt);
            }
        if (GUILayout.Button("Rebuild Surface")) dirt.Rebuild();
        if (!string.IsNullOrEmpty(dirt.ValidationMessage)) EditorGUILayout.HelpBox(dirt.ValidationMessage,MessageType.Error);
    }
    private void InsertPoint(int edge)
    {
        serializedObject.Update();
        var points = serializedObject.FindProperty("boundary");
        if (points.arraySize<2 || points.arraySize>=512) return;
        Vector2 a=points.GetArrayElementAtIndex(edge).vector2Value, b=points.GetArrayElementAtIndex((edge+1)%points.arraySize).vector2Value;
        points.InsertArrayElementAtIndex(edge+1);
        points.GetArrayElementAtIndex(edge+1).vector2Value=(a+b)*0.5f;
        selectedPoint=edge+1; ApplyChanges();
    }
    private void ApplyChanges()
    {
        serializedObject.ApplyModifiedProperties(); ((DirtSurface)target).Rebuild(); Repaint(); SceneView.RepaintAll();
    }
    private void OnSceneGUI()
    {
        var dirt=(DirtSurface)target;
        if (!editOutline || dirt.Boundary.Count<2) return;
        serializedObject.Update();
        var points=serializedObject.FindProperty("boundary");
        selectedPoint = Mathf.Clamp(selectedPoint, 0, points.arraySize - 1);
        if (Event.current.type == EventType.KeyDown && (Event.current.keyCode == KeyCode.Delete || Event.current.keyCode == KeyCode.Backspace))
        {
            GroundSurfaceGeometryControls.Delete(serializedObject, selectedPoint, () => { dirt.Rebuild(); });
            Event.current.Use(); Repaint(); return;
        }
        float scale=Mathf.Max(0.0001f,dirt.transform.lossyScale.magnitude/Mathf.Sqrt(3));
        using (new Handles.DrawingScope(dirt.transform.localToWorldMatrix))
        {
            if (dirt.isBottomSurface && !Event.current.alt)
            {
                Vector3 center = Vector3.zero;
                foreach (Vector2 p in dirt.Boundary) center += new Vector3(p.x, dirt.LocalHeight, p.y) / dirt.Boundary.Count;
                Handles.color = Color.cyan;
                Handles.Label(center + Vector3.right * 0.15f, "Bottom Height");
                float handleSize = HandleUtility.GetHandleSize(dirt.transform.TransformPoint(center)) * 0.25f / scale;
                EditorGUI.BeginChangeCheck();
                Vector3 moved = Handles.Slider(center, Vector3.up, handleSize, Handles.ArrowHandleCap, 0f);
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(dirt, "Move Bottom Texture Height");
                    if (dirt.platform != null && dirt.followPlatformHeight)
                    {
                        Vector3 delta = dirt.transform.TransformVector(Vector3.up * (moved.y - center.y));
                        dirt.heightOffset += Vector3.Dot(delta, dirt.platform.transform.up);
                    }
                    else dirt.surfaceHeight += moved.y - center.y;
                    dirt.Rebuild();
                    EditorUtility.SetDirty(dirt);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(dirt);
                    Repaint(); return;
                }
            }
            for (int i=0;i<points.arraySize;i++)
            {
                Vector2 p=points.GetArrayElementAtIndex(i).vector2Value, q=points.GetArrayElementAtIndex((i+1)%points.arraySize).vector2Value;
                Vector3 a=new Vector3(p.x,dirt.LocalHeight,p.y), b=new Vector3(q.x,dirt.LocalHeight,q.y);
                Handles.color=new Color(0.6f,1f,0.35f); Handles.DrawAAPolyLine(3,a,b); Handles.Label(a+Vector3.up*0.08f,i.ToString());
                if (Event.current.alt) continue;
                float size=HandleUtility.GetHandleSize(dirt.transform.TransformPoint(a))*0.075f/scale;
                Handles.color=i==selectedPoint ? Color.white : new Color(0.6f,1f,0.35f);
                if (Event.current.shift)
                {
                    Handles.color = Color.red;
                    if (Handles.Button(a, Quaternion.identity, size, size, Handles.DotHandleCap))
                    {
                        selectedPoint = i;
                        GroundSurfaceGeometryControls.Delete(serializedObject, i, () => { dirt.Rebuild(); });
                        Repaint(); return;
                    }
                    continue;
                }
                EditorGUI.BeginChangeCheck();
                Vector3 moved=Handles.Slider2D(a,Vector3.up,Vector3.right,Vector3.forward,size,Handles.DotHandleCap,0f);
                if (EditorGUI.EndChangeCheck())
                {
                    selectedPoint=i; points.GetArrayElementAtIndex(i).vector2Value=new Vector2(moved.x,moved.z); ApplyChanges(); return;
                }
                Vector3 middle=(a+b)*0.5f;
                if (points.arraySize<512 && Handles.Button(middle,Quaternion.identity,size*0.55f,size*0.7f,Handles.SphereHandleCap))
                { InsertPoint(i); return; }
                Handles.Label(middle+Vector3.up*0.08f,"+");
            }
        }
    }
}

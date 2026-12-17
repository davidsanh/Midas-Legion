using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(ChapterBorder))]
public sealed class ChapterBorderEditor : Editor
{
    private ChapterBorder Border => (ChapterBorder)target;
    private Mesh preview;
    private Vector3 origin;
    private float radius = 1f;
    private int count = 12;
    private bool edit = true;
    private bool snap;
    private float snapDistance = 0.1f;
    private ChapterBorder[] neighbors;

    private void OnEnable() => Undo.undoRedoPerformed += Refresh;
    private bool hidTransform;
    private void OnDisable()
    {
        Undo.undoRedoPerformed -= Refresh;
        RestoreTransformTool();
    }

    private void RestoreTransformTool()
    {
        if (hidTransform) Tools.hidden = false;
        hidTransform = false;
    }

    private void Refresh()
    {
        if (!Border) return;
        origin = Border.transform.position;
        preview = Border.Rebuild();
        SceneView.RepaintAll();
        Repaint();
    }

    public override void OnInspectorGUI()
    {
        if (Border.chapterNumber >= 0)
        {
            EditorGUILayout.HelpBox("Locked hides the chapter. Unlocked shows it without interaction. Incomplete and Completed allow interaction. Only Completed and Default keep saved victories.", MessageType.Info);
            ChapterPaint.DrawTestButtons(Border, Application.isPlaying ? FindFirstObjectByType<ChapterPaint>() : null);
        }
        if (DrawDefaultInspector()) Refresh();
        EditorGUILayout.Space();
        bool enabled = EditorGUILayout.Toggle("Edit in Scene", edit);
        if (enabled != edit)
        {
            edit = enabled;
            SceneView.RepaintAll();
        }
        EditorGUI.BeginChangeCheck();
        snap = EditorGUILayout.Toggle("Snap to other chapters", snap);
        if (snap)
        {
            snapDistance = Mathf.Max(0f, EditorGUILayout.FloatField("Snap distance (world)", snapDistance));
            EditorGUILayout.HelpBox("Drag a disc near a cyan point to copy its X/Z position. The two outlines remain independent.", MessageType.Info);
        }
        if (EditorGUI.EndChangeCheck())
        {
            neighbors = null;
            SceneView.RepaintAll();
        }
        count = EditorGUILayout.IntSlider("Circle points", count, 3, 64);
        radius = Mathf.Max(0.01f, EditorGUILayout.FloatField("Circle radius", radius));
        if (GUILayout.Button("Replace outline with circle"))
        {
            Undo.RecordObject(Border, "Create chapter circle");
            Border.Circle(count, radius);
            Save();
        }
        if (GUILayout.Button("Reproject onto map")) Refresh();
        using (new EditorGUI.DisabledScope(!Application.isPlaying))
        {
            if (GUILayout.Button("Preview Gold Reveal (Play Mode)"))
            {
                var paint = FindFirstObjectByType<ChapterPaint>();
                if (paint) paint.Preview(Border);
            }
        }
        EditorGUILayout.HelpBox("Drag discs in X/Z. Click a midpoint to insert a point. Hold Shift and click a disc to remove it.", MessageType.Info);
        if (!Border.mapPlane || !Border.material)
            EditorGUILayout.HelpBox("Assign World Map Plane and a border material.", MessageType.Warning);
    }

    private void Save()
    {
        EditorUtility.SetDirty(Border);
        PrefabUtility.RecordPrefabInstancePropertyModifications(Border);
        Refresh();
    }

    private System.Collections.Generic.IEnumerable<Vector2> SnapTargets()
    {
        foreach (var other in neighbors)
        {
            if (!other || other == Border || other.mapPlane != Border.mapPlane ||
                other.gameObject.scene != Border.gameObject.scene) continue;
            var delta = other.transform.position - origin;
            foreach (var point in other.points)
                yield return new Vector2(delta.x, delta.z) + point;
        }
    }

    private Vector2 SnapClosest(Vector2 position, int index)
    {
        var closest = position;
        float best = snapDistance * snapDistance;
        var points = Border.points;
        foreach (var candidate in SnapTargets())
        {
            float distance = (candidate - position).sqrMagnitude;
            if (distance > best || candidate == points[(index + 1) % points.Count] ||
                candidate == points[(index + points.Count - 1) % points.Count]) continue;
            best = distance;
            closest = candidate;
        }
        return closest;
    }

    private void OnSceneGUI()
    {
        var points = Border.points;
        if (!edit || Application.isPlaying || !Border.mapPlane || points.Count < 3)
        {
            RestoreTransformTool();
            return;
        }
        if (!Tools.hidden)
        {
            Tools.hidden = true;
            hidTransform = true;
        }
        if (!preview || origin != Border.transform.position) Refresh();
        if (Event.current.type == EventType.Repaint && preview && Border.material && Border.material.SetPass(0))
            Graphics.DrawMeshNow(preview, Matrix4x4.identity);

        bool remove = Event.current.shift;
        if (snap && !remove)
        {
            if (neighbors == null || Event.current.type == EventType.MouseDown)
                neighbors = FindObjectsByType<ChapterBorder>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (Event.current.type == EventType.Repaint)
            {
                using var cyan = new Handles.DrawingScope(Color.cyan);
                foreach (var point in SnapTargets())
                {
                    var p = origin + new Vector3(point.x, 0, point.y);
                    Handles.DrawWireDisc(p, Vector3.up, HandleUtility.GetHandleSize(p) * 0.09f);
                }
            }
        }
        using var scope = new Handles.DrawingScope(remove ? Color.red : new Color(1f, 0.75f, 0.2f));
        for (int i = 0; i < points.Count; i++)
        {
            var p = origin + new Vector3(points[i].x, 0, points[i].y);
            float size = HandleUtility.GetHandleSize(p) * 0.075f;
            if (remove)
            {
                if (points.Count > 3 && Handles.Button(p, Quaternion.identity, size, size, Handles.DotHandleCap))
                {
                    Undo.RecordObject(Border, "Remove border point");
                    points.RemoveAt(i);
                    Save();
                    return;
                }
                continue;
            }
            EditorGUI.BeginChangeCheck();
            int id = GUIUtility.GetControlID(FocusType.Passive);
            Vector3 moved = Handles.Slider2D(id, p, Vector3.up, Vector3.right, Vector3.forward,
                size, Handles.DotHandleCap, Vector2.zero) - origin;
            if (EditorGUI.EndChangeCheck() && GUIUtility.hotControl == id)
            {
                Undo.RecordObject(Border, "Move border point");
                var position = new Vector2(moved.x, moved.z);
                points[i] = snap ? SnapClosest(position, i) : position;
                Save();
            }
            var mid = (points[i] + points[(i+1)%points.Count]) * 0.5f;
            if (Handles.Button(origin + new Vector3(mid.x, 0, mid.y), SceneView.currentDrawingSceneView.camera.transform.rotation,
                size*0.5f, size*0.6f, Handles.RectangleHandleCap))
            {
                Undo.RecordObject(Border, "Insert border point");
                points.Insert(i+1, mid);
                Save();
                return;
            }
        }
    }
}

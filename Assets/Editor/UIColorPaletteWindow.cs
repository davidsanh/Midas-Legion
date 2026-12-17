using UnityEditor;
using UnityEngine;

public sealed class UIColorPaletteWindow : EditorWindow
{
    [SerializeField] private UIColorPalette palette;
    [SerializeField] private UIColorPalette.Category category;
    private Editor inspector;
    private Vector2 scroll;

    public static void Open(UIColorPalette palette, UIColorPalette.Category category)
    {
        var window = GetWindow<UIColorPaletteWindow>(true, "UI Color Palette", true);
        window.minSize = new Vector2(340, 320);
        window.palette = palette;
        window.category = category;
        window.scroll = Vector2.zero;
        window.PrepareInspector();
        window.Repaint();
    }

    private void PrepareInspector()
    {
        Editor.CreateCachedEditor(palette, typeof(UIColorPaletteEditor), ref inspector);
        var data = inspector.serializedObject;
        data.Update();
        // Set the initial foldouts only once so manual changes survive repaints.
        var field = data.GetIterator();
        bool enterChildren = true;
        while (field.NextVisible(enterChildren))
        {
            enterChildren = false;
            if (field.isArray && field.propertyType != SerializedPropertyType.String)
                field.isExpanded = string.Equals(field.name, category.ToString(),
                    System.StringComparison.OrdinalIgnoreCase);
        }
    }

    private void OnGUI()
    {
        if (!palette)
        {
            EditorGUILayout.HelpBox("The palette is no longer available.", MessageType.Info);
            return;
        }

        if (!inspector) PrepareInspector();
        using var view = new EditorGUILayout.ScrollViewScope(scroll);
        scroll = view.scrollPosition;
        EditorGUILayout.LabelField(palette.name, EditorStyles.boldLabel);
        inspector.OnInspectorGUI();
    }

    private void OnDisable()
    {
        if (inspector) DestroyImmediate(inspector);
    }
}

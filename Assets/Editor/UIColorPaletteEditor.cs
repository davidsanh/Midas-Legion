using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Category = UIColorPalette.Category;

internal static class UIColorSelection
{
    private static readonly string[] Types = new[] { "None" }
        .Concat(System.Enum.GetNames(typeof(Category)).Select(ObjectNames.NicifyVariableName)).ToArray();

    private static UIColorPalette defaultPalette;

    public static void Draw(Object[] targets)
    {
        var first = ((Graphic)targets[0]).GetComponent<UIPaletteColor>();
        var palette = first ? first.Palette : null;
        int type = palette ? (int)first.Category + 1 : 0;
        int index = palette ? first.Index : -1;
        bool mixed = false;
        for (int i = 1; i < targets.Length; i++)
        {
            var other = ((Graphic)targets[i]).GetComponent<UIPaletteColor>();
            if ((other ? other.Palette : null) != palette || (palette && other.Category != first.Category))
                mixed = true;
            if (!other || other.Index != index) index = -1;
        }

        using var box = new EditorGUILayout.VerticalScope(EditorStyles.helpBox);
        EditorGUI.showMixedValue = mixed;
        EditorGUI.BeginChangeCheck();
        int choice = EditorGUILayout.Popup("Color Type", type, Types);
        bool changed = EditorGUI.EndChangeCheck();
        EditorGUI.showMixedValue = false;
        if (changed && choice == 0)
        {
            Set(targets, null, default, 0);
            return;
        }
        if (choice == 0 || (mixed && !changed)) return;

        if (!palette)
        {
            if (!defaultPalette)
                defaultPalette = AssetDatabase.LoadAssetAtPath<UIColorPalette>(
                    AssetDatabase.GUIDToAssetPath("936ab995c03c482fb34b7a33f26be071"));
            palette = defaultPalette;
        }
        if (!palette)
        {
            EditorGUILayout.HelpBox("Missing default UIColorPalette asset.", MessageType.Error);
            return;
        }

        var category = (Category)(choice - 1);
        if (changed)
        {
            index = 0;
            Set(targets, palette, category, index);
        }

        int count = palette.Count(category);
        if (count == 0 || index >= count)
            EditorGUILayout.HelpBox("Missing swatch. Select a color or add one to the palette.", MessageType.Warning);

        int columns = Mathf.Max(1, (int)(EditorGUIUtility.currentViewWidth - 70) / 48);
        for (int row = 0; row < count; row += columns)
        {
            using var line = new EditorGUILayout.HorizontalScope();
            for (int i = row; i < Mathf.Min(row + columns, count); i++)
            {
                palette.TryGetColor(category, i, out var color);
                Rect rect = GUILayoutUtility.GetRect(44, 32, GUILayout.Width(44));
                if (GUI.Button(rect, new GUIContent("", $"[{i}] #{ColorUtility.ToHtmlStringRGBA(color)}")))
                    Set(targets, palette, category, i);
                if (Event.current.type != EventType.Repaint) continue;
                if (i == index)
                    EditorGUI.DrawRect(new Rect(rect.x, rect.yMax - 4, rect.width, 4), new Color(.25f, .65f, 1f));
                EditorGUI.DrawRect(new Rect(rect.x + 4, rect.y + 4, 36, 21), color);
            }
        }
        if (GUILayout.Button("Edit Color Palette", EditorStyles.miniButton))
            UIColorPaletteWindow.Open(palette, category);
    }

    private static void Set(Object[] targets, UIColorPalette palette, Category category, int index)
    {
        foreach (Graphic graphic in targets)
        {
            var link = graphic.GetComponent<UIPaletteColor>();
            if (!link && !palette) continue;
            if (!palette && !PrefabUtility.IsPartOfPrefabAsset(link) &&
                (!PrefabUtility.IsPartOfPrefabInstance(link) || PrefabUtility.IsAddedComponentOverride(link)))
            {
                Undo.DestroyObjectImmediate(link);
                continue;
            }
            if (!link) link = Undo.AddComponent<UIPaletteColor>(graphic.gameObject);
            Undo.RecordObjects(new Object[] { link, graphic }, "Assign UI color");
            link.Assign(palette, category, index);
            PrefabUtility.RecordPrefabInstancePropertyModifications(link);
            PrefabUtility.RecordPrefabInstancePropertyModifications(graphic);
        }
    }
}

[CustomEditor(typeof(Image)), CanEditMultipleObjects]
public class PaletteImageEditor : UnityEditor.UI.ImageEditor
{
    public override void OnInspectorGUI() { UIColorSelection.Draw(targets); base.OnInspectorGUI(); }
}

[CustomEditor(typeof(RawImage)), CanEditMultipleObjects]
public class PaletteRawImageEditor : UnityEditor.UI.RawImageEditor
{
    public override void OnInspectorGUI() { UIColorSelection.Draw(targets); base.OnInspectorGUI(); }
}

[CustomEditor(typeof(Text)), CanEditMultipleObjects]
public class PaletteTextEditor : UnityEditor.UI.TextEditor
{
    public override void OnInspectorGUI() { UIColorSelection.Draw(targets); base.OnInspectorGUI(); }
}

[CustomEditor(typeof(TextMeshProUGUI)), CanEditMultipleObjects]
public class PaletteTMPInspector : TMPro.EditorUtilities.TMP_EditorPanelUI
{
    public override void OnInspectorGUI() { UIColorSelection.Draw(targets); base.OnInspectorGUI(); }
}

[CustomEditor(typeof(UIColorPalette))]
public class UIColorPaletteEditor : Editor
{
    private bool expanded;

    public override void OnInspectorGUI()
    {
        if (DrawDefaultInspector()) EditorApplication.QueuePlayerLoopUpdate();
        expanded = EditorGUILayout.Foldout(expanded, "Linked UI in loaded scenes", true);
        if (!expanded) return;

        var links = Object.FindObjectsByType<UIPaletteColor>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Where(link => link.Palette == target).OrderBy(link => link.Category).ThenBy(link => link.Index);
        bool found = false;
        foreach (var link in links)
        {
            found = true;
            using var row = new EditorGUILayout.HorizontalScope();
            EditorGUILayout.LabelField($"{ObjectNames.NicifyVariableName(link.Category.ToString())} [{link.Index}]",
                GUILayout.Width(EditorGUIUtility.labelWidth));
            if (GUILayout.Button(link.name, EditorStyles.linkLabel))
                EditorGUIUtility.PingObject(link.gameObject);
        }
        if (!found) EditorGUILayout.LabelField("No linked objects in loaded scenes.");
    }
}

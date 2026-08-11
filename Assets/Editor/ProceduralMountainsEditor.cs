using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(ProceduralMountains))]
public class ProceduralMountainsEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        EditorGUILayout.Space(10);

        ProceduralMountains mountains =
            (ProceduralMountains)target;

        if (GUILayout.Button(
                "Generate Mountains",
                GUILayout.Height(35)))
        {
            mountains.GenerateUnderside();

            EditorUtility.SetDirty(mountains);
        }
    }
}
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public sealed class WaterfallSetup : EditorWindow
{
    private const string FoamMaterialPath = "Assets/Materials/Environment/Waterfall Particles.mat";

    private GameObject waterfall;

    [MenuItem("Tools/Midas Legion/Set Up Waterfall")]
    private static void Open()
    {
        var window = GetWindow<WaterfallSetup>("Waterfall Setup");
        window.waterfall = Selection.activeGameObject;
    }

    private void OnGUI()
    {
        waterfall = (GameObject)EditorGUILayout.ObjectField("Waterfall", waterfall, typeof(GameObject), true);
        bool canApply = waterfall != null && waterfall.scene.IsValid() &&
                        !EditorApplication.isPlayingOrWillChangePlaymode;
        using (new EditorGUI.DisabledScope(!canApply))
        {
            if (GUILayout.Button("Apply Waterfall"))
                Apply();
        }
    }

    private void Apply()
    {
        Material foam = AssetDatabase.LoadAssetAtPath<Material>(FoamMaterialPath);
        Material surface = Resources.Load<Material>("Stylized Waterfall");
        if (foam == null || surface == null)
        {
            Debug.LogError("The waterfall surface or foam material is missing.");
            return;
        }

        if (!waterfall.TryGetComponent(out WaterfallFlow flow))
            flow = Undo.AddComponent<WaterfallFlow>(waterfall);

        var settings = new SerializedObject(flow);
        settings.FindProperty("particleMaterial").objectReferenceValue = foam;
        settings.FindProperty("surfaceMaterial").objectReferenceValue = surface;
        settings.ApplyModifiedProperties();

        Transform spray = waterfall.transform.Find("Waterfall Spray");
        if (spray != null && spray.TryGetComponent(out ParticleSystemRenderer sprayRenderer))
        {
            Undo.RecordObject(sprayRenderer, "Set Waterfall Spray Material");
            sprayRenderer.sharedMaterial = foam;
            PrefabUtility.RecordPrefabInstancePropertyModifications(sprayRenderer);
        }

        EditorSceneManager.MarkSceneDirty(waterfall.scene);
        Selection.activeGameObject = waterfall;
        EditorGUIUtility.PingObject(flow);
    }
}

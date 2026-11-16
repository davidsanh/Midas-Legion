using UnityEditor;
using UnityEngine;

public static class BottomSurfaceAssets
{
    private const string MaterialPath = "Assets/Materials/Environment/BottomTexture.mat";
    private const string PrefabPath = "Assets/Prefabs/Environment/BottomTexture.prefab";

    [MenuItem("GameObject/3D Object/Bottom Texture", false, 13)]
    private static void CreateInScene(MenuCommand command)
    {
        var parent = command.context as GameObject;
        if (parent == null) parent = Selection.activeGameObject;
        var platform = parent != null ? parent.GetComponentInParent<GroundrockPlatform>() : null;
        if (platform != null) { AddToPlatform(platform); return; }
        BuildAssets();
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath));
        GameObjectUtility.SetParentAndAlign(instance, parent);
        instance.GetComponent<DirtSurface>().Rebuild();
        Undo.RegisterCreatedObjectUndo(instance, "Create Bottom Texture");
        Selection.activeGameObject = instance;
    }

    public static void AddToPlatform(GroundrockPlatform platform)
    {
        BuildAssets();
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(
            AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath), platform.gameObject.scene);
        var surface = instance.GetComponent<DirtSurface>();
        surface.innerOverlap = Mathf.Max(surface.innerOverlap, platform.bottomInset * 2f + 0.2f);
        surface.AttachToPlatform(platform);
        PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
        PrefabUtility.RecordPrefabInstancePropertyModifications(surface);
        Undo.RegisterCreatedObjectUndo(instance, "Add Bottom Texture");
        Selection.activeGameObject = instance;
    }

    [MenuItem("Tools/Midas Legion/Create Bottom Texture Assets")]
    public static void BuildAssets()
    {
        DirtSurfaceAssets.BuildAssets();
        var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (material == null)
        {
            material = new Material(AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/Materials/Environment/MedianTexture.mat")) { name = "Bottom Texture" };
            material.renderQueue = 2990;
            material.SetFloat("_FadeWidth", 0.4f);
            AssetDatabase.CreateAsset(material, MaterialPath);
        }
        if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null) return;
        var instance = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Prefabs/Environment/MedianTexture.prefab"));
        try
        {
            instance.name = "Bottom Texture";
            var surface = instance.GetComponent<DirtSurface>();
            surface.isBottomSurface = true;
            surface.dirtMaterial = material;
            surface.heightOffset = 0.015f;
            surface.surfaceHeight = 0.015f;
            surface.borderWidth = 0.8f;
            surface.innerOverlap = 0.3f;
            surface.Rebuild();
            instance.GetComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(
                "Assets/Prefabs/Environment/DirtSurfaceMesh.asset");
            PrefabUtility.SaveAsPrefabAsset(instance, PrefabPath);
            AssetDatabase.SaveAssets();
        }
        finally { Object.DestroyImmediate(instance); }
    }
}

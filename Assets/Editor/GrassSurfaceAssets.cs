using UnityEditor;
using UnityEngine;

public static class GrassSurfaceAssets
{
    private const string MaterialPath = "Assets/Materials/Environment/TopTexture.mat";
    private const string PrefabPath = "Assets/Prefabs/Environment/TopTexture.prefab";

    [MenuItem("GameObject/3D Object/Top Texture", false, 12)]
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
        Undo.RegisterCreatedObjectUndo(instance, "Create Top Texture");
        Selection.activeGameObject = instance;
    }

    public static void AddToPlatform(GroundrockPlatform platform)
    {
        BuildAssets();
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(
            AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath), platform.gameObject.scene);
        var surface = instance.GetComponent<DirtSurface>();
        surface.AttachToPlatform(platform);
        PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
        PrefabUtility.RecordPrefabInstancePropertyModifications(surface);
        Undo.RegisterCreatedObjectUndo(instance, "Add Top Texture");
        Selection.activeGameObject = instance;
    }

    [MenuItem("Tools/Midas Legion/Create Top Texture Assets")]
    public static void BuildAssets()
    {
        DirtSurfaceAssets.BuildAssets();
        var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (material == null)
        {
            material = new Material(AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/Materials/Environment/MedianTexture.mat")) { name = "Top Texture" };
            // Dirt is at 3000. A separate queue guarantees grass composites over dirt.
            material.renderQueue = 3010;
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(
                "Assets/Materials/Environment/T_Grass_Albedo.png"));
            material.SetTextureScale("_BaseMap", Vector2.one);
            material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(
                "Assets/Materials/Environment/T_Grass_Normal.png"));
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_FadeWidth", 0.5f);
            material.SetFloat("_EdgeNoiseStrength", 1f);
            AssetDatabase.CreateAsset(material, MaterialPath);
        }
        if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null) return;
        var instance = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Prefabs/Environment/MedianTexture.prefab"));
        try
        {
            instance.name = "Top Texture";
            var surface = instance.GetComponent<DirtSurface>();
            surface.dirtMaterial = material;
            surface.heightOffset = 0.03f;
            surface.surfaceHeight = 0.63f;
            surface.borderSeed = 1;
            surface.Rebuild();
            // Persist the fallback mesh; the component regenerates its own distance field on enable.
            instance.GetComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(
                "Assets/Prefabs/Environment/DirtSurfaceMesh.asset");
            PrefabUtility.SaveAsPrefabAsset(instance, PrefabPath);
            AssetDatabase.SaveAssets();
        }
        finally { Object.DestroyImmediate(instance); }
    }
}

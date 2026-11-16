using System.IO;
using UnityEditor;
using UnityEngine;

public static class GroundrockPlatformAssets
{
    private const string Folder = "Assets/Prefabs/Environment";
    private const string MaterialFolder = "Assets/Materials/Environment";

    [MenuItem("GameObject/3D Object/Groundrock Platform", false, 10)]
    private static void CreateInScene(MenuCommand command)
    {
        BuildAssets();
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/GroundrockPlatform.prefab");
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        Undo.RegisterCreatedObjectUndo(instance, "Create Groundrock Platform");
        GameObjectUtility.SetParentAndAlign(instance, command.context as GameObject);
        Selection.activeGameObject = instance;
    }

    [MenuItem("Tools/Midas Legion/Create Groundrock Platform Assets")]
    public static void BuildAssets()
    {
        EnsureFolder(Folder);
        EnsureFolder(MaterialFolder);
        Material top = GetMaterial("BaseTexture", new Color(0.68f, 0.43f, 0.21f));
        Material side = GetMaterial("GroundrockSides", new Color(0.45f, 0.27f, 0.13f));
        string prefabPath = Folder + "/GroundrockPlatform.prefab";
        if (File.Exists(prefabPath)) return;
        var instance = new GameObject("Groundrock Platform");
        try
        {
            var platform = instance.AddComponent<GroundrockPlatform>();
            platform.topMaterial = top;
            platform.sideMaterial = side;
            platform.SetBoundary(DefaultRockOutline());
            platform.Rebuild();
            // A baked default mesh keeps the prefab thumbnail and previews useful.
            // Each instance regenerates its own editable mesh on enable.
            string meshPath = Folder + "/GroundrockPlatformMesh.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (mesh == null)
            {
                mesh = Object.Instantiate(instance.GetComponent<MeshFilter>().sharedMesh);
                mesh.name = "Groundrock Platform Default";
                mesh.hideFlags = HideFlags.None;
                AssetDatabase.CreateAsset(mesh, meshPath);
            }
            instance.GetComponent<MeshFilter>().sharedMesh = mesh;
            instance.GetComponent<MeshCollider>().sharedMesh = mesh;
            PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
            AssetDatabase.SaveAssets();
        }
        finally { Object.DestroyImmediate(instance); }
    }

    private static Material GetMaterial(string name, Color color)
    {
        string path = MaterialFolder + "/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        var shader = Shader.Find("Midas/Groundrock");
        if (shader == null) throw new System.InvalidOperationException("Midas/Groundrock shader is missing.");
        if (material != null)
        {
            if (material.shader.name == "Universal Render Pipeline/Lit")
            {
                Color old = material.GetColor("_BaseColor");
                material.shader = shader; // Keeps existing texture and normal-map assignments.
                if (old == new Color(0.38f,0.34f,0.27f) || old == new Color(0.25f,0.24f,0.22f))
                    material.SetColor("_BaseColor", color);
                material.SetFloat("_FacetVariation", 0.8f);
                EditorUtility.SetDirty(material);
            }
            return material;
        }
        material = new Material(shader) { name = name };
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Smoothness", 0.12f);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    [MenuItem("Tools/Midas Legion/Update Groundrock Rock Style")]
    public static void UpgradeRockAssets()
    {
        BuildAssets();
        string path = Folder + "/GroundrockPlatform.prefab";
        var contents = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var platform = contents.GetComponent<GroundrockPlatform>();
            platform.stylizedEdges = true;
            var b = platform.Boundary;
            if (b.Count == 4 && b[0] == new Vector2(-2,-2) && b[1] == new Vector2(2,-2) &&
                b[2] == new Vector2(2,2) && b[3] == new Vector2(-2,2))
                platform.SetBoundary(DefaultRockOutline());
            if (!platform.Rebuild()) throw new System.InvalidOperationException(platform.ValidationMessage);
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(Folder + "/GroundrockPlatformMesh.asset");
            var snapshot = Object.Instantiate(contents.GetComponent<MeshFilter>().sharedMesh);
            snapshot.name = "Groundrock Platform Default";
            snapshot.hideFlags = HideFlags.None;
            EditorUtility.CopySerialized(snapshot, mesh);
            Object.DestroyImmediate(snapshot);
            EditorUtility.SetDirty(mesh);
            contents.GetComponent<MeshFilter>().sharedMesh = mesh;
            contents.GetComponent<MeshCollider>().sharedMesh = platform.generateCollider ? mesh : null;
            PrefabUtility.SaveAsPrefabAsset(contents, path);
            AssetDatabase.SaveAssets();
        }
        finally { PrefabUtility.UnloadPrefabContents(contents); }
    }

    private static Vector2[] DefaultRockOutline() => new[]
    {
        new Vector2(-2,-1.35f), new Vector2(-1.45f,-2), new Vector2(1.25f,-1.9f),
        new Vector2(2,-1.15f), new Vector2(1.85f,0.85f), new Vector2(1.1f,1.7f),
        new Vector2(-1.4f,2), new Vector2(-2.1f,1.1f)
    };

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = path.Substring(0, path.LastIndexOf('/'));
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, path.Substring(path.LastIndexOf('/') + 1));
    }
}

using System.IO;
using UnityEditor;
using UnityEngine;

public static class DirtSurfaceAssets
{
    private const string Folder="Assets/Prefabs/Environment";
    private const string MaterialPath="Assets/Materials/Environment/MedianTexture.mat";
    private const string PrefabPath=Folder+"/MedianTexture.prefab";

    [MenuItem("GameObject/3D Object/Median Texture",false,11)]
    private static void CreateInScene(MenuCommand command)
    {
        var parent=command.context as GameObject;
        if (parent==null) parent=Selection.activeGameObject;
        var rock=parent!=null ? parent.GetComponentInParent<GroundrockPlatform>() : null;
        if (rock!=null) { AddToPlatform(rock); return; }
        BuildAssets();
        var instance=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath));
        GameObjectUtility.SetParentAndAlign(instance,parent);
        Undo.RegisterCreatedObjectUndo(instance,"Create Median Texture");
        Selection.activeGameObject=instance;
    }

    public static void AddToPlatform(GroundrockPlatform platform)
    {
        BuildAssets();
        var instance=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath),platform.gameObject.scene);
        instance.GetComponent<DirtSurface>().AttachToPlatform(platform);
        PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
        PrefabUtility.RecordPrefabInstancePropertyModifications(instance.GetComponent<DirtSurface>());
        Undo.RegisterCreatedObjectUndo(instance,"Add Median Texture");
        Selection.activeGameObject=instance;
    }

    [MenuItem("Tools/Midas Legion/Create Median Texture Assets")]
    public static void BuildAssets()
    {
        EnsureFolder(Folder); EnsureFolder("Assets/Materials/Environment");
        var material=AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (material==null)
        {
            var shader=Shader.Find("Midas/Dirt Surface");
            if (shader==null) throw new System.InvalidOperationException("Midas/Dirt Surface shader is missing.");
            material=new Material(shader) { name="Median Texture" };
            material.SetColor("_BaseColor",new Color(0.23f,0.12f,0.045f,1));
            material.SetFloat("_FadeWidth",0.3f);
            AssetDatabase.CreateAsset(material,MaterialPath);
        }
        if (File.Exists(PrefabPath)) return;
        var instance=new GameObject("Median Texture");
        try
        {
            var dirt=instance.AddComponent<DirtSurface>();
            dirt.dirtMaterial=material; dirt.Rebuild();
            var mesh=Object.Instantiate(instance.GetComponent<MeshFilter>().sharedMesh);
            mesh.name="Median Texture Default"; mesh.hideFlags=HideFlags.None;
            AssetDatabase.CreateAsset(mesh,Folder+"/DirtSurfaceMesh.asset");
            var block=new MaterialPropertyBlock();
            instance.GetComponent<MeshRenderer>().GetPropertyBlock(block);
            var distance=Object.Instantiate(block.GetTexture("_DirtDistanceTex"));
            distance.name="Median Texture Default Distance"; distance.hideFlags=HideFlags.None;
            AssetDatabase.CreateAsset(distance,Folder+"/DirtSurfaceDistance.asset");
            material.SetTexture("_DirtDistanceTex",distance);
            material.SetVector("_DirtDistanceBounds",block.GetVector("_DirtDistanceBounds"));
            EditorUtility.SetDirty(material);
            instance.GetComponent<MeshFilter>().sharedMesh=mesh;
            PrefabUtility.SaveAsPrefabAsset(instance,PrefabPath);
            AssetDatabase.SaveAssets();
        }
        finally { Object.DestroyImmediate(instance); }
    }
    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int separator=path.LastIndexOf('/'); string parent=path.Substring(0,separator);
        EnsureFolder(parent); AssetDatabase.CreateFolder(parent,path.Substring(separator+1));
    }
}

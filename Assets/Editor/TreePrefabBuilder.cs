using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class TreePrefabBuilder
{
    private const string ModelPath = "Assets/Models/Environment/Trees/TreeSet01.fbx";
    private const string OutputFolder = "Assets/Prefabs/Environment/Trees";

    [MenuItem("Tools/Midas Legion/Create or Update Tree Prefabs")]
    public static void Build()
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        if (model == null)
            throw new InvalidOperationException("Tree model is missing.");

        string current = "Assets";
        foreach (string folder in OutputFolder.Split('/').Skip(1))
        {
            string next = current + "/" + folder;
            if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, folder);
            current = next;
        }

        var names = new[] { "TreeVar001", "TreeVar002", "TreeVar003" };
        foreach (string name in names)
        {
            string path = $"{OutputFolder}/{name}.prefab";
            var source = model.GetComponentsInChildren<MeshFilter>(true).Single(f => f.name == name);
            if (File.Exists(path))
            {
                var contents = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var filter = contents.GetComponentsInChildren<MeshFilter>(true).Single();
                    filter.sharedMesh = source.sharedMesh;
                    filter.GetComponent<MeshRenderer>().sharedMaterials = source.GetComponent<MeshRenderer>().sharedMaterials;
                    GameObjectUtility.SetStaticEditorFlags(filter.gameObject, 0);
                    PlatformNavigationBaker.MarkTree(contents);
                    PrefabUtility.SaveAsPrefabAsset(contents, path);
                }
                finally { PrefabUtility.UnloadPrefabContents(contents); }
                continue;
            }
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
            try
            {
                PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                var selected = instance.GetComponentsInChildren<Transform>(true).Single(t => t.name == name);
                // Keep imported hierarchy/transforms so FBX axis conversion remains intact.
                foreach (var filter in instance.GetComponentsInChildren<MeshFilter>(true))
                    if (filter.transform != selected && !filter.transform.IsChildOf(selected))
                        UnityEngine.Object.DestroyImmediate(filter.gameObject);
                foreach (var renderer in instance.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    if (renderer.transform != selected && !renderer.transform.IsChildOf(selected))
                        UnityEngine.Object.DestroyImmediate(renderer.gameObject);

                instance.name = name;
                PlatformNavigationBaker.MarkTree(instance);
                instance.transform.position = Vector3.zero;
                // Remove source layout offsets, retaining authored rotation and scale.
                selected.localPosition = Vector3.zero;
                foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
                {
                    // Retain the imported submesh order: trunk and leaves have separate materials.
                    GameObjectUtility.SetStaticEditorFlags(renderer.gameObject, 0);
                }
                if (instance.GetComponentsInChildren<Renderer>(true).Length != 1)
                    throw new InvalidOperationException($"Expected one tree renderer for {name}.");
                if (PrefabUtility.SaveAsPrefabAsset(instance, path) == null)
                    throw new InvalidOperationException($"Could not save {path}.");
            }
            finally { UnityEngine.Object.DestroyImmediate(instance); }
        }
        string managerPath = "Assets/Prefabs/Environment/EnvironmentManager.prefab";
        if (!File.Exists(managerPath))
        {
            var manager = new GameObject("Environment Manager");
            try
            {
                manager.AddComponent<EnvironmentManager>();
                PrefabUtility.SaveAsPrefabAsset(manager, managerPath);
            }
            finally { UnityEngine.Object.DestroyImmediate(manager); }
        }
        AssetDatabase.SaveAssets();
        var report = new List<string>();
        foreach (string name in names)
        {
            string path = $"{OutputFolder}/{name}.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var filters = prefab.GetComponentsInChildren<MeshFilter>(true);
            if (filters.Length != 1 || filters[0].sharedMesh == null)
                throw new InvalidOperationException($"Missing tree mesh in {path}.");
            var renderer = prefab.GetComponentInChildren<MeshRenderer>(true);
            var source = model.GetComponentsInChildren<MeshFilter>(true).Single(f => f.name == name);
            if (renderer == null || renderer.sharedMaterials.Length != source.sharedMesh.subMeshCount ||
                !renderer.sharedMaterials.SequenceEqual(source.GetComponent<MeshRenderer>().sharedMaterials))
                throw new InvalidOperationException($"Prefab material slots do not match the imported model in {path}.");
            var modes = renderer.sharedMaterials.Select(m => m != null && m.shader.name == "Midas/Tree Wind"
                ? m.GetFloat("_LeafMaskSource") : -1).OrderBy(m => m).ToArray();
            if (modes.Length == 0 || modes.Any(m => m != 2 && m != 3))
                throw new InvalidOperationException($"Incorrect trunk/leaves wind materials in {path}.");
            var mesh = filters[0].sharedMesh;
            var heights = new List<Vector2>();
            mesh.GetUVs(2, heights);
            if (heights.Count != mesh.vertexCount || heights.Min(v => v.x) > 0.001f || heights.Max(v => v.x) < 0.999f)
                throw new InvalidOperationException($"Missing normalized tree wind data in {path}.");
            string parts = string.Join(", ", renderer.sharedMaterials.Select(m => m.name));
            report.Add($"{path}: {mesh.vertexCount} vertices, {parts}; imported material slots and wind data verified.");
        }
        File.WriteAllText("Library/TreePrefabBuild.txt", string.Join("\n", report));
        Debug.Log("Updated three tree prefabs and created EnvironmentManager prefab.");
    }
}

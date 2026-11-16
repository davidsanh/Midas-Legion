using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class BloodSurfaceCollisionSetup
{
    [MenuItem("Tools/Midas Legion/Prepare Blood Surface Colliders")]
    private static void PrepareActiveScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Prepare blood surfaces outside Play mode.");
        var scene = SceneManager.GetActiveScene();
        int count = PrepareScene(scene);
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log($"Prepared {count} static blood collision receivers. Save the level to retain them.");
    }

    public static int PrepareScene(Scene scene)
    {
        int added = 0;
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null || filter.GetComponentInParent<UnitBehavior>() != null ||
                    filter.GetComponent<Collider>() != null) continue;
                string path = AssetDatabase.GetAssetPath(filter.sharedMesh);
                if (!IsReceiver(path, "Rocks") && !IsReceiver(path, "Fences") && !IsReceiver(path, "Yurts")) continue;
                var collider = Undo.AddComponent<MeshCollider>(filter.gameObject);
                collider.sharedMesh = filter.sharedMesh;
                collider.convex = false;
                EditorUtility.SetDirty(collider);
                PrefabUtility.RecordPrefabInstancePropertyModifications(collider);
                added++;
            }
            // Tree canopy colliders would be both expensive and oversized. Use
            // only the small trunk proxy already fitted by the navigation baker.
            foreach (var tree in root.GetComponentsInChildren<TreeNavigationFootprint>(true))
            {
                var proxy = tree.transform.Find("Tree Trunk Navigation");
                if (proxy == null || proxy.GetComponent<Collider>() != null) continue;
                var volume = proxy.GetComponent<Unity.AI.Navigation.NavMeshModifierVolume>();
                if (volume == null) continue;
                var collider = Undo.AddComponent<BoxCollider>(proxy.gameObject);
                collider.center = volume.center; collider.size = volume.size;
                EditorUtility.SetDirty(collider);
                PrefabUtility.RecordPrefabInstancePropertyModifications(collider);
                added++;
            }
        }
        return added;
    }

    private static bool IsReceiver(string path, string folder) =>
        path.StartsWith("Assets/Models/Environment/" + folder + "/", StringComparison.OrdinalIgnoreCase);
}

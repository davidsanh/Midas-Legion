using System;
using System.IO;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Unity.Collections;
using System.Collections.Generic;

public static class PlatformNavigationBaker
{
    private const string TreeVolumeName = "Tree Trunk Navigation";
    private static readonly List<Vector3> TrunkVertices = new List<Vector3>(4096);
    private static readonly string[] EnvironmentCategories = { "Trees", "Rocks", "Stones", "Fences", "Yurts" };
    [MenuItem("Tools/Midas Legion/Bake Level Navigation")]
    public static void BakeActiveScene()
    {
        var scene=SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Bake navigation outside Play mode.");
        if (string.IsNullOrEmpty(scene.path)) throw new InvalidOperationException("Save the level scene before baking navigation.");
        PrepareScene(scene);
        BloodSurfaceCollisionSetup.PrepareScene(scene);
        var platforms=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<GroundrockPlatform>(true)).ToArray();
        foreach (var platform in platforms)
            if (platform.gameObject.activeInHierarchy && !platform.Rebuild())
                throw new InvalidOperationException(platform.name+": "+platform.ValidationMessage);
        var dirt=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<DirtSurface>(true)).ToArray();
        foreach (var overlay in dirt)
        {
            var modifier=overlay.GetComponent<NavMeshModifier>();
            if (modifier==null) modifier=Undo.AddComponent<NavMeshModifier>(overlay.gameObject);
            modifier.ignoreFromBuild=true; modifier.applyToChildren=false;
            EditorUtility.SetDirty(modifier);
            PrefabUtility.RecordPrefabInstancePropertyModifications(modifier);
        }
        var surfaces=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<NavMeshSurface>(true))
            .Where(s=>s.isActiveAndEnabled).ToArray();
        if (surfaces.Length==0) throw new InvalidOperationException("No active NavMeshSurface exists in this scene.");
        foreach (var surface in surfaces)
        {
            var existing=surface.navMeshData;
            string folder=Path.Combine(Path.GetDirectoryName(scene.path),Path.GetFileNameWithoutExtension(scene.path)).Replace('\\','/');
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(Path.GetDirectoryName(scene.path).Replace('\\','/'),Path.GetFileNameWithoutExtension(scene.path));
            string path=folder+"/NavMesh-"+surface.name.Replace('/','_').Replace('\\','_')+".asset";
            if (existing==null) existing=AssetDatabase.LoadAssetAtPath<NavMeshData>(path);
            if (existing!=null && !EditorUtility.IsPersistent(existing)) existing=null;
            surface.BuildNavMesh();
            var baked=surface.navMeshData;
            if (baked==null) throw new InvalidOperationException("NavMesh build failed for "+surface.name);
            surface.RemoveData();
            if (existing!=null)
            {
                EditorUtility.CopySerialized(baked,existing);
                EditorUtility.SetDirty(existing);
                surface.navMeshData=existing;
                UnityEngine.Object.DestroyImmediate(baked);
            }
            else
            {
                AssetDatabase.CreateAsset(baked,AssetDatabase.GenerateUniqueAssetPath(path));
                surface.navMeshData=baked;
            }
            surface.AddData();
            EditorUtility.SetDirty(surface);
            PrefabUtility.RecordPrefabInstancePropertyModifications(surface);
        }
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"Rebaked {surfaces.Length} NavMesh surface(s) in {scene.name}, rebuilding {platforms.Length} rock platform(s) and excluding {dirt.Length} dirt overlay(s).");
    }

    /// <summary>Explicitly collect environment geometry; exclude entire actor hierarchies, including equipment.</summary>
    public static void PrepareScene(Scene scene)
    {
        var roots=scene.GetRootGameObjects();
        var configuredTrees = new HashSet<GameObject>();
        var configuredObstacles = new HashSet<GameObject>();
        foreach(var terrain in roots.SelectMany(r=>r.GetComponentsInChildren<Terrain>(true)))
            Configure(terrain.gameObject,false,false,0);
        foreach(var platform in roots.SelectMany(r=>r.GetComponentsInChildren<GroundrockPlatform>(true)))
            Configure(platform.gameObject,false,false,0);
        foreach(var filter in roots.SelectMany(r=>r.GetComponentsInChildren<MeshFilter>(true)))
        {
            if(filter.GetComponentInParent<NavMeshAgent>()!=null || filter.GetComponentInParent<UnitBehavior>()!=null)continue;
            string path=PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(filter.gameObject);
            string meshPath = AssetDatabase.GetAssetPath(filter.sharedMesh);
            // The mesh's own category wins over a mixed parent prefab: decorative
            // stone meshes inside a rock formation must remain excluded.
            string category = GetEnvironmentCategory(meshPath);
            if (string.IsNullOrEmpty(category)) category = GetEnvironmentCategory(path);
            if (category == "Trees")
            {
                var target = filter.gameObject;
                var prefabRoot = PrefabUtility.GetNearestPrefabInstanceRoot(filter.gameObject);
                if (prefabRoot != null && IsEnvironmentAsset(path, "Trees") &&
                    prefabRoot.GetComponentsInChildren<MeshFilter>(true).Length == 1) target = prefabRoot;
                if (configuredTrees.Add(target)) MarkTree(target);
            }
            else if (category == "Rocks")
            {
                // Marking the visible mesh only does not cut the floor beneath raised
                // or hollow geometry. A solid footprint blocks that floor as well.
                if (configuredObstacles.Add(filter.gameObject)) MarkSolidObstacle(filter.gameObject, false);
            }
            else if (category == "Stones")
                Configure(filter.gameObject, true, true, 0);
            else if (category == "Fences" || category == "Yurts")
            {
                var target = filter.gameObject;
                var prefabRoot = PrefabUtility.GetNearestPrefabInstanceRoot(filter.gameObject);
                // A yurt is one solid building, even when walls/roof use separate
                // meshes. Fence kits contain independent sections, so fit each one.
                if (category == "Yurts" && prefabRoot != null && IsEnvironmentAsset(path, "Yurts")) target = prefabRoot;
                if (configuredObstacles.Add(target)) MarkSolidObstacle(target, category == "Yurts");
            }
        }
        // Explicit opt-in also supports custom props outside the standard folders.
        foreach (var obstacle in roots.SelectMany(r => r.GetComponentsInChildren<BakedEnvironmentObstacle>(true)))
            if (configuredObstacles.Add(obstacle.gameObject)) MarkSolidObstacle(obstacle.gameObject, false);
        foreach(var agent in roots.SelectMany(r=>r.GetComponentsInChildren<NavMeshAgent>(true)))
        {
            Configure(agent.gameObject,true,true,0);
            // A child modifier can override its parent. Keep equipment excluded even then.
            foreach(var child in agent.GetComponentsInChildren<NavMeshModifier>(true))
                Configure(child.gameObject,true,true,0);
        }
        foreach(var surface in roots.SelectMany(r=>r.GetComponentsInChildren<NavMeshSurface>(true)))
        {
            surface.collectObjects=CollectObjects.MarkedWithModifier;
            surface.ignoreNavMeshAgent=true;
            // Thin fence sections must survive voxelization.
            surface.voxelSize = Mathf.Min(surface.voxelSize, 0.1f);
            surface.overrideVoxelSize = true;
            EditorUtility.SetDirty(surface);
            PrefabUtility.RecordPrefabInstancePropertyModifications(surface);
        }
    }

    public static void MarkTree(GameObject tree)
    {
        if (tree == null) return;
        // Never bake leaf cards, branches, or their rendering bounds as obstacles.
        Configure(tree, true, true, 0);
        foreach (var child in tree.GetComponentsInChildren<NavMeshModifier>(true))
            if (child.gameObject != tree) Configure(child.gameObject, true, true, 0);
        var footprint = tree.GetComponent<TreeNavigationFootprint>();
        if (footprint == null) footprint = Undo.AddComponent<TreeNavigationFootprint>(tree);
        Undo.RecordObject(footprint, "Fit Tree Navigation Footprint");
        if (footprint.autoFitToTrunk) FitTrunkFootprint(footprint);
        EditorUtility.SetDirty(footprint);
        PrefabUtility.RecordPrefabInstancePropertyModifications(footprint);

        Transform childVolume = tree.transform.Find(TreeVolumeName);
        if (childVolume == null)
        {
            var child = new GameObject(TreeVolumeName);
            Undo.RegisterCreatedObjectUndo(child, "Create Trunk Navigation Volume");
            child.transform.SetParent(tree.transform, false);
            child.layer = tree.layer;
            childVolume = child.transform;
        }
        Undo.RecordObject(childVolume, "Update Trunk Navigation Volume");
        Vector3 worldBase = tree.transform.TransformPoint(footprint.localBaseCenter);
        float above = Mathf.Max(0.01f, footprint.heightAboveBase);
        float below = Mathf.Max(0.01f, footprint.depthBelowBase);
        childVolume.position = worldBase + Vector3.up * ((above - below) * 0.5f);
        childVolume.rotation = Quaternion.identity;
        childVolume.localScale = Vector3.one;
        var volume = childVolume.GetComponent<NavMeshModifierVolume>();
        if (volume == null) volume = Undo.AddComponent<NavMeshModifierVolume>(childVolume.gameObject);
        Undo.RecordObject(volume, "Update Trunk Navigation Volume");
        var scale = childVolume.lossyScale;
        volume.center = Vector3.zero;
        volume.size = new Vector3(Mathf.Max(0.05f, footprint.footprintSize.x) / Mathf.Max(0.0001f, Mathf.Abs(scale.x)),
            (above + below) / Mathf.Max(0.0001f, Mathf.Abs(scale.y)),
            Mathf.Max(0.05f, footprint.footprintSize.y) / Mathf.Max(0.0001f, Mathf.Abs(scale.z)));
        volume.area = NavMesh.GetAreaFromName("Not Walkable");
        volume.enabled = true;
        var serialized = new SerializedObject(volume);
        var agents = serialized.FindProperty("m_AffectedAgents");
        agents.arraySize = 1; agents.GetArrayElementAtIndex(0).intValue = -1;
        serialized.ApplyModifiedProperties();
        EditorUtility.SetDirty(volume);
        PrefabUtility.RecordPrefabInstancePropertyModifications(volume);
        PrefabUtility.RecordPrefabInstancePropertyModifications(childVolume);
    }

    private static bool IsEnvironmentAsset(string path, string category)
    {
        return !string.IsNullOrEmpty(path) &&
            (path.StartsWith("Assets/Models/Environment/" + category + "/", StringComparison.OrdinalIgnoreCase) ||
             path.StartsWith("Assets/Prefabs/Environment/" + category + "/", StringComparison.OrdinalIgnoreCase));
    }

    private static string GetEnvironmentCategory(string path)
    {
        foreach (string category in EnvironmentCategories)
            if (IsEnvironmentAsset(path, category)) return category;
        return null;
    }

    private static void MarkSolidObstacle(GameObject target, bool isYurt)
    {
        Configure(target, true, true, 0);
        foreach (var child in target.GetComponentsInChildren<NavMeshModifier>(true))
            if (child.gameObject != target) Configure(child.gameObject, true, true, 0);
        var settings = target.GetComponent<BakedEnvironmentObstacle>();
        if (settings == null) settings = Undo.AddComponent<BakedEnvironmentObstacle>(target);
        Transform proxy = target.transform.Find("Navigation Obstacle");
        bool needsFit = settings.autoFit || proxy == null || proxy.GetComponent<NavMeshModifierVolume>() == null;
        var filters = target.GetComponentsInChildren<MeshFilter>(true);
        if (filters.Length == 0) return;

        if (proxy == null)
        {
            var child = new GameObject("Navigation Obstacle");
            Undo.RegisterCreatedObjectUndo(child, "Create Navigation Obstacle");
            child.transform.SetParent(target.transform, false);
            child.layer = target.layer;
            proxy = child.transform;
        }
        var volume = proxy.GetComponent<NavMeshModifierVolume>();
        if (volume == null) volume = Undo.AddComponent<NavMeshModifierVolume>(proxy.gameObject);
        Undo.RecordObject(volume, "Configure Navigation Obstacle");
        volume.area = NavMesh.GetAreaFromName("Not Walkable");
        volume.enabled = true;
        if (needsFit)
        {
            Quaternion rotation = GetFootprintRotation(filters);
            Quaternion inverse = Quaternion.Inverse(rotation);
            Vector3 anchor = target.transform.position;
            Vector3 min = Vector3.one * float.PositiveInfinity, max = Vector3.one * float.NegativeInfinity;
            bool found = false;
            foreach (var filter in filters)
            {
                var mesh = filter.sharedMesh;
                if (mesh == null) continue;
                var renderer = filter.GetComponent<Renderer>();
                var materials = renderer != null ? renderer.sharedMaterials : null;
                // Submesh bounds exclude the wind padding added to mesh.bounds.
                for (int submesh = 0; submesh < mesh.subMeshCount; submesh++)
                {
                    if (isYurt && materials != null && submesh < materials.Length &&
                        materials[submesh] != null && materials[submesh].name == "YurtSway") continue;
                    var bounds = mesh.GetSubMesh(submesh).bounds;
                    if (bounds.size.sqrMagnitude < 0.000001f) bounds = mesh.bounds;
                    for (int corner = 0; corner < 8; corner++)
                    {
                        var local = bounds.center + Vector3.Scale(bounds.extents,
                            new Vector3((corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1));
                        Vector3 point = inverse * (filter.transform.TransformPoint(local) - anchor);
                        min = Vector3.Min(min, point); max = Vector3.Max(max, point); found = true;
                    }
                }
            }
            if (found)
            {
                float padding = Mathf.Max(0, settings.padding);
                min.x -= padding; min.z -= padding; max.x += padding; max.z += padding;
                min.y -= Mathf.Max(0, settings.depthBelowBase);
                max.y += 0.05f;
                Vector3 size = max - min;
                size.x = Mathf.Max(settings.minimumThickness, size.x);
                size.z = Mathf.Max(settings.minimumThickness, size.z);
                size.y = Mathf.Max(0.1f, size.y);
                Undo.RecordObject(proxy, "Fit Navigation Obstacle");
                proxy.SetPositionAndRotation(anchor + rotation * ((min + max) * 0.5f), rotation);
                proxy.localScale = Vector3.one;
                Vector3 scale = proxy.lossyScale;
                volume.center = Vector3.zero;
                volume.size = new Vector3(size.x / Mathf.Max(0.0001f, Mathf.Abs(scale.x)),
                    size.y / Mathf.Max(0.0001f, Mathf.Abs(scale.y)), size.z / Mathf.Max(0.0001f, Mathf.Abs(scale.z)));
            }
        }
        var serialized = new SerializedObject(volume);
        var agents = serialized.FindProperty("m_AffectedAgents");
        agents.arraySize = 1; agents.GetArrayElementAtIndex(0).intValue = -1;
        serialized.ApplyModifiedProperties();
        EditorUtility.SetDirty(volume);
        PrefabUtility.RecordPrefabInstancePropertyModifications(volume);
        PrefabUtility.RecordPrefabInstancePropertyModifications(proxy);
        PrefabUtility.RecordPrefabInstancePropertyModifications(settings);
    }

    private static Quaternion GetFootprintRotation(MeshFilter[] filters)
    {
        foreach (var filter in filters)
        {
            if (filter.sharedMesh == null) continue;
            Vector3 size = filter.sharedMesh.bounds.size;
            Vector3 best = Vector3.zero;
            foreach (var axis in new[] { Vector3.right * size.x, Vector3.up * size.y, Vector3.forward * size.z })
            {
                Vector3 candidate = Vector3.ProjectOnPlane(filter.transform.TransformVector(axis), Vector3.up);
                if (candidate.sqrMagnitude > best.sqrMagnitude) best = candidate;
            }
            if (best.sqrMagnitude > 0.000001f) return Quaternion.LookRotation(best, Vector3.up);
        }
        return Quaternion.identity;
    }

    private static void FitTrunkFootprint(TreeNavigationFootprint footprint)
    {
        TrunkVertices.Clear();
        foreach (var filter in footprint.GetComponentsInChildren<MeshFilter>(true))
        {
            if (filter.sharedMesh == null) continue;
            // Editor API reads imported meshes without enabling runtime Read/Write.
            using (var data = MeshUtility.AcquireReadOnlyMeshData(filter.sharedMesh))
            using (var vertices = new NativeArray<Vector3>(data[0].vertexCount, Allocator.Temp))
            {
                data[0].GetVertices(vertices);
                var matrix = filter.transform.localToWorldMatrix;
                foreach (Vector3 vertex in vertices)
                {
                    Vector3 point = matrix.MultiplyPoint3x4(vertex);
                    TrunkVertices.Add(point);
                }
            }
        }
        if (!TreeTrunkBounds.TryFit(TrunkVertices, footprint.lowerTrunkFraction, footprint.padding,
                out Vector3 center, out Vector2 size)) return;
        footprint.footprintSize = size;
        footprint.localBaseCenter = footprint.transform.InverseTransformPoint(center);
    }

    private static void Configure(GameObject target,bool ignore,bool children,int area)
    {
        var modifier=target.GetComponent<NavMeshModifier>();
        if(modifier==null)modifier=Undo.AddComponent<NavMeshModifier>(target);
        modifier.enabled=true;
        modifier.ignoreFromBuild=ignore;
        modifier.applyToChildren=children;
        modifier.overrideArea=!ignore;
        modifier.area=area;
        var serialized=new SerializedObject(modifier);
        var agents=serialized.FindProperty("m_AffectedAgents");
        agents.arraySize=1;agents.GetArrayElementAtIndex(0).intValue=-1;
        serialized.ApplyModifiedProperties();
        EditorUtility.SetDirty(modifier);
        PrefabUtility.RecordPrefabInstancePropertyModifications(modifier);
    }
}

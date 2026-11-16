using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// UV3 stores normalized root-space height independently for each tree variant.
public sealed class TreeWindImporter : AssetPostprocessor
{
    public override uint GetVersion() => 3;

    private void OnPostprocessModel(GameObject root)
    {
        if (assetPath.StartsWith("Assets/Models/Environment/Yurts/", System.StringComparison.OrdinalIgnoreCase))
        {
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
                if (UsesYurtSway(filter.GetComponent<Renderer>()))
                    Prepare(filter.sharedMesh, filter.transform, root.transform, 0.5f);
            foreach (var renderer in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (UsesYurtSway(renderer))
                {
                    Prepare(renderer.sharedMesh, renderer.transform, root.transform, 0.5f);
                    if (renderer.sharedMesh != null) renderer.localBounds = renderer.sharedMesh.bounds;
                }
            return;
        }
        if (assetPath.StartsWith("Assets/Models/Grass/Bush", System.StringComparison.OrdinalIgnoreCase))
        {
            // Bushes use the authored UV0 V coordinate. Preserve all UV channels.
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
                ExpandBushBounds(filter.sharedMesh, filter.transform);
            foreach (var renderer in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                ExpandBushBounds(renderer.sharedMesh, renderer.transform);
                if (renderer.sharedMesh != null) renderer.localBounds = renderer.sharedMesh.bounds;
            }
            return;
        }
        if (!assetPath.StartsWith("Assets/Models/Environment/Trees/")) return;
        foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
            Prepare(filter.sharedMesh, filter.transform, root.transform);
        foreach (var renderer in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            Prepare(renderer.sharedMesh, renderer.transform, root.transform);
    }

    private static void ExpandBushBounds(Mesh mesh, Transform owner)
    {
        if (mesh == null) return;
        var scale = owner.lossyScale;
        float minScale = Mathf.Max(0.0001f, Mathf.Min(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
        var bounds = mesh.bounds;
        // Reserve one world unit on either side for sway, flutter, and gusts.
        bounds.Expand(2f / minScale);
        mesh.bounds = bounds;
    }

    private static bool UsesYurtSway(Renderer renderer)
    {
        if (renderer == null) return false;
        foreach (var material in renderer.sharedMaterials)
            if (material != null && material.name == "YurtSway") return true;
        return false;
    }

    private static void Prepare(Mesh mesh, Transform owner, Transform root, float worldPadding = -1)
    {
        if (mesh == null || mesh.vertexCount == 0) return;
        var vertices = mesh.vertices;
        var heights = new float[vertices.Length];
        float bottom = float.PositiveInfinity, top = float.NegativeInfinity;
        for (int i = 0; i < vertices.Length; i++)
        {
            float y = root.InverseTransformPoint(owner.TransformPoint(vertices[i])).y;
            heights[i] = y;
            bottom = Mathf.Min(bottom, y);
            top = Mathf.Max(top, y);
        }
        var data = new List<Vector2>(vertices.Length);
        float height = Mathf.Max(top - bottom, 0.0001f);
        foreach (float y in heights) data.Add(new Vector2(Mathf.Clamp01((y - bottom) / height), 1));
        mesh.SetUVs(2, data);
        // Allow modest shader displacement without early frustum/shadow culling.
        var bounds = mesh.bounds;
        if (worldPadding >= 0)
        {
            var scale = owner.lossyScale;
            float minScale = Mathf.Max(0.0001f, Mathf.Min(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
            bounds.Expand(worldPadding * 2 / minScale);
        }
        else bounds.Expand(Mathf.Max(bounds.size.magnitude * 0.25f, 0.5f));
        mesh.bounds = bounds;
    }

    [MenuItem("Tools/Midas Legion/Reimport Tree Wind Data")]
    private static void Reimport()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { "Assets/Models/Environment/Trees" }))
            AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(guid), ImportAssetOptions.ForceUpdate);
    }
}

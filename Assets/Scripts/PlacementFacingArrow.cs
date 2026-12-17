using UnityEngine;
using UnityEngine.Rendering;

public sealed class PlacementFacingArrow : MonoBehaviour
{
    private Mesh mesh;

    public static MeshRenderer Attach(Transform ghost, Renderer[] ghostRenderers)
    {
        Material material = Resources.Load<Material>("PlacementFacingArrow");
        if (material == null)
            return null;

        float height = ghost.position.y;
        foreach (Renderer renderer in ghostRenderers)
        {
            if (renderer is SkinnedMeshRenderer && renderer.enabled)
                height = Mathf.Max(height, renderer.bounds.max.y);
        }

        GameObject marker = new GameObject("Placement Facing Arrow");
        marker.layer = ghost.gameObject.layer;
        marker.transform.SetPositionAndRotation(
            new Vector3(ghost.position.x, height + 0.25f, ghost.position.z),
            ghost.rotation);
        marker.transform.SetParent(ghost, true);
        return marker.AddComponent<PlacementFacingArrow>().Initialize(material);
    }

    private MeshRenderer Initialize(Material material)
    {
        // Local +Z is the same forward direction used by the placement rotation.
        mesh = new Mesh { name = "Placement Facing Arrow" };
        mesh.vertices = new[]
        {
            new Vector3(-0.09f, 0f, -0.32f),
            new Vector3(0.09f, 0f, -0.32f),
            new Vector3(-0.09f, 0f, 0.05f),
            new Vector3(0.09f, 0f, 0.05f),
            new Vector3(-0.24f, 0f, 0.05f),
            new Vector3(0.24f, 0f, 0.05f),
            new Vector3(0f, 0f, 0.43f)
        };
        mesh.colors = new[]
        {
            Color.white, Color.white, Color.white, Color.white,
            Color.white, Color.white, Color.white
        };
        mesh.triangles = new[] { 0, 2, 1, 1, 2, 3, 4, 6, 5 };

        gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer arrowRenderer = gameObject.AddComponent<MeshRenderer>();
        arrowRenderer.sharedMaterial = material;
        arrowRenderer.shadowCastingMode = ShadowCastingMode.Off;
        arrowRenderer.receiveShadows = false;
        return arrowRenderer;
    }

    private void OnDestroy()
    {
        if (mesh != null)
            Destroy(mesh);
    }
}

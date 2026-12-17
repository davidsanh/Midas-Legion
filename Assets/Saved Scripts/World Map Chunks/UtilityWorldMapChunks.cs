using UnityEngine;

[ExecuteAlways]
public class UtilityWorldMapChunks : MonoBehaviour
{
    [Header("Settings")]

    [SerializeField]
    private bool includeRoot = false;

    [SerializeField]
    private bool castShadows = false;


    [ContextMenu("Add Mesh Colliders")]
    private void AddMeshColliders()
    {
        MeshFilter[] meshFilters = GetComponentsInChildren<MeshFilter>(true);

        int added = 0;
        int updated = 0;
        int skipped = 0;

        foreach (MeshFilter meshFilter in meshFilters)
        {
            if (!includeRoot && meshFilter.transform == transform)
            {
                continue;
            }

            if (meshFilter.sharedMesh == null)
            {
                skipped++;
                continue;
            }

            MeshCollider meshCollider =
                meshFilter.GetComponent<MeshCollider>();

            if (meshCollider == null)
            {
                meshCollider =
                    meshFilter.gameObject.AddComponent<MeshCollider>();

                added++;
            }
            else
            {
                updated++;
            }

            meshCollider.sharedMesh = null;
            meshCollider.sharedMesh = meshFilter.sharedMesh;
        }

        Debug.Log(
            $"MeshColliderUtility: Added {added}, updated {updated}, skipped {skipped}.",
            this
        );
    }


    [ContextMenu("Remove Mesh Colliders")]
    private void RemoveMeshColliders()
    {
        MeshCollider[] meshColliders =
            GetComponentsInChildren<MeshCollider>(true);

        int removed = 0;

        foreach (MeshCollider meshCollider in meshColliders)
        {
            if (!includeRoot && meshCollider.transform == transform)
            {
                continue;
            }

#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                DestroyImmediate(meshCollider);
            }
            else
            {
                Destroy(meshCollider);
            }
#else
            Destroy(meshCollider);
#endif

            removed++;
        }

        Debug.Log(
            $"MeshColliderUtility: Removed {removed} Mesh Colliders.",
            this
        );
    }


    [ContextMenu("Apply Cast Shadows")]
    private void ApplyCastShadows()
    {
        MeshRenderer[] meshRenderers =
            GetComponentsInChildren<MeshRenderer>(true);

        int updated = 0;
        int skipped = 0;

        foreach (MeshRenderer meshRenderer in meshRenderers)
        {
            if (!includeRoot && meshRenderer.transform == transform)
            {
                continue;
            }

            meshRenderer.shadowCastingMode = castShadows
                ? UnityEngine.Rendering.ShadowCastingMode.On
                : UnityEngine.Rendering.ShadowCastingMode.Off;

            updated++;
        }

        Debug.Log(
            $"MeshRendererUtility: Set Cast Shadows to {castShadows}. Updated {updated}, skipped {skipped}.",
            this
        );
    }
}
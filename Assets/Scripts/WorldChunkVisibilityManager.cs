using System.Collections.Generic;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

[ExecuteAlways]
public class WorldChunkVisibilityManager : MonoBehaviour
{
    [Header("Camera")]
    [SerializeField]
    private Camera targetCamera;

    [Header("Visibility")]
    [Tooltip("Check chunk visibility using the camera frustum.")]
    [SerializeField]
    private bool useFrustumCulling = true;

    [Tooltip("Enable distance-based chunk culling.")]
    [SerializeField]
    private bool useDistanceCulling = false;

    [Min(0f)]
    [Tooltip("Maximum distance from the camera at which chunks remain enabled.")]
    [SerializeField]
    private float maxChunkDistance = 5000f;

    [Min(0f)]
    [Tooltip("Extra distance added to the chunk bounds when performing distance culling.")]
    [SerializeField]
    private float distancePadding = 0f;

    [Header("Update")]
    [Min(0f)]
    [Tooltip("How often visibility is recalculated. 0 = every frame.")]
    [SerializeField]
    private float updateInterval = 0.1f;

    [Tooltip("Update visibility immediately when the camera changes position or rotation.")]
    [SerializeField]
    private bool updateWhenCameraMoves = true;

    [Header("Chunk Bounds")]
    [Tooltip("Extra padding added to each chunk's calculated bounds.")]
    [Min(0f)]
    [SerializeField]
    private float boundsPadding = 0f;

    [Header("Startup")]
    [Tooltip("Automatically find the first Camera tagged MainCamera if no camera is assigned.")]
    [SerializeField]
    private bool findMainCameraAutomatically = true;

    [Tooltip("Automatically scan for chunks when the component becomes enabled.")]
    [SerializeField]
    private bool scanChunksOnEnable = true;

    [Header("Editor Gizmos")]
    [SerializeField]
    private bool showGizmos = true;

    [SerializeField]
    private bool showOnlyVisibleGizmos = false;

    [SerializeField]
    private bool showChunkLabels = true;

    [Min(0f)]
    [SerializeField]
    private float gizmoHeight = 10f;

    [SerializeField]
    private bool showFrustum = false;

    private readonly List<ChunkData> chunks =
        new List<ChunkData>();

    private Plane[] frustumPlanes;

    private float updateTimer;

    private Vector3 lastCameraPosition;
    private Quaternion lastCameraRotation;

    private Camera lastKnownCamera;

    private bool initialized;

    private void OnEnable()
    {
        if (!Application.isPlaying)
        {
            ScanChunks();

            if (targetCamera == null &&
                findMainCameraAutomatically)
            {
                FindCamera();
            }

            UpdateVisibility(true);

            return;
        }

        if (scanChunksOnEnable)
            ScanChunks();

        if (targetCamera == null &&
            findMainCameraAutomatically)
        {
            FindCamera();
        }

        initialized = false;
        updateTimer = 0f;
    }

    private void OnDisable()
    {
        if (!Application.isPlaying)
            return;

        SetAllChunksVisible();
    }

    private void Update()
    {
        if (!Application.isPlaying)
            return;

        if (targetCamera == null)
        {
            if (findMainCameraAutomatically)
                FindCamera();

            return;
        }

        if (!initialized)
        {
            InitializeCameraState();
            UpdateVisibility(true);
            initialized = true;
            return;
        }

        bool cameraMoved =
            HasCameraMoved();

        if (updateWhenCameraMoves &&
            cameraMoved)
        {
            updateTimer = 0f;
            UpdateVisibility(true);
            return;
        }

        if (updateInterval <= 0f)
        {
            UpdateVisibility(false);
            return;
        }

        updateTimer += Time.deltaTime;

        if (updateTimer >= updateInterval)
        {
            updateTimer = 0f;
            UpdateVisibility(false);
        }
    }

    [ContextMenu("Scan Chunks")]
    public void ScanChunks()
    {
        chunks.Clear();

        Transform[] children =
            GetComponentsInChildren<Transform>(
                true
            );

        foreach (Transform child in children)
        {
            if (child == transform)
                continue;

            if (!child.name.StartsWith(
                "Chunk_",
                System.StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            ChunkData chunk =
                CreateChunkData(child);

            if (chunk != null)
                chunks.Add(chunk);
        }

        initialized = false;

        Debug.Log(
            $"WorldChunkVisibilityManager: Found {chunks.Count} chunks.",
            this
        );
    }

    [ContextMenu("Update Visibility")]
    public void ForceUpdateVisibility()
    {
        if (targetCamera == null &&
            findMainCameraAutomatically)
        {
            FindCamera();
        }

        if (targetCamera == null)
        {
            Debug.LogWarning(
                "WorldChunkVisibilityManager: No camera assigned.",
                this
            );

            return;
        }

        if (chunks.Count == 0)
            ScanChunks();

        UpdateVisibility(true);
    }

    [ContextMenu("Enable All Chunks")]
    public void EnableAllChunks()
    {
        foreach (ChunkData chunk in chunks)
        {
            if (chunk == null ||
                chunk.transform == null)
            {
                continue;
            }

            chunk.transform.gameObject.SetActive(true);
            chunk.visible = true;
        }
    }

    [ContextMenu("Disable All Chunks")]
    public void DisableAllChunks()
    {
        foreach (ChunkData chunk in chunks)
        {
            if (chunk == null ||
                chunk.transform == null)
            {
                continue;
            }

            chunk.transform.gameObject.SetActive(false);
            chunk.visible = false;
        }
    }

    private ChunkData CreateChunkData(
        Transform chunkTransform)
    {
        if (chunkTransform == null)
            return null;

        Renderer[] renderers =
            chunkTransform.GetComponentsInChildren<Renderer>(
                true
            );

        if (renderers == null ||
            renderers.Length == 0)
        {
            return null;
        }

        Bounds bounds =
            renderers[0].bounds;

        for (int i = 1;
             i < renderers.Length;
             i++)
        {
            if (renderers[i] == null)
                continue;

            bounds.Encapsulate(
                renderers[i].bounds
            );
        }

        if (boundsPadding > 0f)
        {
            bounds.Expand(
                boundsPadding * 2f
            );
        }

        return new ChunkData(
            chunkTransform,
            bounds
        );
    }

    private void UpdateVisibility(
        bool force)
    {
        if (targetCamera == null)
            return;

        if (chunks.Count == 0)
            ScanChunks();

        if (useFrustumCulling)
        {
            frustumPlanes =
                GeometryUtility.CalculateFrustumPlanes(
                    targetCamera
                );
        }

        Vector3 cameraPosition =
            targetCamera.transform.position;

        foreach (ChunkData chunk in chunks)
        {
            if (chunk == null ||
                chunk.transform == null)
            {
                continue;
            }

            bool visible = true;

            if (useDistanceCulling)
            {
                visible =
                    IsWithinDistance(
                        chunk.bounds,
                        cameraPosition
                    );
            }

            if (visible &&
                useFrustumCulling)
            {
                visible =
                    GeometryUtility.TestPlanesAABB(
                        frustumPlanes,
                        chunk.bounds
                    );
            }

            if (chunk.visible != visible ||
                force)
            {
                chunk.transform.gameObject.SetActive(
                    visible
                );

                chunk.visible =
                    visible;
            }
        }

        UpdateCameraState();
    }

    private bool IsWithinDistance(
        Bounds bounds,
        Vector3 cameraPosition)
    {
        float distance =
            DistanceToBounds(
                bounds,
                cameraPosition
            );

        return distance <=
               maxChunkDistance +
               distancePadding;
    }

    private float DistanceToBounds(
        Bounds bounds,
        Vector3 point)
    {
        Vector3 closestPoint =
            bounds.ClosestPoint(point);

        return Vector3.Distance(
            point,
            closestPoint
        );
    }

    private bool HasCameraMoved()
    {
        if (targetCamera == null)
            return false;

        if (targetCamera != lastKnownCamera)
            return true;

        Vector3 position =
            targetCamera.transform.position;

        Quaternion rotation =
            targetCamera.transform.rotation;

        return position != lastCameraPosition ||
               rotation != lastCameraRotation;
    }

    private void InitializeCameraState()
    {
        lastKnownCamera =
            targetCamera;

        UpdateCameraState();
    }

    private void UpdateCameraState()
    {
        if (targetCamera == null)
            return;

        lastKnownCamera =
            targetCamera;

        lastCameraPosition =
            targetCamera.transform.position;

        lastCameraRotation =
            targetCamera.transform.rotation;
    }

    private void FindCamera()
    {
        if (Camera.main != null)
        {
            targetCamera =
                Camera.main;

            return;
        }

        Camera[] cameras =
            FindObjectsByType<Camera>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None
            );

        if (cameras.Length > 0)
        {
            targetCamera =
                cameras[0];
        }
    }

    private void SetAllChunksVisible()
    {
        foreach (ChunkData chunk in chunks)
        {
            if (chunk == null ||
                chunk.transform == null)
            {
                continue;
            }

            chunk.transform.gameObject.SetActive(
                true
            );

            chunk.visible = true;
        }
    }

    private void OnDrawGizmos()
    {
        if (!showGizmos)
            return;

        if (chunks.Count == 0)
            ScanChunksForGizmos();

        foreach (ChunkData chunk in chunks)
        {
            if (chunk == null ||
                chunk.transform == null)
            {
                continue;
            }

            if (showOnlyVisibleGizmos &&
                !chunk.visible)
            {
                continue;
            }

            Bounds bounds =
                chunk.bounds;

            Vector3 center =
                bounds.center;

            Vector3 size =
                bounds.size;

            Gizmos.DrawWireCube(
                center,
                size
            );

#if UNITY_EDITOR

            if (showChunkLabels)
            {
                GUIStyle style =
                    new GUIStyle(
                        EditorStyles.boldLabel
                    );

                Handles.Label(
                    new Vector3(
                        center.x,
                        bounds.max.y + gizmoHeight,
                        center.z
                    ),
                    chunk.transform.name,
                    style
                );
            }

#endif
        }

#if UNITY_EDITOR

        if (showFrustum &&
            targetCamera != null)
        {
            DrawCameraFrustum();
        }

#endif
    }

    private void ScanChunksForGizmos()
    {
        chunks.Clear();

        Transform[] children =
            GetComponentsInChildren<Transform>(
                true
            );

        foreach (Transform child in children)
        {
            if (child == transform)
                continue;

            if (!child.name.StartsWith(
                "Chunk_",
                System.StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            ChunkData chunk =
                CreateChunkData(child);

            if (chunk != null)
                chunks.Add(chunk);
        }
    }

#if UNITY_EDITOR

    private void DrawCameraFrustum()
    {
        if (targetCamera == null)
            return;

        float near =
            targetCamera.nearClipPlane;

        float far =
            targetCamera.farClipPlane;

        Vector3[] corners =
            new Vector3[8];

        targetCamera.CalculateFrustumCorners(
            new Rect(
                0f,
                0f,
                1f,
                1f
            ),
            near,
            Camera.MonoOrStereoscopicEye.Mono,
            corners
        );

        Vector3[] nearCorners =
            new Vector3[4];

        for (int i = 0; i < 4; i++)
        {
            nearCorners[i] =
                targetCamera.transform.TransformPoint(
                    corners[i]
                );
        }

        targetCamera.CalculateFrustumCorners(
            new Rect(
                0f,
                0f,
                1f,
                1f
            ),
            far,
            Camera.MonoOrStereoscopicEye.Mono,
            corners
        );

        Vector3[] farCorners =
            new Vector3[4];

        for (int i = 0; i < 4; i++)
        {
            farCorners[i] =
                targetCamera.transform.TransformPoint(
                    corners[i]
                );
        }

        for (int i = 0; i < 4; i++)
        {
            int next =
                (i + 1) % 4;

            Gizmos.DrawLine(
                nearCorners[i],
                nearCorners[next]
            );

            Gizmos.DrawLine(
                farCorners[i],
                farCorners[next]
            );

            Gizmos.DrawLine(
                nearCorners[i],
                farCorners[i]
            );
        }
    }

#endif

    private class ChunkData
    {
        public Transform transform;
        public Bounds bounds;
        public bool visible;

        public ChunkData(
            Transform transform,
            Bounds bounds)
        {
            this.transform = transform;
            this.bounds = bounds;
            this.visible = true;
        }
    }
}
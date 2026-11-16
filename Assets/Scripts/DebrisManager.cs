using UnityEngine;
using System.Collections.Generic;


// ============================================================
// DEBRIS MANAGER
// ============================================================
//
// Converts settled physics debris into combined static meshes.
//
// Debris is grouped by Material.
//
// Example:
//
// DebrisManager
// ├── brokenAssyrianShields_Debris
// └── brokenSkeletonShields_Debris
//
// Once a shard settles:
//
// Physics shard
//      ↓
// Mesh + transform captured
//      ↓
// Combined chunk mesh rebuilt in LateUpdate
//      ↓
// Original shard destroyed
//
// This keeps the hierarchy clean and eliminates unnecessary
// Rigidbody / Collider / GameObject overhead.
// ============================================================

public class DebrisManager : MonoBehaviour
{
    // ============================================================
    // SETTINGS
    // ============================================================

    [Header("Debris Settings")]

    [Tooltip(
        "Maximum number of settled debris pieces retained " +
        "by the manager."
    )]
    [Min(1)]
    [SerializeField]
    private int maximumDebrisPieces = 1000;


    [Tooltip(
        "Whether combined debris casts shadows."
    )]
    [SerializeField]
    private bool castShadows = false;


    [Tooltip(
        "Whether combined debris receives shadows."
    )]
    [SerializeField]
    private bool receiveShadows = true;


    // ============================================================
    // SINGLETON
    // ============================================================

    public static DebrisManager Instance
    {
        get;
        private set;
    }


    // ============================================================
    // DEBRIS ENTRY
    // ============================================================

    private class DebrisEntry
    {
        public Mesh mesh;

        public Matrix4x4 localMatrix;

        public float creationTime;
    }


    // ============================================================
    // MATERIAL GROUP
    // ============================================================

    private class DebrisGroup
    {
        public Material material;
        public Vector2Int cell;
        public bool dirty;

        public GameObject gameObject;

        public MeshFilter meshFilter;

        public MeshRenderer meshRenderer;

        public Mesh combinedMesh;

        public List<DebrisEntry> entries =
            new List<DebrisEntry>();
    }


    // ============================================================
    // GROUPS
    // ============================================================

    private readonly List<DebrisGroup> groups =
        new List<DebrisGroup>();


    // ============================================================
    // TOTAL PIECES
    // ============================================================

    private int totalDebrisPieces;


    public int TotalDebrisPieces =>
        totalDebrisPieces;


    // ============================================================
    // UNITY
    // ============================================================

    private void Awake()
    {
        if (Instance != null &&
            Instance != this)
        {
            Destroy(gameObject);

            return;
        }


        Instance = this;
    }


    // ============================================================
    // ADD DEBRIS
    // ============================================================

    public static void AddDebris(
        Mesh mesh,
        Material material,
        Matrix4x4 worldMatrix)
    {
        if (mesh == null)
            return;


        if (material == null)
            return;


        EnsureInstance();


        Instance.AddDebrisInternal(
            mesh,
            material,
            worldMatrix);
    }


    // ============================================================
    // ENSURE INSTANCE
    // ============================================================

    private static void EnsureInstance()
    {
        if (Instance != null)
            return;


        DebrisManager existing =
            FindFirstObjectByType<DebrisManager>();


        if (existing != null)
        {
            Instance = existing;

            return;
        }


        GameObject managerObject =
            new GameObject(
                "DebrisManager");


        Instance =
            managerObject.AddComponent<DebrisManager>();
    }


    // ============================================================
    // ADD DEBRIS INTERNAL
    // ============================================================

    private void AddDebrisInternal(
        Mesh mesh,
        Material material,
        Matrix4x4 worldMatrix)
    {
        DebrisGroup group =
            GetOrCreateGroup(material, worldMatrix.GetColumn(3));


        // ========================================================
        // CONVERT WORLD SPACE TO GROUP LOCAL SPACE
        // ========================================================

        Matrix4x4 localMatrix =
            group.gameObject.transform.worldToLocalMatrix *
            worldMatrix;


        // ========================================================
        // ADD ENTRY
        // ========================================================

        DebrisEntry entry =
            new DebrisEntry
            {
                mesh = mesh,

                localMatrix = localMatrix,

                creationTime = Time.time
            };


        group.entries.Add(entry);


        totalDebrisPieces++;


        // ========================================================
        // LIMIT
        // ========================================================

        EnforceMaximumDebris();


        // ========================================================
        // Batch all settled pieces into one rebuild per dirty chunk each frame.
        group.dirty = true;
    }


    // ============================================================
    // GET OR CREATE GROUP
    // ============================================================

    private DebrisGroup GetOrCreateGroup(
        Material material, Vector3 position)
    {
        Vector2Int cell = new Vector2Int(Mathf.FloorToInt(position.x / 8f), Mathf.FloorToInt(position.z / 8f));
        foreach (DebrisGroup group in groups)
        {
            if (group.material == material && group.cell == cell && group.entries.Count < 128)
            {
                return group;
            }
        }


        // ========================================================
        // CREATE OBJECT
        // ========================================================

        GameObject groupObject =
            new GameObject(
                material.name +
                "_Debris");


        groupObject.transform.SetParent(
            transform,
            false);


        // ========================================================
        // IMPORTANT
        // ========================================================
        //
        // The group transform remains identity relative to the
        // DebrisManager.
        //
        // World transforms are converted into this local space
        // when debris is added.
        // ========================================================

        groupObject.transform.localPosition =
            Vector3.zero;


        groupObject.transform.localRotation =
            Quaternion.identity;


        groupObject.transform.localScale =
            Vector3.one;


        MeshFilter meshFilter =
            groupObject.AddComponent<MeshFilter>();


        MeshRenderer meshRenderer =
            groupObject.AddComponent<MeshRenderer>();


        meshRenderer.sharedMaterial =
            material;


        meshRenderer.shadowCastingMode =
            castShadows
                ? UnityEngine.Rendering.ShadowCastingMode.On
                : UnityEngine.Rendering.ShadowCastingMode.Off;


        meshRenderer.receiveShadows =
            receiveShadows;


        DebrisGroup newGroup =
            new DebrisGroup
            {
                material = material,
                cell = cell,

                gameObject = groupObject,

                meshFilter = meshFilter,

                meshRenderer = meshRenderer,

                combinedMesh = null
            };


        groups.Add(
            newGroup);


        return newGroup;
    }


    // ============================================================
    // REBUILD GROUP
    // ============================================================

    private void RebuildGroup(
        DebrisGroup group)
    {
        if (group == null)
            return;


        // ========================================================
        // EMPTY GROUP
        // ========================================================

        if (group.entries.Count == 0)
        {
            group.meshFilter.sharedMesh =
                null;

            return;
        }


        // ========================================================
        // COMBINE INSTANCES
        // ========================================================

        CombineInstance[] combineInstances =
            new CombineInstance[
                group.entries.Count];


        for (int i = 0;
             i < group.entries.Count;
             i++)
        {
            DebrisEntry entry =
                group.entries[i];


            combineInstances[i] =
                new CombineInstance
                {
                    mesh =
                        entry.mesh,

                    subMeshIndex = 0,

                    transform =
                        entry.localMatrix
                };
        }


        // ========================================================
        // CREATE MESH
        // ========================================================

        Mesh newMesh =
            new Mesh();


        newMesh.name =
            group.material.name +
            "_CombinedDebris";


        // ========================================================
        // LARGE MESH SUPPORT
        // ========================================================

        newMesh.indexFormat =
            UnityEngine.Rendering.IndexFormat.UInt32;


        // ========================================================
        // COMBINE
        // ========================================================

        newMesh.CombineMeshes(
            combineInstances,
            true,
            true,
            false);


        newMesh.RecalculateBounds();


        // ========================================================
        // ASSIGN
        // ========================================================

        Mesh oldMesh =
            group.combinedMesh;


        group.combinedMesh =
            newMesh;


        group.meshFilter.sharedMesh =
            newMesh;


        // ========================================================
        // DELETE OLD COMBINED MESH
        // ========================================================

        if (oldMesh != null)
        {
            Destroy(oldMesh);
        }
    }


    // ============================================================
    // MAXIMUM DEBRIS
    // ============================================================

    private void EnforceMaximumDebris()
    {
        while (totalDebrisPieces >
               maximumDebrisPieces)
        {
            DebrisGroup oldestGroup =
                null;


            int oldestIndex =
                -1;


            float oldestTime =
                float.MaxValue;


            // ====================================================
            // FIND OLDEST
            // ====================================================

            foreach (DebrisGroup group in groups)
            {
                if (group == null)
                    continue;


                // Entries are appended in time order, so only each chunk's head can be oldest.
                if (group.entries.Count > 0 && group.entries[0].creationTime < oldestTime)
                {
                    oldestTime = group.entries[0].creationTime;
                    oldestGroup = group;
                    oldestIndex = 0;
                }
            }
            // ====================================================
            // NOTHING FOUND
            // ====================================================

            if (oldestGroup == null ||
                oldestIndex < 0)
            {
                return;
            }


            // ====================================================
            // REMOVE
            // ====================================================

            oldestGroup.entries.RemoveAt(
                oldestIndex);


            totalDebrisPieces--;


            // ====================================================
            // REBUILD AFFECTED GROUP
            // ====================================================

            oldestGroup.dirty = true;
        }
    }


    // ============================================================
    // CLEAR ALL DEBRIS
    // ============================================================

    public void ClearAllDebris()
    {
        foreach (DebrisGroup group in groups)
        {
            if (group == null)
                continue;


            if (group.combinedMesh != null)
            {
                Destroy(
                    group.combinedMesh);

                group.combinedMesh = null;
            }


            if (group.gameObject != null)
            {
                Destroy(
                    group.gameObject);
            }
        }


        groups.Clear();


        totalDebrisPieces = 0;
    }


    // ============================================================
    // ON DESTROY
    // ============================================================

    private void LateUpdate()
    {
        for (int i = groups.Count - 1; i >= 0; i--)
        {
            DebrisGroup group = groups[i];
            if (group.entries.Count == 0)
            {
                if (group.combinedMesh != null) Destroy(group.combinedMesh);
                Destroy(group.gameObject);
                groups.RemoveAt(i);
            }
            else if (group.dirty)
            {
                RebuildGroup(group);
                group.dirty = false;
            }
        }
    }

    private void OnDestroy()
    {
        ClearAllDebris();
        if (Instance == this)
        {
            Instance = null;
        }
    }
}
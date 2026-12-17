using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

public class SkeletonSeaFXMain : MonoBehaviour
{
    // =================================================
    // SKELETON
    // =================================================

    [Header("References")]
    [SerializeField]
    private SkinnedMeshRenderer goldSeaMesh;
    [Header("Terrain Border")]
    [SerializeField] private Terrain spawnTerrain;
    [SerializeField] private WorldMinimap spawnBounds;
    [SerializeField, Min(.6f)] private float borderHalfWidth = 8f;
    [SerializeField] private Vector2 terrainHeightRange = new Vector2(-3f, -1f);
    [SerializeField, Min(1)] private int terrainSkeletonCount = 24;
    [SerializeField] private float terrainWorldHeight = -.75f;
    [SerializeField, Min(0f)] private float terrainDriftSpeed = .22f;

    private Transform SurfaceTransform => goldSeaMesh != null ? goldSeaMesh.transform : spawnTerrain.transform;
    private Bounds sampledBounds;
    private float nextBorderRebuildTime;

    [Serializable]
    private class SkeletonMeshVariant
    {
        // =================================================
        // MESH
        // =================================================

        [Header("Mesh")]
        public Mesh mesh;

        [Range(0f, 100f)]
        public float spawnChance = 100f;


        // =================================================
        // MATERIAL
        // =================================================

        [Header("Material")]
        public Material material;


        // =================================================
        // PLANE
        // =================================================

        [Header("Plane")]
        public Mesh planeMesh;

        public Material planeMaterial;


        // =================================================
        // MOVEMENT
        // =================================================

        [Header("Movement")]
        public float bottomOffset = -1.5f;

        public float topOffset = 1.5f;

        public AnimationCurve movementCurve =
            new AnimationCurve(
                new Keyframe(0f, 0f),
                new Keyframe(0.3f, 1f),
                new Keyframe(0.65f, 1f),
                new Keyframe(1f, 0f)
            );

        // =================================================
        // PLANE ANIMATION
        // =================================================

        [Header("Plane Animation")]

        [Range(0f, 1f)]
        public float planeLeadTime = 0.3f;
        public Vector2 planeHeightRange =
            new Vector2(0f, 1f);

        public AnimationCurve planeHeightCurve =
            new AnimationCurve(
                new Keyframe(0f, 0f),
                new Keyframe(0.5f, 1f),
                new Keyframe(1f, 0f)
            );


        public Vector2 planeScaleRange =
            new Vector2(0.5f, 1f);

        public AnimationCurve planeScaleCurve =
            new AnimationCurve(
                new Keyframe(0f, 0f),
                new Keyframe(0.5f, 1f),
                new Keyframe(1f, 0f)
            );

        // =================================================
        // REACHING MOTION
        // =================================================

        [Header("Reaching Motion")]
        public float reachRotationAmount = 15f;

        public float reachRotationSpeed = 1f;

        public AnimationCurve reachStrengthCurve =
            new AnimationCurve(
                new Keyframe(0f, 0.15f),
                new Keyframe(0.25f, 0.5f),
                new Keyframe(0.45f, 1f),
                new Keyframe(0.7f, 0.35f),
                new Keyframe(1f, 0.15f)
            );
    }

    [SerializeField]
    private SkeletonMeshVariant[] skeletonMeshVariants;

    // =================================================
    // TARGET SURFACE
    // =================================================


    private int blendShapeIndex = 0;
    private float minimumSpawnDistance = 0.6f;
    private int spawnPositionAttempts = 20;

    private Vector3 rotationOffset = new Vector3(-90, 180, 0);


    // =================================================
    // SPAWN POINTS
    // =================================================

    [Header("Skinned Surface Spawning")]
    [SerializeField] private Transform skinnedSpawnPoint;
    [SerializeField, Min(1)] private int skinnedSkeletonCount = 30;
    private float reachRotationRandomness = 1f;


    [Header("Animation")]

    [Tooltip("How much the animation duration can vary.")]
    [SerializeField]
    private Vector2 animationDurationRange =
        new Vector2(2.5f, 3.5f);

    private float randomZRotationRange = 360;



    private float meshBakeRate = 30f;


    private Matrix4x4[] instanceMatrices;
    private Matrix4x4[] planeInstanceMatrices;
    private float[] planeSeeds;
    private MaterialPropertyBlock planeProperties;
    private MaterialPropertyBlock terrainProperties;
    private float[] terrainOpacities;
    private static readonly int InstanceOpacityID = Shader.PropertyToID("_InstanceOpacity");


    // =================================================
    // INTERNAL
    // =================================================

    private int skeletonsCreatedPerFrame = 500;

    private int skeletonCreationIndex;

    private bool creatingSkeletons;




    private static readonly int ArmsSeedID =
    Shader.PropertyToID("_ArmsSeed");

    private Mesh bakedMesh;

    private readonly List<Vector3> bakedVertices =
        new List<Vector3>();

    private readonly List<Vector3> bakedNormals =
        new List<Vector3>();

    private float meshBakeTimer;

    private float lastBlendShapeWeight;

    private float blendShapeChangeThreshold = 0.01f;


    // =================================================
    // SKELETON DATA
    // =================================================

    private class SkeletonInstance
    {
        public int vertexIndex;

        public int meshVariantIndex;

        public Vector3 position;
        public Quaternion rotation;
        public Vector3 scale;


        // =================================================
        // PLANE
        // =================================================

        public Vector3 planePosition;
        public Quaternion planeRotation;
        public Vector3 planeScale;

        public Vector3 bottomPosition;
        public Vector3 topPosition;

        public float animationTime;
        public float opacity;

        public float randomSeed;

        public float animationDuration;
        public float randomZRotation;

    }


    // =================================================
    // SPAWN POINT DATA
    // =================================================

    private SkeletonInstance[] skeletons;
    private readonly List<int> spawnVertexIndices = new();
    // =================================================
    // INITIALIZATION
    // =================================================

    private void Start()
    {
        if (skeletonMeshVariants == null ||
            skeletonMeshVariants.Length == 0)
        {
            Debug.LogError(
                $"{name}: No Skeleton Mesh Variants assigned."
            );

            enabled = false;
            return;
        }

        bool hasValidMeshVariant = false;

        for (int i = 0;
             i < skeletonMeshVariants.Length;
             i++)
        {
            SkeletonMeshVariant variant =
                skeletonMeshVariants[i];

            if (variant == null)
                continue;

            if (variant.mesh == null)
                continue;

            if (variant.material == null)
            {
                Debug.LogWarning(
                    $"{name}: Skeleton Mesh Variant {i} " +
                    $"has a mesh but no material."
                );

                continue;
            }

            hasValidMeshVariant = true;
            break;
        }

        if (!hasValidMeshVariant)
        {
            Debug.LogError(
                $"{name}: Skeleton Mesh Variants " +
                $"contains no valid mesh/material pairs."
            );

            enabled = false;
            return;
        }

        for (int i = 0;
             i < skeletonMeshVariants.Length;
             i++)
        {
            SkeletonMeshVariant variant =
                skeletonMeshVariants[i];

            if (variant == null ||
                variant.material == null ||
                !variant.material.HasProperty(ArmsSeedID))
            {
                continue;
            }

            variant.material.SetFloat(
                ArmsSeedID,
                Random.value
            );
        }


        if (goldSeaMesh != null && skinnedSpawnPoint == null)
        {
            Debug.LogError($"{name}: Assign a spawn point for the skinned surface.", this);
            enabled = false;
            return;
        }
        if (goldSeaMesh != null && goldSeaMesh.sharedMesh != null)
        {
            bakedMesh = new Mesh { name = "MidasGoldFX_BakedMesh" };
            goldSeaMesh.BakeMesh(bakedMesh);
            bakedMesh.GetVertices(bakedVertices);
            bakedMesh.GetNormals(bakedNormals);
            if (blendShapeIndex >= 0 && blendShapeIndex < goldSeaMesh.sharedMesh.blendShapeCount)
                lastBlendShapeWeight = goldSeaMesh.GetBlendShapeWeight(blendShapeIndex);
        }
        else if (goldSeaMesh == null && spawnTerrain != null && spawnTerrain.terrainData != null && spawnBounds != null)
        {
            RebuildTerrainBorder(spawnBounds.CaptureBounds);
        }
        else
        {
            Debug.LogError($"{name}: Assign a skinned sea mesh, or a terrain and minimap bounds.", this);
            enabled = false;
            return;
        }

        if (goldSeaMesh != null && bakedVertices.Count == 0)
        {
            Debug.LogWarning($"{name}: The spawn areas did not intersect the surface.", this);
            enabled = false;
            return;
        }

        // -------------------------------------------------
        // BUILD SPAWN POINT VERTEX POOLS
        // -------------------------------------------------

        if (goldSeaMesh != null)
            BuildSkinnedSpawnPool();

        // -------------------------------------------------
        // CREATE SKELETON ARRAY
        // -------------------------------------------------

        CreateSkeletonArray();


        // -------------------------------------------------
        // CREATE INSTANCE MATRIX ARRAY
        // -------------------------------------------------

        instanceMatrices =
            new Matrix4x4[
                skeletons.Length
            ];

        planeInstanceMatrices =
            new Matrix4x4[
                skeletons.Length
            ];


        // -------------------------------------------------
        // BEGIN ASYNC CREATION
        // -------------------------------------------------

        planeSeeds = new float[skeletons.Length];
        planeProperties = new MaterialPropertyBlock();
        if (goldSeaMesh == null)
        {
            terrainProperties = new MaterialPropertyBlock();
            terrainOpacities = new float[skeletons.Length];
        }
        skeletonCreationIndex = 0;
        creatingSkeletons = true;
    }


    // =================================================
    // UPDATE
    // =================================================

    private SkeletonMeshVariant GetMeshVariant(
    SkeletonInstance skeleton)
    {
        if (skeleton == null)
            return null;

        if (skeleton.meshVariantIndex < 0 ||
            skeleton.meshVariantIndex >=
            skeletonMeshVariants.Length)
        {
            return null;
        }

        return skeletonMeshVariants[
            skeleton.meshVariantIndex
        ];
    }

    private void Update()
    {
        if (goldSeaMesh == null && Time.unscaledTime >= nextBorderRebuildTime)
        {
            nextBorderRebuildTime = Time.unscaledTime + .25f;
            Bounds bounds = spawnBounds.CaptureBounds;
            if (bounds != sampledBounds)
                RebuildTerrainBorder(bounds);
        }

        CreateSkeletonsOverTime();

        UpdateBakedMesh();

        UpdateSkeletons();

        DrawSkeletons();
    }

    private void RebuildTerrainBorder(Bounds bounds)
    {
        const float spacing = .6f;
        sampledBounds = bounds;
        bakedVertices.Clear();
        bakedNormals.Clear();
        spawnVertexIndices.Clear();
        TerrainData data = spawnTerrain.terrainData;
        Vector3 origin = spawnTerrain.GetPosition();
        Vector3 size = data.size;
        float inner = Mathf.Max(0f, bounds.extents.x - borderHalfWidth);
        float outer = bounds.extents.x + borderHalfWidth;
        float minX = Mathf.Max(bounds.center.x - outer, origin.x);
        float maxX = Mathf.Min(bounds.center.x + outer, origin.x + size.x);
        float minZ = Mathf.Max(bounds.center.z - outer, origin.z);
        float maxZ = Mathf.Min(bounds.center.z + outer, origin.z + size.z);
        float lowest = Mathf.Min(terrainHeightRange.x, terrainHeightRange.y);
        float highest = Mathf.Max(terrainHeightRange.x, terrainHeightRange.y);
        int holesResolution = data.holesResolution;
        for (float x = minX; x <= maxX; x += spacing)
        {
            for (float z = minZ; z <= maxZ; z += spacing)
            {
                float squareDistance = Mathf.Max(Mathf.Abs(x - bounds.center.x), Mathf.Abs(z - bounds.center.z));
                if (squareDistance < inner)
                    continue;

                float u = Mathf.Clamp01((x - origin.x) / size.x);
                float v = Mathf.Clamp01((z - origin.z) / size.z);
                float height = origin.y + data.GetInterpolatedHeight(u, v);
                if (height < lowest || height > highest)
                    continue;

                if (data.IsHole(Mathf.Min((int)(u * holesResolution), holesResolution - 1),
                        Mathf.Min((int)(v * holesResolution), holesResolution - 1)))
                    continue;

                spawnVertexIndices.Add(bakedVertices.Count);
                bakedVertices.Add(new Vector3(x - origin.x, height - origin.y, z - origin.z));
            }
        }

        if (skeletons == null)
            return;

        foreach (SkeletonInstance skeleton in skeletons)
        {
            if (skeleton != null)
                skeleton.vertexIndex = -1;
        }
        foreach (SkeletonInstance skeleton in skeletons)
        {
            if (skeleton != null)
            {
                skeleton.animationTime = Random.Range(-3f, 0f);
                AssignNewVertex(skeleton);
            }
        }
    }

    private bool UpdateBakedMesh()
    {
        if (goldSeaMesh == null)
            return false;


        // -------------------------------------------------
        // CHECK BLENDSHAPE
        // -------------------------------------------------

        if (blendShapeIndex < 0 ||
            blendShapeIndex >=
            goldSeaMesh.sharedMesh.blendShapeCount)
        {
            return false;
        }


        float currentBlendShapeWeight =
            goldSeaMesh.GetBlendShapeWeight(
                blendShapeIndex
            );


        float blendShapeDifference =
            Mathf.Abs(
                currentBlendShapeWeight -
                lastBlendShapeWeight
            );


        // -------------------------------------------------
        // NOTHING CHANGED
        // -------------------------------------------------

        if (blendShapeDifference <
            blendShapeChangeThreshold)
        {
            return false;
        }


        // -------------------------------------------------
        // UPDATE TIMER
        // -------------------------------------------------

        meshBakeTimer +=
            Time.deltaTime;


        float bakeInterval =
            1f /
            Mathf.Max(
                meshBakeRate,
                0.01f
            );


        if (meshBakeTimer < bakeInterval)
            return false;


        meshBakeTimer -=
            bakeInterval;


        // -------------------------------------------------
        // BAKE
        // -------------------------------------------------

        goldSeaMesh.BakeMesh(
            bakedMesh
        );

        bakedMesh.GetVertices(
            bakedVertices
        );

        bakedMesh.GetNormals(
            bakedNormals
        );


        // -------------------------------------------------
        // REMEMBER NEW BLENDSHAPE VALUE
        // -------------------------------------------------

        lastBlendShapeWeight =
            currentBlendShapeWeight;


        return true;
    }


    // =================================================
    // BUILD SPAWN POINT POOLS
    // =================================================

    // =================================================
    // BUILD SPAWN POINT POOLS
    // =================================================


    // =================================================
    // BUILD SPAWN POINT POOLS
    // =================================================

    private void BuildSkinnedSpawnPool()
    {
        spawnVertexIndices.Clear();
        Vector3 center = skinnedSpawnPoint.position;
        float radius = skinnedSpawnPoint.lossyScale.x;
        float radiusSquared = radius * radius;
        for (int i = 0; i < bakedVertices.Count; i++)
        {
            Vector3 position = SurfaceTransform.TransformPoint(bakedVertices[i]);
            if ((position - center).sqrMagnitude <= radiusSquared)
                spawnVertexIndices.Add(i);
        }

        if (spawnVertexIndices.Count == 0)
            Debug.LogWarning($"{name}: The skinned spawn area has no vertices.", this);
    }

    private int GetRandomSpawnVertex(SkeletonInstance ignoreSkeleton = null)
    {
        if (spawnVertexIndices.Count == 0)
            return -1;
        int attempts =
            Mathf.Min(
                spawnPositionAttempts,
                spawnVertexIndices.Count
            );

        for (int attempt = 0; attempt < attempts; attempt++)
        {
            int randomIndex =
                Random.Range(
                    0,
                    spawnVertexIndices.Count
                );

            int candidateVertex =
                spawnVertexIndices[randomIndex];

            Vector3 candidatePosition =
                SurfaceTransform.TransformPoint(
                    bakedVertices[candidateVertex]
                );

            bool tooClose = false;

            // ---------------------------------------------
            // CHECK AGAINST OTHER SKELETONS
            // ---------------------------------------------

            if (skeletons != null)
            {
                for (int i = 0; i < skeletons.Length; i++)
                {
                    SkeletonInstance other =
                        skeletons[i];

                    if (other == null)
                    {
                        continue;
                    }

                    // Don't compare against ourselves.
                    if (other == ignoreSkeleton)
                        continue;

                    if (other.vertexIndex < 0 ||
                        other.vertexIndex >= bakedVertices.Count)
                    {
                        continue;
                    }

                    Vector3 otherPosition =
                        SurfaceTransform.TransformPoint(
                            bakedVertices[other.vertexIndex]
                        );

                    float distance =
                        Vector3.Distance(
                            candidatePosition,
                            otherPosition
                        );

                    if (distance < minimumSpawnDistance)
                    {
                        tooClose = true;
                        break;
                    }
                }
            }

            if (!tooClose)
            {
                return candidateVertex;
            }
        }

        // ---------------------------------------------
        // NO VALID POSITION FOUND
        // ---------------------------------------------

        return -1;
    }


    // =================================================
    // ASSIGN NEW VERTEX
    // =================================================

    private void AssignNewVertex(
        SkeletonInstance skeleton)
    {
        int newVertex = GetRandomSpawnVertex(skeleton);

        if (newVertex < 0)
            return;

        skeleton.vertexIndex =
            newVertex;
    }


    // =================================================
    // GET VERTEX WORLD NORMAL
    // =================================================

    private Vector3 GetVertexWorldNormal(
        SkeletonInstance skeleton)
    {
        if (skeleton.vertexIndex < 0 ||
            skeleton.vertexIndex >=
            bakedNormals.Count)
        {
            return Vector3.up;
        }


        Vector3 localNormal =
            bakedNormals[
                skeleton.vertexIndex
            ];


        Vector3 worldNormal =
            SurfaceTransform.TransformDirection(
                localNormal
            );


        return worldNormal.normalized;
    }


    // =================================================
    // CREATE SKELETONS
    // =================================================

    // =================================================
    // CREATE SKELETON ARRAY
    // =================================================

    private void CreateSkeletonArray()
    {
        int maximumSkeletonCount = Mathf.Max(1, goldSeaMesh == null ? terrainSkeletonCount : skinnedSkeletonCount);

        skeletons =
            new SkeletonInstance[
                maximumSkeletonCount
            ];
    }


    // =================================================
    // CREATE SKELETONS OVER TIME
    // =================================================

    private void CreateSkeletonsOverTime()
    {
        if (!creatingSkeletons)
            return;

        int createdThisFrame = 0;

        while (
            skeletonCreationIndex < skeletons.Length &&
            createdThisFrame < skeletonsCreatedPerFrame
        )
        {
            CreateSkeleton(
                skeletonCreationIndex
            );

            skeletonCreationIndex++;
            createdThisFrame++;
        }


        // -------------------------------------------------
        // FINISHED
        // -------------------------------------------------

        if (skeletonCreationIndex >= skeletons.Length)
        {
            creatingSkeletons = false;

            Debug.Log(
                $"{name}: Finished creating " +
                $"{skeletons.Length} skeletons."
            );
        }
    }


    // =================================================
    // CREATE SINGLE SKELETON
    // =================================================

    private int GetRandomMeshVariant()
    {
        if (skeletonMeshVariants == null ||
            skeletonMeshVariants.Length == 0)
        {
            return -1;
        }

        float totalWeight = 0f;

        for (int i = 0;
             i < skeletonMeshVariants.Length;
             i++)
        {
            if (skeletonMeshVariants[i] == null ||
                skeletonMeshVariants[i].mesh == null)
            {
                continue;
            }

            totalWeight +=
                Mathf.Max(
                    0f,
                    skeletonMeshVariants[i].spawnChance
                );
        }

        if (totalWeight <= 0f)
            return -1;


        float roll =
            Random.Range(
                0f,
                totalWeight
            );


        for (int i = 0;
             i < skeletonMeshVariants.Length;
             i++)
        {
            SkeletonMeshVariant variant =
                skeletonMeshVariants[i];

            if (variant == null ||
                variant.mesh == null)
            {
                continue;
            }

            float weight =
                Mathf.Max(
                    0f,
                    variant.spawnChance
                );

            roll -= weight;

            if (roll <= 0f)
                return i;
        }


        // Fallback
        for (int i = skeletonMeshVariants.Length - 1;
             i >= 0;
             i--)
        {
            if (skeletonMeshVariants[i] != null &&
                skeletonMeshVariants[i].mesh != null)
            {
                return i;
            }
        }

        return -1;
    }

    private void CreateSkeleton(int index)
    {
        SkeletonInstance skeleton =
            new SkeletonInstance();

        skeleton.meshVariantIndex =
    GetRandomMeshVariant();

        skeleton.position =
            Vector3.zero;

        skeleton.rotation =
            Quaternion.identity;

        skeleton.scale =
            Vector3.one;

        skeleton.animationDuration =
            Random.Range(
                animationDurationRange.x,
                animationDurationRange.y
            );

        skeleton.animationTime =
            goldSeaMesh == null ? Random.Range(-3f, 0f) : Random.Range(0f, skeleton.animationDuration);

        skeleton.randomSeed =
            Random.value;

        skeleton.randomZRotation =
            Random.Range(
                -randomZRotationRange,
                randomZRotationRange
            );


        // -------------------------------------------------
        // ASSIGN SPAWN VERTEX
        // -------------------------------------------------

        skeleton.vertexIndex = GetRandomSpawnVertex();

        skeletons[index] =
            skeleton;
    }

    // =================================================
    // UPDATE SKELETONS
    // =================================================

    private void UpdateSkeletons()
    {
        if (skeletons == null)
            return;


        if (bakedVertices.Count == 0)
            return;


        for (int i = 0;
             i < skeletons.Length;
             i++)
        {
            SkeletonInstance skeleton =
                skeletons[i];


            if (skeleton == null)
            {
                continue;
            }


            // -------------------------------------------------
            // ADVANCE ANIMATION
            // -------------------------------------------------

            skeleton.animationTime +=
                Time.deltaTime;


            // -------------------------------------------------
            // FINISHED CYCLE
            // -------------------------------------------------

            if (skeleton.animationTime >
                skeleton.animationDuration)
            {
                skeleton.animationTime -=
                    skeleton.animationDuration;
                if (goldSeaMesh == null)
                    skeleton.animationTime = 0f;

                AssignNewVertex(skeleton);

                // -------------------------------------------------
                // NEW CYCLE RANDOMIZATION
                // -------------------------------------------------

                skeleton.randomZRotation =
                    Random.Range(
                        -randomZRotationRange,
                        randomZRotationRange
                    );

                skeleton.animationDuration =
                    Random.Range(
                        animationDurationRange.x,
                        animationDurationRange.y
                    );
            }

            // -------------------------------------------------
            // NORMALIZED TIME
            // -------------------------------------------------

            float normalizedTime =
                skeleton.animationTime /
                skeleton.animationDuration;

            if (goldSeaMesh == null)
            {
                UpdateTerrainSkeleton(skeleton, normalizedTime);
                continue;
            }


            // -------------------------------------------------
            // MOVEMENT CURVE
            // -------------------------------------------------

            SkeletonMeshVariant variant =
                GetMeshVariant(skeleton);

            if (variant == null)
                continue;

            float skeletonNormalizedTime =
                Mathf.InverseLerp(
                    variant.planeLeadTime,
                    1f,
                    normalizedTime
                );

            float curveValue =
                variant.movementCurve.Evaluate(
                    skeletonNormalizedTime
                );


            // -------------------------------------------------
            // GET CURRENT VERTEX POSITION
            // -------------------------------------------------

            Vector3 vertexPosition =
                GetVertexWorldPosition(
                    skeleton
                );


            // -------------------------------------------------
            // GET SURFACE NORMAL
            // -------------------------------------------------

            Vector3 surfaceNormal =
                GetVertexWorldNormal(
                    skeleton
                );


            Quaternion surfaceRotation =
                Quaternion.FromToRotation(
                    Vector3.up,
                    surfaceNormal
                );


            // -------------------------------------------------
            // REACHING MOTION
            // -------------------------------------------------

            Quaternion reachRotation =
                GetReachRotation(
                    skeleton
                );


            // -------------------------------------------------
            // RANDOM FACING
            // -------------------------------------------------

            Quaternion randomFacing =
                Quaternion.Euler(
                    0f,
                    0f,
                    skeleton.randomZRotation
                );


            // -------------------------------------------------
            // FINAL ROTATION
            // -------------------------------------------------

            skeleton.rotation =
                surfaceRotation *
                Quaternion.Euler(
                    rotationOffset
                ) *
                randomFacing *
                reachRotation;


            // -------------------------------------------------
            // BOTTOM / TOP POSITIONS
            // -------------------------------------------------

            skeleton.bottomPosition =
                vertexPosition +
                surfaceNormal *
                variant.bottomOffset;


            skeleton.topPosition =
                vertexPosition +
                surfaceNormal *
                variant.topOffset;


            // -------------------------------------------------
            // MOVE SKELETON
            // -------------------------------------------------

            skeleton.position =
                Vector3.Lerp(
                    skeleton.bottomPosition,
                    skeleton.topPosition,
                    curveValue
                );

            // -------------------------------------------------
            // PLANE TRANSFORM
            // -------------------------------------------------

            // -------------------------------------------------
            // PLANE ANIMATION
            // -------------------------------------------------

            float planeHeight =
                variant.planeHeightCurve.Evaluate(
                    normalizedTime
                );

            float planeHeightOffset =
                Mathf.Lerp(
                    variant.planeHeightRange.x,
                    variant.planeHeightRange.y,
                    planeHeight
                );


            // -------------------------------------------------
            // PLANE POSITION
            // -------------------------------------------------

            skeleton.planePosition =
                vertexPosition +
                surfaceNormal *
                planeHeightOffset;


            // -------------------------------------------------
            // PLANE ROTATION
            // -------------------------------------------------

            skeleton.planeRotation =
                surfaceRotation;


            // -------------------------------------------------
            // PLANE SCALE
            // -------------------------------------------------

            float planeScaleValue =
                variant.planeScaleCurve.Evaluate(
                    normalizedTime
                );

            float planeScale =
                Mathf.Lerp(
                    variant.planeScaleRange.x,
                    variant.planeScaleRange.y,
                    planeScaleValue
                );

            skeleton.planeScale =
                skeleton.scale *
                planeScale;
        }
    }

    // =================================================
    // GET VERTEX WORLD POSITION
    // =================================================

    private void UpdateTerrainSkeleton(SkeletonInstance skeleton, float normalizedTime)
    {
        float fadeIn = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, .2f, normalizedTime));
        float fadeOut = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(.4f, 1f, normalizedTime));
        const float peakOpacity = .5f;
        skeleton.opacity = peakOpacity * fadeIn * fadeOut;
        if (skeleton.opacity <= 0f || skeleton.vertexIndex < 0)
            return;

        Quaternion heading = Quaternion.Euler(0f, skeleton.randomZRotation, 0f);
        float time = Mathf.Max(0f, skeleton.animationTime);
        const float swayFrequency = 1.4f;
        float phase = time * swayFrequency + skeleton.randomSeed * Mathf.PI * 2f;
        float swayRadius = Mathf.Min(.08f, terrainDriftSpeed * .075f);
        Vector3 origin = GetVertexWorldPosition(skeleton);
        origin.y = terrainWorldHeight;
        skeleton.position = origin + heading * new Vector3(Mathf.Sin(phase) * swayRadius, 0f, time * terrainDriftSpeed);

        Vector3 travelDirection = heading * new Vector3(Mathf.Cos(phase) * swayFrequency * swayRadius,
            0f, terrainDriftSpeed);
        Quaternion facing = travelDirection.sqrMagnitude > .000001f
            ? Quaternion.LookRotation(travelDirection, Vector3.up)
            : heading;
        skeleton.rotation = facing * Quaternion.Euler(rotationOffset);
    }

    private Vector3 GetVertexWorldPosition(
        SkeletonInstance skeleton)
    {
        if (skeleton.vertexIndex < 0 ||
            skeleton.vertexIndex >=
            bakedVertices.Count)
        {
            return transform.position;
        }


        Vector3 localPosition =
            bakedVertices[
                skeleton.vertexIndex
            ];


        return SurfaceTransform.TransformPoint(
            localPosition
        );
    }


    // =================================================
    // DRAW SKELETONS
    // =================================================


    // =================================================
    // DRAW SKELETONS
    // =================================================

    private void DrawSkeletons()
    {
        if (skeletons == null ||
            skeletons.Length == 0)
        {
            return;
        }

        if (skeletonMeshVariants == null ||
            skeletonMeshVariants.Length == 0)
        {
            return;
        }


        // =================================================
        // DRAW SKELETONS
        // =================================================

        for (int variantIndex = 0;
             variantIndex < skeletonMeshVariants.Length;
             variantIndex++)
        {
            SkeletonMeshVariant variant =
                skeletonMeshVariants[variantIndex];

            if (variant == null ||
                variant.mesh == null ||
                variant.material == null)
            {
                continue;
            }

            int matrixCount = 0;


            // -------------------------------------------------
            // BUILD SKELETON MATRICES
            // -------------------------------------------------

            for (int i = 0;
                 i < skeletons.Length;
                 i++)
            {
                SkeletonInstance skeleton =
                    skeletons[i];

                if (skeleton == null || skeleton.vertexIndex < 0)
                {
                    continue;
                }

                if (skeleton.meshVariantIndex !=
                    variantIndex)
                {
                    continue;
                }

                if (terrainOpacities != null)
                {
                    if (skeleton.opacity <= 0f)
                        continue;

                    terrainOpacities[matrixCount] = skeleton.opacity;
                }

                instanceMatrices[matrixCount] =
                    Matrix4x4.TRS(
                        skeleton.position,
                        skeleton.rotation,
                        skeleton.scale
                    );

                matrixCount++;
            }


            if (matrixCount > 0)
            {
                RenderParams renderParams =
                    new RenderParams(
                        variant.material
                    );

                renderParams.layer = gameObject.layer;
                if (terrainProperties != null)
                {
                    terrainProperties.SetFloatArray(InstanceOpacityID, terrainOpacities);
                    renderParams.matProps = terrainProperties;
                }

                Graphics.RenderMeshInstanced(
                    renderParams,
                    variant.mesh,
                    0,
                    instanceMatrices,
                    matrixCount
                );
            }


            // =================================================
            // DRAW PLANES
            // =================================================

            if (variant.planeMesh == null ||
                variant.planeMaterial == null)
            {
                continue;
            }

            int planeMatrixCount = 0;

            // -------------------------------------------------
            // BUILD PLANE MATRICES
            // -------------------------------------------------

            for (int i = 0;
                 i < skeletons.Length;
                 i++)
            {
                SkeletonInstance skeleton =
                    skeletons[i];

                if (skeleton == null || skeleton.vertexIndex < 0)
                {
                    continue;
                }

                if (skeleton.meshVariantIndex !=
                    variantIndex)
                {
                    continue;
                }


                planeInstanceMatrices[
                    planeMatrixCount
                ] =
                    Matrix4x4.TRS(
                        skeleton.planePosition,
                        skeleton.planeRotation,
                        skeleton.planeScale
                    );

                planeSeeds[
                    planeMatrixCount
                ] =
                    skeleton.randomSeed;

                planeMatrixCount++;
            }


            if (planeMatrixCount == 0)
                continue;


            // -------------------------------------------------
            // GPU INSTANCED PLANE DRAW
            // -------------------------------------------------
            planeProperties.SetFloatArray(
                "_Seed",
                planeSeeds
            );

            RenderParams planeRenderParams =
                new RenderParams(
                    variant.planeMaterial
                );

            planeRenderParams.layer = gameObject.layer;
            planeRenderParams.matProps = planeProperties;

            Graphics.RenderMeshInstanced(
                planeRenderParams,
                variant.planeMesh,
                0,
                planeInstanceMatrices,
                planeMatrixCount
            );
        }
    }

    // =================================================
    // REACHING ROTATION
    // =================================================

    private Quaternion GetReachRotation(
        SkeletonInstance skeleton)
    {
        SkeletonMeshVariant variant =
            GetMeshVariant(skeleton);

        if (variant == null)
            return Quaternion.identity;


        float normalizedTime =
            skeleton.animationTime /
            skeleton.animationDuration;

        float time =
            Time.time *
            variant.reachRotationSpeed;

        float seed =
            skeleton.randomSeed;


        // -------------------------------------------------
        // RANDOM REACHING MOTION
        // -------------------------------------------------

        float x =
            Mathf.Sin(
                time * 1.13f +
                seed
            );


        float y =
            Mathf.Sin(
                time * 0.87f +
                seed * 1.37f
            );


        float z =
            Mathf.Sin(
                time * 1.31f +
                seed * 0.73f
            );


        // -------------------------------------------------
        // RANDOM INDIVIDUAL STRENGTH
        // -------------------------------------------------

        float randomAmount =
            Mathf.Lerp(
                1f - reachRotationRandomness,
                1f + reachRotationRandomness,
                Mathf.Repeat(
                    seed * 0.1234f,
                    1f
                )
            );


        // -------------------------------------------------
        // ANIMATION-BASED STRENGTH
        // -------------------------------------------------

        float reachStrength =
            variant.reachStrengthCurve.Evaluate(
                normalizedTime
            );

        // -------------------------------------------------
        // FINAL ROTATION
        // -------------------------------------------------

        Vector3 rotation =
            new Vector3(
                x * 1.5f,
                y * 0.5f,
                z
            ) *
            variant.reachRotationAmount *
            randomAmount *
            reachStrength;


        return Quaternion.Euler(
            rotation
        );
    }


    // =================================================
    // CLEANUP
    // =================================================

    private void OnDestroy()
    {
        if (bakedMesh != null)
        {
            Destroy(
                bakedMesh
            );
        }
    }
}

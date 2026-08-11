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

    [Header("Intro")]

    [SerializeField]
    private float introDuration = 5f;

    [SerializeField]
    private int introSkeletonCount = 150;

    [SerializeField]
    private int gameplaySkeletonCount = 30;

    private Vector3 rotationOffset = new Vector3(-90, 180, 0);


    // =================================================
    // SPAWN POINTS
    // =================================================

    [Header("Spawning")]
    [Tooltip("Maximum surface angle from world up that skeletons are allowed to spawn on.")]
    [SerializeField]
    private float maxSpawnSlopeAngle = 35f;
    [SerializeField]
    private Transform introSpawnPoint;

    [SerializeField]
    private Transform gameplaySpawnPoint;


    private float reachRotationRandomness = 1f;


    [Header("Animation")]

    [Tooltip("How much the animation duration can vary.")]
    [SerializeField]
    private Vector2 animationDurationRange =
        new Vector2(2.5f, 3.5f);

    private float randomZRotationRange = 360;

    private float introTimer;


    private float meshBakeRate = 30f;


    private Matrix4x4[] instanceMatrices;
    private Matrix4x4[] planeInstanceMatrices;


    // =================================================
    // INTERNAL
    // =================================================

    private int skeletonsCreatedPerFrame = 500;

    private int skeletonCreationIndex;

    private bool creatingSkeletons;

    private bool introActive = true;

    private int currentSpawnPointIndex = 0;

    private int currentTargetSkeletonCount;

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
        public int spawnPointIndex;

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

        public float randomSeed;

        public float animationDuration;
        public float randomZRotation;

        public bool active;
    }


    // =================================================
    // SPAWN POINT DATA
    // =================================================

    private class SpawnPointData
    {
        public Transform transform;

        public float radius;

        public List<int> validVertexIndices =
            new List<int>();
    }


    private SkeletonInstance[] skeletons;

    private SpawnPointData[] spawnPointData;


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
                variant.material == null)
            {
                continue;
            }

            variant.material.SetFloat(
                ArmsSeedID,
                Random.value
            );
        }


        if (introSpawnPoint == null)
        {
            Debug.LogError(
            $"{name}: No Intro Spawn Point assigned."
            );

            enabled = false;
            return;


        }

        if (gameplaySpawnPoint == null)
        {
            Debug.LogError(
            $"{name}: No Gameplay Spawn Point assigned."
            );

            enabled = false;
            return;


        }

        // -------------------------------------------------
        // CREATE BAKE MESH
        // -------------------------------------------------

        bakedMesh =
            new Mesh();

        bakedMesh.name =
            "MidasGoldFX_BakedMesh";


        // -------------------------------------------------
        // INITIAL BAKE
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


        lastBlendShapeWeight =
            goldSeaMesh.GetBlendShapeWeight(
                blendShapeIndex
            );


        // -------------------------------------------------
        // BUILD SPAWN POINT VERTEX POOLS
        // -------------------------------------------------

        BuildSpawnPointPools();

        currentTargetSkeletonCount =
            Mathf.Max(1, introSkeletonCount);

        currentSpawnPointIndex = 0;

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
        CreateSkeletonsOverTime();

        UpdateIntro();

        UpdateBakedMesh();

        UpdateSkeletons();

        DrawSkeletons();
    }

    private void UpdateIntro()
    {
        if (!introActive)
            return;

        introTimer +=
            Time.deltaTime;

        if (introTimer < introDuration)
            return;

        introActive = false;

        // Switch future spawning
        // to gameplay spawn point.

        currentSpawnPointIndex = 1;

        currentTargetSkeletonCount =
            Mathf.Max(
                1,
                gameplaySkeletonCount
            );

        Debug.Log(
            $"{name}: Intro finished. " +
            $"Switching to gameplay spawn point " +
            $"with target population " +
            $"{currentTargetSkeletonCount}."
        );
    }


    // =================================================
    // MESH BAKING
    // =================================================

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

    private void BuildSpawnPointPools()
    {
        spawnPointData =
        new SpawnPointData[2];

        // 0 = Intro
        BuildSpawnPointPool(
            0,
            introSpawnPoint
        );

        // 1 = Gameplay
        BuildSpawnPointPool(
            1,
            gameplaySpawnPoint
        );
    }


    private void BuildSpawnPointPool(
        int index,
        Transform spawnPoint)
    {
        SpawnPointData data =
            new SpawnPointData();

        data.transform =
            spawnPoint;

        data.radius =
            spawnPoint.lossyScale.x;

        float radiusSqr =
            data.radius *
            data.radius;

        Vector3 searchPosition =
            spawnPoint.position;


        // -------------------------------------------------
        // FIND ALL VALID VERTICES
        // -------------------------------------------------

        for (int v = 0;
             v < bakedVertices.Count;
             v++)
        {
            Vector3 worldVertex =
                goldSeaMesh.transform.TransformPoint(
                    bakedVertices[v]
                );


            // -------------------------------------------------
            // DISTANCE CHECK
            // -------------------------------------------------

            float distanceSqr =
                (worldVertex -
                 searchPosition).sqrMagnitude;

            if (distanceSqr > radiusSqr)
                continue;


            // -------------------------------------------------
            // SLOPE CHECK
            // -------------------------------------------------

            if (v >= bakedNormals.Count)
                continue;


            Vector3 worldNormal =
                goldSeaMesh.transform.TransformDirection(
                    bakedNormals[v]
                ).normalized;


            float slopeAngle =
                Vector3.Angle(
                    worldNormal,
                    Vector3.up
                );


            if (slopeAngle > maxSpawnSlopeAngle)
                continue;


            // -------------------------------------------------
            // VALID VERTEX
            // -------------------------------------------------

            data.validVertexIndices.Add(v);
        }


        spawnPointData[index] =
            data;


        Debug.Log(
            $"{name}: Spawn Point {index} found " +
            $"{data.validVertexIndices.Count} valid vertices " +
            $"(radius: {data.radius:F2}, " +
            $"max slope: {maxSpawnSlopeAngle:F1}°)."
        );


        if (data.validVertexIndices.Count == 0)
        {
            Debug.LogWarning(
                $"{name}: Spawn Point {index} " +
                $"has no valid vertices."
            );
        }
    }

    // =================================================
    // GET RANDOM VERTEX
    // =================================================

    private int GetRandomVertexForSpawnPoint(
        int spawnPointIndex,
        SkeletonInstance ignoreSkeleton = null)
    {
        if (spawnPointData == null)
            return -1;

        if (spawnPointIndex < 0 ||
            spawnPointIndex >= spawnPointData.Length)
        {
            return -1;
        }

        SpawnPointData data =
            spawnPointData[spawnPointIndex];

        if (data == null ||
            data.validVertexIndices == null ||
            data.validVertexIndices.Count == 0)
        {
            return -1;
        }

        int attempts =
            Mathf.Min(
                spawnPositionAttempts,
                data.validVertexIndices.Count
            );

        for (int attempt = 0; attempt < attempts; attempt++)
        {
            int randomIndex =
                Random.Range(
                    0,
                    data.validVertexIndices.Count
                );

            int candidateVertex =
                data.validVertexIndices[randomIndex];

            Vector3 candidatePosition =
                goldSeaMesh.transform.TransformPoint(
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

                    if (other == null ||
                        !other.active)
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
                        goldSeaMesh.transform.TransformPoint(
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
        int newVertex =
            GetRandomVertexForSpawnPoint(
                skeleton.spawnPointIndex,
                skeleton
            );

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
            goldSeaMesh.transform.TransformDirection(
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
        int maximumSkeletonCount =
            Mathf.Max(
                introSkeletonCount,
                gameplaySkeletonCount
            );

        maximumSkeletonCount =
            Mathf.Max(
                1,
                maximumSkeletonCount
            );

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

        skeleton.active =
            index < introSkeletonCount;

        skeleton.spawnPointIndex =
            currentSpawnPointIndex;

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
            Random.Range(
                0f,
                skeleton.animationDuration
            );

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

        if (skeleton.active)
        {
            skeleton.vertexIndex =
                GetRandomVertexForSpawnPoint(
                    currentSpawnPointIndex,
                    skeleton
                );
        }
        else
        {
            skeleton.vertexIndex = -1;
        }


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


            if (skeleton == null ||
                !skeleton.active)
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

                // -------------------------------------------------
                // INTRO
                // -------------------------------------------------

                if (introActive)
                {
                    skeleton.spawnPointIndex =
                        currentSpawnPointIndex;

                    AssignNewVertex(
                        skeleton
                    );
                }

                // -------------------------------------------------
                // GAMEPLAY
                // -------------------------------------------------

                else
                {
                    int activeCount =
                        GetActiveSkeletonCount();

                    // Too many skeletons?
                    // Let this one retire naturally.

                    if (activeCount >
                        currentTargetSkeletonCount)
                    {
                        skeleton.active = false;
                        continue;
                    }

                    // Otherwise respawn using
                    // the new gameplay spawn area.

                    skeleton.spawnPointIndex =
                        currentSpawnPointIndex;

                    AssignNewVertex(
                        skeleton
                    );
                }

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

    private int GetActiveSkeletonCount()
    {
        if (skeletons == null)
            return 0;

        int count = 0;

        for (int i = 0;
             i < skeletons.Length;
             i++)
        {
            if (skeletons[i] != null &&
                skeletons[i].active)
            {
                count++;
            }
        }

        return count;
    }

    // =================================================
    // GET VERTEX WORLD POSITION
    // =================================================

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


        return goldSeaMesh.transform.TransformPoint(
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

                if (skeleton == null ||
                    !skeleton.active)
                {
                    continue;
                }

                if (skeleton.meshVariantIndex !=
                    variantIndex)
                {
                    continue;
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

            float[] planeSeeds =
    new float[skeletons.Length];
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

                if (skeleton == null ||
                    !skeleton.active)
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
            MaterialPropertyBlock props =
                new MaterialPropertyBlock();

            props.SetFloatArray(
                "_Seed",
                planeSeeds
            );

            RenderParams planeRenderParams =
                new RenderParams(
                    variant.planeMaterial
                );

            planeRenderParams.matProps =
                props;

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
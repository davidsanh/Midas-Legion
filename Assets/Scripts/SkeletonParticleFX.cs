using UnityEngine;

public class SkeletonParticleFX : MonoBehaviour
{
    [Header("Particle System")]
    [SerializeField] private ParticleSystem skeletonParticleSystem;


    [Header("Surface")]
    [SerializeField] private SkinnedMeshRenderer targetMesh;

    [Tooltip("World-space position used to find the closest vertex.")]
    [SerializeField] private Transform searchPoint;

    [Tooltip("Maximum distance from the search point to find the initial vertex.")]
    [SerializeField] private float searchRadius = 2f;


    [Header("Movement Offsets")]
    [Tooltip("Starting position relative to the assigned mesh vertex.")]
    [SerializeField]
    private Vector3 bottomOffset =
        new Vector3(0f, -2f, 0f);

    [Tooltip("Ending position relative to the assigned mesh vertex.")]
    [SerializeField]
    private Vector3 topOffset =
        new Vector3(0f, 0.5f, 0f);


    [Tooltip(
        "Controls the movement over the particle's lifetime.\n" +
        "0 = bottom, 1 = top."
    )]
    [SerializeField]
    private AnimationCurve movementCurve =
        new AnimationCurve(
            new Keyframe(0f, 0f),
            new Keyframe(0.3f, 1f),
            new Keyframe(0.65f, 1f),
            new Keyframe(1f, 0f)
        );


    [Header("Climbing Rotation")]
    [Tooltip("Maximum rotation amount on each axis.")]
    [SerializeField]
    private Vector3 rotationAmount =
        new Vector3(20f, 30f, 25f);

    [Tooltip("Normal random rotation speed while emerging.")]
    [SerializeField]
    private Vector3 rotationSpeed =
        new Vector3(1f, 0.8f, 1.2f);

    [Tooltip(
        "Multiplier for rotation speed while the skeleton " +
        "is above the surface. 0 = stopped, 1 = normal speed."
    )]
    [Range(0f, 1f)]
    [SerializeField] private float topRotationSpeedMultiplier = 0.2f;

    [Tooltip("Randomness applied to the rotation.")]
    [SerializeField] private float rotationRandomness = 1f;

    [Tooltip("Overall strength of the climbing rotation.")]
    [SerializeField] private float rotationIntensity = 1f;


    private ParticleSystem.Particle[] particles;

    private Mesh bakedMesh;

    // The exact vertex selected during initialization.
    private int targetVertexIndex = -1;

    private bool vertexFound;


    // Unique random seed for this effect.
    private Vector3 rotationSeed;


    private void Awake()
    {
        if (targetMesh != null)
        {
            bakedMesh = new Mesh();
            bakedMesh.name =
                "SkeletonParticleFX_BakedMesh";
        }


        if (searchPoint == null)
            searchPoint = transform;
    }


    private void Start()
    {
        FindClosestVertex();


        // Give every skeleton its own unique
        // rotation pattern.

        rotationSeed = new Vector3(
            Random.Range(0f, 1000f),
            Random.Range(0f, 1000f),
            Random.Range(0f, 1000f)
        );
    }


    private void LateUpdate()
    {
        if (!vertexFound)
            return;


        UpdateVertexPosition();
    }


    // =================================================
    // FIND CLOSEST VERTEX
    // =================================================

    private void FindClosestVertex()
    {
        if (targetMesh == null)
        {
            Debug.LogWarning(
                $"{name}: No target mesh assigned."
            );

            return;
        }


        if (bakedMesh == null)
            bakedMesh = new Mesh();


        targetMesh.BakeMesh(bakedMesh);


        Vector3[] vertices =
            bakedMesh.vertices;


        Vector3 searchPosition =
            searchPoint.position;


        float closestDistanceSqr =
            searchRadius * searchRadius;


        targetVertexIndex = -1;


        for (int i = 0; i < vertices.Length; i++)
        {
            Vector3 worldVertex =
                targetMesh.transform.TransformPoint(
                    vertices[i]
                );


            float distanceSqr =
                (worldVertex - searchPosition).sqrMagnitude;


            if (distanceSqr < closestDistanceSqr)
            {
                closestDistanceSqr =
                    distanceSqr;

                targetVertexIndex =
                    i;
            }
        }


        if (targetVertexIndex == -1)
        {
            Debug.LogWarning(
                $"{name}: Could not find a mesh vertex within search radius."
            );

            return;
        }


        vertexFound = true;
    }


    // =================================================
    // FOLLOW THE CACHED VERTEX
    // =================================================

    private void UpdateVertexPosition()
    {
        targetMesh.BakeMesh(bakedMesh);


        Vector3[] vertices =
            bakedMesh.vertices;


        if (targetVertexIndex >= vertices.Length)
            return;


        Vector3 vertexPosition =
            targetMesh.transform.TransformPoint(
                vertices[targetVertexIndex]
            );


        Vector3 bottomPosition =
            vertexPosition +
            transform.TransformVector(
                bottomOffset
            );


        Vector3 topPosition =
            vertexPosition +
            transform.TransformVector(
                topOffset
            );


        UpdateParticles(
            bottomPosition,
            topPosition
        );
    }


    // =================================================
    // PARTICLE MOVEMENT
    // =================================================

    private void UpdateParticles(
        Vector3 bottomPosition,
        Vector3 topPosition)
    {
        if (skeletonParticleSystem == null)
            return;


        int count =
            skeletonParticleSystem.particleCount;


        if (count == 0)
            return;


        if (particles == null ||
            particles.Length < count)
        {
            particles =
                new ParticleSystem.Particle[count];
        }


        count =
            skeletonParticleSystem.GetParticles(
                particles
            );


        float time =
            Time.time;


        for (int i = 0; i < count; i++)
        {
            // -------------------------------------------------
            // NORMALIZED LIFETIME
            // -------------------------------------------------

            float normalizedLifetime =
                1f -
                particles[i].remainingLifetime /
                particles[i].startLifetime;


            // -------------------------------------------------
            // MOVEMENT
            // -------------------------------------------------

            float curveValue =
                movementCurve.Evaluate(
                    normalizedLifetime
                );


            particles[i].position =
                Vector3.Lerp(
                    bottomPosition,
                    topPosition,
                    curveValue
                );


            // -------------------------------------------------
            // ROTATION SPEED
            // -------------------------------------------------

            // 0 = bottom
            // 1 = top

            float topAmount =
                curveValue;


            // Smooth transition between normal
            // speed and the slower settled speed.

            float speedMultiplier =
                Mathf.Lerp(
                    1f,
                    topRotationSpeedMultiplier,
                    topAmount
                );


            // -------------------------------------------------
            // PERLIN NOISE
            // -------------------------------------------------

            float noiseX =
                Mathf.PerlinNoise(
                    rotationSeed.x,
                    time *
                    rotationSpeed.x *
                    speedMultiplier
                );


            float noiseY =
                Mathf.PerlinNoise(
                    rotationSeed.y,
                    time *
                    rotationSpeed.y *
                    speedMultiplier
                );


            float noiseZ =
                Mathf.PerlinNoise(
                    rotationSeed.z,
                    time *
                    rotationSpeed.z *
                    speedMultiplier
                );


            // Convert 0-1 into -1 to +1.

            noiseX =
                (noiseX * 2f) - 1f;

            noiseY =
                (noiseY * 2f) - 1f;

            noiseZ =
                (noiseZ * 2f) - 1f;


            noiseX *=
                rotationRandomness;

            noiseY *=
                rotationRandomness;

            noiseZ *=
                rotationRandomness;


            // -------------------------------------------------
            // ROTATION
            // -------------------------------------------------

            Vector3 rotation =
                new Vector3(
                    noiseX * rotationAmount.x,
                    noiseY * rotationAmount.y,
                    noiseZ * rotationAmount.z
                );


            rotation *=
                rotationIntensity;


            particles[i].rotation3D =
                rotation;
        }


        skeletonParticleSystem.SetParticles(
            particles,
            count
        );
    }


    // =================================================
    // CLEANUP
    // =================================================

    private void OnDestroy()
    {
        if (bakedMesh != null)
            Destroy(bakedMesh);
    }
}
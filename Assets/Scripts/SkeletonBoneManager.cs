using System.Collections.Generic;
using UnityEngine;

// Owns both temporary physics pieces and their settled remains, released from skeleton armatures.
public class SkeletonBoneManager : MonoBehaviour
{
    public static SkeletonBoneManager Instance { get; private set; }

    [SerializeField, Min(0.1f)] private float maximumPhysicsDuration = 8f;
    [SerializeField, Min(0f)] private float settleSpeed = 0.1f;
    [SerializeField, Min(0f)] private float settleDelay = 0.5f;
    [SerializeField, Min(0f)] private float crumbleSpeed = 0.25f;
    [SerializeField, Min(0f)] private float tumbleSpeed = 1.5f;

    [Header("Equipment Settlement")]
    [SerializeField, Min(0.1f)] private float equipmentSettleDelay = 1.25f;
    [SerializeField, Min(0f)] private float equipmentToppleSpeed = 0.75f;
    [Tooltip("Ground resistance for dropped spears; air movement keeps its launch and flips.")]
    [SerializeField, Min(0f)] private float spearGroundLinearDamping = 0.45f;
    [SerializeField, Min(0f)] private float spearGroundAngularDamping = 1.25f;
    private PhysicsMaterial spearGroundMaterial;

    [Header("Death Impact")]
    [SerializeField, Min(0f)] private float impactImpulse = 0.8f;
    [SerializeField, Min(0f)] private float impactTorque = 0.08f;
    [Tooltip("Distance over which the impact impulse loses half its strength.")]
    [SerializeField, Min(0.01f)] private float impactFalloffDistance = 1f;
    [SerializeField, Min(0f)] private float impactSpread = 0.35f;
    [SerializeField, Min(0f)] private float impactLift = 0.15f;

    [Header("Shield, Spear and Hat Launch")]
    [Tooltip("Random height above the release point, in world units.")]
    [SerializeField] private Vector2 equipmentLaunchHeight = new Vector2(1.5f, 3.5f);
    [Tooltip("Random horizontal travel distance before landing, in world units.")]
    [SerializeField] private Vector2 equipmentLaunchDistance = new Vector2(1f, 4f);
    [Tooltip("Random flipping speed, in radians per second.")]
    [SerializeField] private Vector2 equipmentFlipSpeed = new Vector2(8f, 16f);

    private sealed class BonePiece
    {
        public GameObject gameObject;
        public Rigidbody body;
        public Collider collider;
        public float createdAt;
        public float settledTime;
        public bool isEquipment;
        public int restAxis = -1;
        public bool restAxisVertical;
    }

    private readonly List<BonePiece> pieces = new List<BonePiece>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private static void EnsureInstance()
    {
        if (Instance == null)
            Instance = FindFirstObjectByType<SkeletonBoneManager>();
        if (Instance == null)
            Instance = new GameObject("SkeletonBoneManager").AddComponent<SkeletonBoneManager>();
    }

    public static void RegisterDroppedEquipment(GameObject item, Rigidbody body, Collider collider,
        Vector3 unitPosition, Vector3? impactPoint, Vector3 impactDirection, bool launch = false,
        int restAxis = -1, bool restAxisVertical = false)
    {
        EnsureInstance();
        bool isSpear = restAxis >= 0 && !restAxisVertical;
        if (isSpear)
        {
            if (Instance.spearGroundMaterial == null)
                Instance.spearGroundMaterial = new PhysicsMaterial("Dropped Spear Friction")
                {
                    dynamicFriction = 0.55f,
                    staticFriction = 0.7f,
                    bounciness = 0.02f,
                    frictionCombine = PhysicsMaterialCombine.Maximum
                };
            collider.sharedMaterial = Instance.spearGroundMaterial;
        }
        Vector3 outward = collider.bounds.center - unitPosition;
        outward.y = 0f;
        body.linearVelocity = outward.normalized * Instance.crumbleSpeed;
        body.angularVelocity = Random.insideUnitSphere * Instance.tumbleSpeed;
        if (launch)
        {
            // Follow the same hit direction and outward spread used by the bones.
            Vector3 direction = impactPoint.HasValue
                ? impactDirection.normalized +
                    (collider.bounds.center - impactPoint.Value).normalized * Instance.impactSpread
                : outward;
            Instance.LaunchEquipment(body, collider.bounds.center.y - unitPosition.y, direction);
        }
        else if (impactPoint.HasValue)
            SkeletonBone.ApplyImpact(body, collider, impactPoint.Value, impactDirection,
                Instance.impactImpulse, Instance.impactTorque, Instance.impactFalloffDistance,
                Instance.impactSpread, Instance.impactLift);
        Instance.pieces.Add(new BonePiece
        {
            gameObject = item, body = body, collider = collider, createdAt = Time.time,
            isEquipment = true, restAxis = restAxis, restAxisVertical = restAxisVertical
        });
    }

    private void LaunchEquipment(Rigidbody body, float releaseHeight, Vector3 direction)
    {
        float gravity = Mathf.Max(0.01f, Mathf.Abs(Physics.gravity.y));
        float height = RandomPositiveRange(equipmentLaunchHeight);
        float upwardSpeed = Mathf.Sqrt(2f * gravity * height);
        float flightTime = (upwardSpeed + Mathf.Sqrt(upwardSpeed * upwardSpeed +
            2f * gravity * Mathf.Max(0f, releaseHeight))) / gravity;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.0001f)
            direction = Vector3.forward;
        direction.Normalize();
        float horizontalSpeed = RandomPositiveRange(equipmentLaunchDistance) /
            Mathf.Max(0.01f, flightTime);
        body.linearVelocity = direction * horizontalSpeed + Vector3.up * upwardSpeed;

        // A mostly horizontal axis produces end-over-end flips, with varied tilt.
        Vector3 flipAxis = Vector3.Cross(direction, Vector3.up) +
            Vector3.up * Random.Range(-0.4f, 0.4f);
        float spin = RandomPositiveRange(equipmentFlipSpeed);
        body.maxAngularVelocity = Mathf.Max(body.maxAngularVelocity, spin);
        body.angularVelocity = flipAxis.normalized * spin * (Random.value < 0.5f ? -1f : 1f);
    }

    private static float RandomPositiveRange(Vector2 range)
    {
        return Random.Range(Mathf.Max(0f, Mathf.Min(range.x, range.y)),
            Mathf.Max(0f, Mathf.Max(range.x, range.y)));
    }

    public static void SpawnBones(UnitBehavior skeleton, Vector3? impactPoint = null,
        Vector3 impactDirection = default)
    {
        if (skeleton == null || skeleton.IsPlacementGhost)
            return;
        EnsureInstance();

        var awakening = skeleton.GetComponentInChildren<ProceduralSkeletonAwakening>(true);
        if (awakening == null)
        {
            Debug.LogWarning("Skeleton death requires body-part references on " +
                "ProceduralSkeletonAwakening.", skeleton);
            return;
        }

        foreach (SkeletonBone bone in awakening.GetDeathBones())
        {
            if (bone == null || !bone.Release(skeleton.transform.position, Instance.crumbleSpeed, Instance.tumbleSpeed))
                continue;
            if (impactPoint.HasValue)
                bone.ApplyDeathImpact(impactPoint.Value, impactDirection,
                    Instance.impactImpulse, Instance.impactTorque, Instance.impactFalloffDistance,
                    Instance.impactSpread, Instance.impactLift);
            Instance.pieces.Add(new BonePiece
            {
                gameObject = bone.gameObject, body = bone.Body, collider = bone.BoneCollider,
                createdAt = Time.time
            });
        }
    }

    private void FixedUpdate()
    {
        for (int i = pieces.Count - 1; i >= 0; i--)
        {
            BonePiece piece = pieces[i];
            float age = Time.time - piece.createdAt;
            if (piece.gameObject == null)
            {
                RemovePiece(i);
                continue;
            }
            if (piece.body == null)
                continue;
            bool stopped = piece.body.IsSleeping() ||
                (piece.body.linearVelocity.sqrMagnitude <= settleSpeed * settleSpeed &&
                 piece.body.angularVelocity.sqrMagnitude <= settleSpeed * settleSpeed);
            if (piece.isEquipment)
            {
                bool grounded = Physics.Raycast(piece.collider.bounds.center, Vector3.down,
                    out RaycastHit ground, piece.collider.bounds.extents.y + 0.12f,
                    ~LayerMask.GetMask("Unit", "Ignore Raycast"), QueryTriggerInteraction.Ignore);
                if (piece.restAxis >= 0 && !piece.restAxisVertical)
                {
                    // Let airborne spears flip freely, then dissipate rolling
                    // energy on the ground instead of freezing a moving spear.
                    piece.body.linearDamping = grounded ? spearGroundLinearDamping : 0f;
                    piece.body.angularDamping = grounded ? spearGroundAngularDamping : 0.05f;
                }
                if (!grounded || age < 0.25f)
                    stopped = false;
                else if (stopped && piece.restAxis >= 0)
                {
                    Vector3 localAxis = Vector3.zero;
                    localAxis[piece.restAxis] = 1f;
                    Vector3 axis = piece.body.transform.TransformDirection(localAxis);
                    float alignment = Mathf.Abs(Vector3.Dot(axis, ground.normal));
                    bool balancedOnEdge = piece.restAxisVertical ? alignment < 0.85f : alignment > 0.25f;
                    if (balancedOnEdge && equipmentToppleSpeed > 0f)
                    {
                        Vector3 target = piece.restAxisVertical
                            ? ground.normal * (Vector3.Dot(axis, ground.normal) < 0f ? -1f : 1f)
                            : Vector3.ProjectOnPlane(axis, ground.normal).normalized;
                        if (target.sqrMagnitude < 0.0001f)
                            target = Vector3.ProjectOnPlane(Random.onUnitSphere, ground.normal).normalized;
                        Vector3 torqueAxis = Vector3.Cross(axis, target).normalized;
                        piece.body.WakeUp();
                        piece.body.AddTorque(torqueAxis * equipmentToppleSpeed, ForceMode.VelocityChange);
                        stopped = false;
                    }
                }
            }
            piece.settledTime = stopped ? piece.settledTime + Time.fixedDeltaTime : 0f;
            float requiredSettleDelay = piece.isEquipment ? equipmentSettleDelay : settleDelay;
            if (piece.settledTime >= requiredSettleDelay ||
                (!piece.isEquipment && age >= maximumPhysicsDuration))
            {
                piece.body.isKinematic = true;
                piece.collider.enabled = false;
                Destroy(piece.collider);
                Destroy(piece.body);
                piece.body = null;
            }
        }
    }

    private void RemovePiece(int index)
    {
        BonePiece piece = pieces[index];
        if (piece.gameObject != null) Destroy(piece.gameObject);
        pieces.RemoveAt(index);
    }

    public void ClearAllBones()
    {
        for (int i = pieces.Count - 1; i >= 0; i--)
            RemovePiece(i);
    }

    private void OnDestroy()
    {
        ClearAllBones();
        if (spearGroundMaterial != null) Destroy(spearGroundMaterial);
        if (Instance == this) Instance = null;
    }
}

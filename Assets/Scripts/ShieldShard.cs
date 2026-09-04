using UnityEngine;


// ============================================================
// SHIELD SHARD
// ============================================================
//
// Temporary physics object representing a broken shield piece.
//
// Lifecycle:
//
// Attached
//   ↓
// Released
//   ↓
// Physics
//   ↓
// Settles
//   ↓
// Added to DebrisManager
//   ↓
// Original GameObject destroyed
//
// After settling, the shard no longer has a Rigidbody,
// Collider, Transform, or GameObject.
// ============================================================

[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class ShieldShard : MonoBehaviour
{
    // ============================================================
    // SETTLEMENT
    // ============================================================

    [Header("Settlement")]

    [Tooltip(
        "Maximum velocity considered stationary."
    )]
    [Min(0f)]
    [SerializeField]
    private float shardStopVelocity = 0.15f;


    [Tooltip(
        "How long the shard must remain below the stop " +
        "velocity before becoming static debris."
    )]
    [Min(0f)]
    [SerializeField]
    private float shardStopDelay = 0.5f;


    // ============================================================
    // RELEASE PHYSICS
    // ============================================================

    [Header("Release Physics")]

    [Min(0f)]
    [SerializeField]
    private float minimumForce = 1.5f;


    [Min(0f)]
    [SerializeField]
    private float maximumForce = 2.5f;


    [Min(0f)]
    [SerializeField]
    private float minimumTorque = 2f;


    [Min(0f)]
    [SerializeField]
    private float maximumTorque = 4f;


    // ============================================================
    // COMPONENTS
    // ============================================================

    private Rigidbody body;

    private Collider shardCollider;

    private MeshFilter meshFilter;

    private MeshRenderer meshRenderer;


    // ============================================================
    // STATE
    // ============================================================

    private bool released;

    private float stoppedTime;


    // ============================================================
    // INITIAL TRANSFORM
    // ============================================================

    private Transform initialParent;

    private Vector3 initialLocalPosition;

    private Quaternion initialLocalRotation;

    private Vector3 initialLocalScale;


    // ============================================================
    // UNITY
    // ============================================================

    private void Awake()
    {
        body =
            GetComponent<Rigidbody>();


        shardCollider =
            GetComponent<Collider>();


        meshFilter =
            GetComponent<MeshFilter>();


        meshRenderer =
            GetComponent<MeshRenderer>();


        initialParent =
            transform.parent;


        initialLocalPosition =
            transform.localPosition;


        initialLocalRotation =
            transform.localRotation;


        initialLocalScale =
            transform.localScale;


        // ========================================================
        // INITIAL STATE
        // ========================================================

        if (body != null)
        {
            body.isKinematic = true;

            body.useGravity = false;
        }


        if (shardCollider != null)
        {
            shardCollider.enabled = false;
        }


        released = false;

        stoppedTime = 0f;
    }


    // ============================================================
    // RELEASE
    // ============================================================

    public void Release(
        Vector3 forceDirection)
    {
        if (released)
            return;


        released = true;


        stoppedTime = 0f;


        // ========================================================
        // DETACH
        // ========================================================

        transform.SetParent(
            null,
            true);


        // ========================================================
        // COLLIDER
        // ========================================================

        if (shardCollider == null)
        {
            shardCollider =
                GetComponent<Collider>();
        }


        if (shardCollider != null)
        {
            shardCollider.enabled = true;

            shardCollider.isTrigger = false;
        }


        // ========================================================
        // RIGIDBODY
        // ========================================================

        if (body == null)
        {
            body =
                GetComponent<Rigidbody>();
        }


        if (body == null)
        {
            body =
                gameObject.AddComponent<Rigidbody>();
        }


        body.isKinematic = false;

        body.useGravity = true;


        body.linearVelocity =
            Vector3.zero;


        body.angularVelocity =
            Vector3.zero;


        // ========================================================
        // FORCE DIRECTION
        // ========================================================

        if (forceDirection.sqrMagnitude <=
            0.001f)
        {
            forceDirection =
                transform.forward;
        }


        forceDirection.Normalize();


        // ========================================================
        // RANDOM FORCE
        // ========================================================

        float force =
            Random.Range(
                minimumForce,
                maximumForce);


        body.AddForce(
            forceDirection * force,
            ForceMode.Impulse);


        // ========================================================
        // RANDOM TORQUE
        // ========================================================

        float torque =
            Random.Range(
                minimumTorque,
                maximumTorque);


        body.AddTorque(
            Random.onUnitSphere * torque,
            ForceMode.Impulse);
    }


    // ============================================================
    // FIXED UPDATE
    // ============================================================

    private void FixedUpdate()
    {
        if (!released)
            return;


        if (body == null)
            return;


        // ========================================================
        // VELOCITY CHECK
        // ========================================================

        float velocity =
            body.linearVelocity.magnitude;


        if (velocity <=
            shardStopVelocity)
        {
            stoppedTime +=
                Time.fixedDeltaTime;
        }
        else
        {
            stoppedTime = 0f;
        }


        // ========================================================
        // SLEEP CHECK
        // ========================================================

        if (body.IsSleeping())
        {
            stoppedTime +=
                Time.fixedDeltaTime;
        }


        // ========================================================
        // SETTLED
        // ========================================================

        if (stoppedTime >=
            shardStopDelay)
        {
            Settle();
        }
    }


    // ============================================================
    // SETTLE
    // ============================================================

    private void Settle()
    {
        if (!released)
            return;


        released = false;


        // ========================================================
        // GET VISUAL COMPONENTS
        // ========================================================

        if (meshFilter == null)
        {
            meshFilter =
                GetComponent<MeshFilter>();
        }


        if (meshRenderer == null)
        {
            meshRenderer =
                GetComponent<MeshRenderer>();
        }


        // ========================================================
        // VALIDATION
        // ========================================================

        if (meshFilter == null ||
            meshRenderer == null)
        {
            Destroy(gameObject);

            return;
        }


        Mesh mesh =
            meshFilter.sharedMesh;


        Material material =
            meshRenderer.sharedMaterial;


        if (mesh == null ||
            material == null)
        {
            Destroy(gameObject);

            return;
        }


        // ========================================================
        // CAPTURE WORLD TRANSFORM
        // ========================================================
        //
        // This must be captured BEFORE destroying the GameObject.
        // ========================================================

        Matrix4x4 worldMatrix =
            transform.localToWorldMatrix;


        // ========================================================
        // ADD TO DEBRIS MANAGER
        // ========================================================
        //
        // IMPORTANT:
        //
        // DebrisManager rebuilds its mesh immediately.
        //
        // Therefore the combined mesh exists before this shard
        // is destroyed.
        // ========================================================

        DebrisManager.AddDebris(
            mesh,
            material,
            worldMatrix);


        // ========================================================
        // DESTROY ORIGINAL
        // ========================================================

        Destroy(
            gameObject);
    }


    // ============================================================
    // RESET
    // ============================================================

    public void ResetShard()
    {
        // ========================================================
        // REMOVE PHYSICS
        // ========================================================

        if (body != null)
        {
            Destroy(body);

            body = null;
        }


        if (shardCollider != null)
        {
            Destroy(shardCollider);

            shardCollider = null;
        }


        // ========================================================
        // RESTORE PARENT
        // ========================================================

        transform.SetParent(
            initialParent,
            false);


        // ========================================================
        // RESTORE TRANSFORM
        // ========================================================

        transform.localPosition =
            initialLocalPosition;


        transform.localRotation =
            initialLocalRotation;


        transform.localScale =
            initialLocalScale;


        // ========================================================
        // STATE
        // ========================================================

        released = false;

        stoppedTime = 0f;


        enabled = true;
    }
}
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Keeps enemy corpses indefinitely and only simulates their ragdolls until settled.
public class RagdollEnemyManager : MonoBehaviour
{
    public static RagdollEnemyManager Instance { get; private set; }

    [Header("Death Push")]
    [SerializeField, Min(0f)] private float hitSpeed = 2.5f;
    [SerializeField, Min(0f)] private float upwardSpeed = 0.4f;
    [SerializeField, Min(0f)] private float contactImpulse = 3f;
    [Header("Settlement")]
    [SerializeField, Min(0f)] private float settleSpeed = 0.15f;
    [SerializeField, Min(0f)] private float settleAngularSpeed = 0.3f;
    [SerializeField, Min(0f)] private float settleDelay = 0.75f;
    [SerializeField, Min(0.1f)] private float maximumPhysicsDuration = 12f;

    private sealed class Limb
    {
        public Transform bone;
        public Rigidbody body;
        public Transform pose;
    }

    private sealed class Corpse
    {
        public GameObject unit;
        public GameObject physicsRoot;
        public readonly List<Limb> limbs = new List<Limb>();
        public float createdAt;
        public float settledTime;
    }

    private readonly List<Corpse> corpses = new List<Corpse>();
    private readonly List<Corpse> simulating = new List<Corpse>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    public static bool ActivateRagdoll(UnitBehavior enemy, Vector3? impactPoint,
        Vector3 impactDirection)
    {
        if (enemy == null || enemy.IsPlacementGhost || enemy.Faction != Faction.Enemy)
            return false;
        Animator animator = enemy.GetComponentInChildren<Animator>();
        if (animator == null)
        {
            Debug.LogWarning("Enemy ragdoll requires an Animator with a visible bone hierarchy.", enemy);
            return false;
        }
        Transform hips = ResolveBone(animator, HumanBodyBones.Hips);
        Transform chest = ResolveBone(animator, HumanBodyBones.Chest);
        if (chest == null) chest = ResolveBone(animator, HumanBodyBones.Spine);
        Transform head = ResolveBone(animator, HumanBodyBones.Head);
        if (hips == null || chest == null || head == null)
        {
            Debug.LogWarning("Enemy ragdoll could not find pelvis, spine/chest and head bones on " +
                enemy.name + ". Ensure the model exposes its armature transforms.", enemy);
            return false;
        }
        if (Instance == null) Instance = FindFirstObjectByType<RagdollEnemyManager>();
        if (Instance == null)
            Instance = new GameObject("RagdollEnemyManager").AddComponent<RagdollEnemyManager>();
        foreach (Corpse existing in Instance.corpses)
            if (existing.unit == enemy.gameObject)
                return true;

        var corpse = new Corpse
        {
            unit = enemy.gameObject,
            physicsRoot = new GameObject(enemy.name + "_RagdollPhysics"),
            createdAt = Time.time
        };
        // Independent unit-scale physics avoids FBX armature scales affecting joints.
        Limb pelvis = Instance.AddLimb(corpse, hips, chest.position, null, 8f, 0.16f);
        Limb torso = Instance.AddLimb(corpse, chest, head.position, pelvis, 10f, 0.18f);
        Instance.AddLimb(corpse, head,
            head.position + (head.position - chest.position).normalized * 0.2f,
            torso, 3f, 0.12f);
        Instance.AddChain(corpse, animator, torso, HumanBodyBones.LeftUpperArm,
            HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, 0.07f);
        Instance.AddChain(corpse, animator, torso, HumanBodyBones.RightUpperArm,
            HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, 0.07f);
        Instance.AddChain(corpse, animator, pelvis, HumanBodyBones.LeftUpperLeg,
            HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, 0.09f);
        Instance.AddChain(corpse, animator, pelvis, HumanBodyBones.RightUpperLeg,
            HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, 0.09f);

        foreach (Animator animation in enemy.GetComponentsInChildren<Animator>())
            animation.enabled = false;
        foreach (SkinnedMeshRenderer renderer in enemy.GetComponentsInChildren<SkinnedMeshRenderer>())
            renderer.updateWhenOffscreen = true;
        foreach (NavMeshAgent agent in enemy.GetComponentsInChildren<NavMeshAgent>())
            agent.enabled = false;
        foreach (Collider collider in enemy.GetComponentsInChildren<Collider>(true))
            collider.enabled = false;
        foreach (Rigidbody body in enemy.GetComponentsInChildren<Rigidbody>(true))
        {
            body.isKinematic = true;
            body.detectCollisions = false;
        }
        foreach (MonoBehaviour behaviour in enemy.GetComponentsInChildren<MonoBehaviour>(true))
            if (behaviour != enemy)
                behaviour.enabled = false;
        foreach (ParticleSystem particles in enemy.GetComponentsInChildren<ParticleSystem>(true))
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        foreach (Transform child in enemy.GetComponentsInChildren<Transform>(true))
            child.gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");

        Vector3 direction = impactPoint.HasValue ? impactDirection : Vector3.zero;
        if (direction.sqrMagnitude < 0.0001f && impactPoint.HasValue)
            direction = hips.position - impactPoint.Value;
        if (direction.sqrMagnitude < 0.0001f)
            direction = -enemy.transform.forward;
        direction.Normalize();
        Limb closest = pelvis;
        float closestDistance = float.PositiveInfinity;
        foreach (Limb limb in corpse.limbs)
        {
            limb.body.isKinematic = false;
            limb.body.linearVelocity = direction * Instance.hitSpeed + Vector3.up * Instance.upwardSpeed;
            float distance = impactPoint.HasValue
                ? (limb.body.worldCenterOfMass - impactPoint.Value).sqrMagnitude : 0f;
            if (distance < closestDistance) { closestDistance = distance; closest = limb; }
        }
        if (impactPoint.HasValue)
        {
            Collider collider = closest.body.GetComponent<Collider>();
            closest.body.AddForceAtPosition(direction * Instance.contactImpulse,
                collider.ClosestPoint(impactPoint.Value), ForceMode.Impulse);
        }
        Instance.corpses.Add(corpse);
        Instance.simulating.Add(corpse);
        return true;
    }

    private void AddChain(Corpse corpse, Animator animator, Limb parent,
        HumanBodyBones upperId, HumanBodyBones lowerId, HumanBodyBones endId, float radius)
    {
        Transform upper = ResolveBone(animator, upperId);
        Transform lower = ResolveBone(animator, lowerId);
        Transform end = ResolveBone(animator, endId);
        if (upper == null || lower == null || end == null) return;
        Limb first = AddLimb(corpse, upper, lower.position, parent, 2f, radius);
        AddLimb(corpse, lower, end.position, first, 1.5f, radius * 0.8f);
    }

    private static Transform ResolveBone(Animator animator, HumanBodyBones id)
    {
        if (animator.avatar != null && animator.avatar.isValid && animator.isHuman)
        {
            Transform humanoidBone = animator.GetBoneTransform(id);
            if (humanoidBone != null) return humanoidBone;
        }

        string[] aliases;
        switch (id)
        {
            case HumanBodyBones.Hips: aliases = new[] { "hips", "pelvis", "bones" }; break;
            case HumanBodyBones.Chest: aliases = new[] { "chest", "spine02", "spine2", "spine01" }; break;
            case HumanBodyBones.Spine: aliases = new[] { "spine", "spine01" }; break;
            case HumanBodyBones.Head: aliases = new[] { "head" }; break;
            case HumanBodyBones.LeftUpperArm: aliases = new[] { "leftarm", "leftupperarm", "upperarml" }; break;
            case HumanBodyBones.LeftLowerArm: aliases = new[] { "leftforearm", "leftlowerarm", "forearml" }; break;
            case HumanBodyBones.LeftHand: aliases = new[] { "lefthand", "handl" }; break;
            case HumanBodyBones.RightUpperArm: aliases = new[] { "rightarm", "rightupperarm", "upperarmr" }; break;
            case HumanBodyBones.RightLowerArm: aliases = new[] { "rightforearm", "rightlowerarm", "forearmr" }; break;
            case HumanBodyBones.RightHand: aliases = new[] { "righthand", "handr" }; break;
            case HumanBodyBones.LeftUpperLeg: aliases = new[] { "leftupleg", "leftupperleg", "thighl" }; break;
            case HumanBodyBones.LeftLowerLeg: aliases = new[] { "leftleg", "leftlowerleg", "calfl", "shinl" }; break;
            case HumanBodyBones.LeftFoot: aliases = new[] { "leftfoot", "footl" }; break;
            case HumanBodyBones.RightUpperLeg: aliases = new[] { "rightupleg", "rightupperleg", "thighr" }; break;
            case HumanBodyBones.RightLowerLeg: aliases = new[] { "rightleg", "rightlowerleg", "calfr", "shinr" }; break;
            case HumanBodyBones.RightFoot: aliases = new[] { "rightfoot", "footr" }; break;
            default: return null;
        }

        // Search skin bones and their ancestors, not mesh/equipment names that
        // might also be called Head or LeftArm. Include unweighted pelvis bones.
        var candidates = new HashSet<Transform>();
        foreach (SkinnedMeshRenderer renderer in animator.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            foreach (Transform skinBone in renderer.bones)
                for (Transform bone = skinBone; bone != null && bone != animator.transform; bone = bone.parent)
                    candidates.Add(bone);

        foreach (string alias in aliases)
            foreach (Transform bone in candidates)
            {
                string name = bone.name;
                int prefix = name.LastIndexOf(':');
                if (prefix >= 0) name = name.Substring(prefix + 1);
                name = name.Replace("_", "").Replace(".", "").Replace(" ", "").ToLowerInvariant();
                if (name == alias) return bone;
            }
        return null;
    }

    private Limb AddLimb(Corpse corpse, Transform bone, Vector3 end,
        Limb parent, float mass, float radius)
    {
        GameObject proxy = new GameObject(bone.name + "_Physics");
        proxy.layer = LayerMask.NameToLayer("Ignore Raycast");
        proxy.transform.SetParent(corpse.physicsRoot.transform, false);
        proxy.transform.SetPositionAndRotation(bone.position, bone.rotation);
        Vector3 segment = proxy.transform.InverseTransformPoint(end);
        CapsuleCollider collider = proxy.AddComponent<CapsuleCollider>();
        collider.center = segment * 0.5f;
        Vector3 absolute = new Vector3(Mathf.Abs(segment.x), Mathf.Abs(segment.y), Mathf.Abs(segment.z));
        collider.direction = absolute.x > absolute.y && absolute.x > absolute.z ? 0 :
            absolute.z > absolute.y ? 2 : 1;
        collider.radius = Mathf.Min(radius, Mathf.Max(0.025f, segment.magnitude * 0.35f));
        collider.height = Mathf.Max(collider.radius * 2f, segment.magnitude);
        collider.excludeLayers = LayerMask.GetMask("Unit", "Ignore Raycast");
        Rigidbody body = proxy.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.mass = mass;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        body.solverIterations = 10;
        body.solverVelocityIterations = 4;
        if (parent != null)
        {
            CharacterJoint joint = proxy.AddComponent<CharacterJoint>();
            joint.connectedBody = parent.body;
            joint.autoConfigureConnectedAnchor = false;
            joint.anchor = Vector3.zero;
            joint.connectedAnchor = parent.body.transform.InverseTransformPoint(bone.position);
            joint.axis = segment.sqrMagnitude > 0.0001f ? segment.normalized : Vector3.up;
            joint.swingAxis = Vector3.Cross(joint.axis,
                Mathf.Abs(joint.axis.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            joint.lowTwistLimit = new SoftJointLimit { limit = -35f };
            joint.highTwistLimit = new SoftJointLimit { limit = 35f };
            joint.swing1Limit = new SoftJointLimit { limit = 55f };
            joint.swing2Limit = new SoftJointLimit { limit = 35f };
            joint.enableProjection = true;
            joint.projectionDistance = 0.05f;
            joint.enableCollision = false;
        }
        var limb = new Limb { bone = bone, body = body, pose = proxy.transform };
        corpse.limbs.Add(limb);
        return limb;
    }

    private static void CopyPose(Corpse corpse)
    {
        // Parents are added before children, so restoring a parent never overrides
        // a child pose already copied in this frame.
        foreach (Limb limb in corpse.limbs)
            if (limb.bone != null && limb.pose != null)
                limb.bone.SetPositionAndRotation(limb.pose.position, limb.pose.rotation);
    }

    private void LateUpdate()
    {
        foreach (Corpse corpse in simulating)
            if (corpse.unit != null) CopyPose(corpse);
    }

    private void FixedUpdate()
    {
        for (int i = simulating.Count - 1; i >= 0; i--)
        {
            Corpse corpse = simulating[i];
            if (corpse.unit == null)
            {
                Destroy(corpse.physicsRoot);
                corpses.Remove(corpse);
                simulating.RemoveAt(i);
                continue;
            }
            bool stopped = true;
            foreach (Limb limb in corpse.limbs)
                if (limb.body != null && !limb.body.IsSleeping() &&
                    (limb.body.linearVelocity.sqrMagnitude > settleSpeed * settleSpeed ||
                     limb.body.angularVelocity.sqrMagnitude > settleAngularSpeed * settleAngularSpeed))
                    stopped = false;
            corpse.settledTime = stopped ? corpse.settledTime + Time.fixedDeltaTime : 0f;
            if (corpse.settledTime < settleDelay && Time.time - corpse.createdAt < maximumPhysicsDuration)
                continue;
            CopyPose(corpse);
            Destroy(corpse.physicsRoot);
            simulating.RemoveAt(i);
        }
    }

    public void ClearAllRagdolls()
    {
        foreach (Corpse corpse in corpses)
        {
            if (corpse.physicsRoot != null) Destroy(corpse.physicsRoot);
            if (corpse.unit != null) Destroy(corpse.unit);
        }
        corpses.Clear();
        simulating.Clear();
    }

    private void OnDestroy()
    {
        ClearAllRagdolls();
        if (Instance == this) Instance = null;
    }
}

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ProceduralSkeletonAwakening : MonoBehaviour
{
    private readonly List<SkeletonBone> deathBones = new List<SkeletonBone>();
    private bool deathBonesPrepared;

    public IReadOnlyList<SkeletonBone> GetDeathBones()
    {
        PrepareDeathBones();
        return deathBones;
    }

    private void PrepareDeathBones()
    {
        if (deathBonesPrepared)
            return;
        deathBonesPrepared = true;
        PrepareDeathBone(rightArm);
        PrepareDeathBone(leftArm);
        PrepareDeathBone(body);
        PrepareDeathBone(leftLeg);
        PrepareDeathBone(rightLeg);
        PrepareDeathBone(skull);
    }

    private void PrepareDeathBone(BodyPart part)
    {
        if (part == null)
            return;
        SkeletonBone bone = SkeletonBone.CreateHidden(part.renderer, part.bone);
        if (bone != null)
            deathBones.Add(bone);
    }

    // ============================================================
    // BODY PART
    // ============================================================

    [System.Serializable]
    private class BodyPart
    {
        [Tooltip("SkinnedMeshRenderer belonging to this body part.")]
        public SkinnedMeshRenderer renderer;

        [Tooltip("Bone controlled by the procedural animation.")]
        public Transform bone;

        [Tooltip(
            "Shuriken particle system played when this bone "
            + "reaches its break position."
        )]
        public ParticleSystem breakParticles;

        [Header("Break Rotation")]

        [Tooltip(
            "Minimum ABSOLUTE LOCAL EULER ROTATION the bone can "
            + "break toward."
        )]
        public Vector3 breakRotationMin =
            new Vector3(-25f, -25f, -25f);

        [Tooltip(
            "Maximum ABSOLUTE LOCAL EULER ROTATION the bone can "
            + "break toward."
        )]
        public Vector3 breakRotationMax =
            new Vector3(25f, 25f, 25f);

        // --------------------------------------------------------
        // RUNTIME
        // --------------------------------------------------------

        [HideInInspector]
        public bool active;

        [HideInInspector]
        public float influence;

        [HideInInspector]
        public Quaternion startRotation;

        [HideInInspector]
        public Quaternion targetRotation;

        [HideInInspector]
        public float returnStartInfluence;

        [HideInInspector]
        public float timer;

        [HideInInspector]
        public float breakDuration;

        [HideInInspector]
        public float lingerDuration;

        [HideInInspector]
        public float returnDuration;

        [HideInInspector]
        public int phase;
    }


    // ============================================================
    // BODY PARTS
    // ============================================================

    [Header("Body Parts")]

    [SerializeField]
    private BodyPart rightArm;

    [SerializeField]
    private BodyPart leftArm;

    [SerializeField]
    private BodyPart body;

    [SerializeField]
    private BodyPart leftLeg;

    [SerializeField]
    private BodyPart rightLeg;

    [SerializeField]
    private BodyPart skull;


    // ============================================================
    // START TIMING
    // ============================================================

    [Header("Start Timing")]

    [Tooltip(
        "Minimum delay before the first upper-body part starts."
    )]
    [SerializeField]
    private float minimumStartDelay = 0.1f;

    [Tooltip(
        "Maximum delay before the first upper-body part starts."
    )]
    [SerializeField]
    private float maximumStartDelay = 0.35f;

    [Tooltip(
        "Minimum time between upper-body parts starting."
    )]
    [SerializeField]
    private float minimumStartGap = 0.15f;

    [Tooltip(
        "Maximum time between upper-body parts starting."
    )]
    [SerializeField]
    private float maximumStartGap = 0.45f;


    // ============================================================
    // BREAK
    // ============================================================

    [Header("Break")]

    [Tooltip(
        "Minimum time spent smoothly moving into the broken pose."
    )]
    [SerializeField]
    private float minimumBreakDuration = 0.2f;

    [Tooltip(
        "Maximum time spent smoothly moving into the broken pose."
    )]
    [SerializeField]
    private float maximumBreakDuration = 0.45f;

    [Tooltip(
        "Minimum time the broken pose is held."
    )]
    [SerializeField]
    private float minimumLingerDuration = 0.15f;

    [Tooltip(
        "Maximum time the broken pose is held."
    )]
    [SerializeField]
    private float maximumLingerDuration = 0.4f;

    [Tooltip(
        "Minimum time spent smoothly returning to the Animator."
    )]
    [SerializeField]
    private float minimumReturnDuration = 0.25f;

    [Tooltip(
        "Maximum time spent smoothly returning to the Animator."
    )]
    [SerializeField]
    private float maximumReturnDuration = 0.5f;


    // ============================================================
    // GOLD
    // ============================================================

    [Header("Gold")]

    [Tooltip(
        "Shader property controlling the gold amount."
    )]
    [SerializeField]
    private string goldBlendProperty = "_GoldBlend";

    [Tooltip(
        "How long it takes for the legs to fade from gold to bone."
        + " Upper-body parts fade according to their break duration."
    )]
    [SerializeField]
    private float goldFadeDuration = 0.3f;


    // ============================================================
    // RANDOMIZATION
    // ============================================================

    [Header("Randomization")]

    [Tooltip(
        "Randomize which upper-body parts break free first."
    )]
    [SerializeField]
    private bool randomizeOrder = true;


    // ============================================================
    // INTERNAL
    // ============================================================

    private MaterialPropertyBlock propertyBlock;

    private int goldBlendID;

    private bool isPlaying;

    private Coroutine routine;


    // ============================================================
    // AWAKE
    // ============================================================

    private void Awake()
    {
        PrepareDeathBones();

        propertyBlock =
            new MaterialPropertyBlock();

        goldBlendID =
            Shader.PropertyToID(
                goldBlendProperty);


        // --------------------------------------------------------
        // RESET PARTICLES
        // --------------------------------------------------------

        StopBreakParticles(
            rightArm);

        StopBreakParticles(
            leftArm);

        StopBreakParticles(
            body);

        StopBreakParticles(
            skull);
    }


    // ============================================================
    // BEGIN
    // ============================================================

    public void Begin()
    {
        if (isPlaying)
            return;

        if (routine != null)
        {
            StopCoroutine(
                routine);
        }

        // --------------------------------------------------------
        // RESET PARTICLES
        // --------------------------------------------------------

        StopBreakParticles(
            rightArm);

        StopBreakParticles(
            leftArm);

        StopBreakParticles(
            body);

        StopBreakParticles(
            skull);


        routine =
            StartCoroutine(
                ProceduralRoutine());
    }


    // ============================================================
    // MAIN ROUTINE
    // ============================================================

    private IEnumerator ProceduralRoutine()
    {
        isPlaying = true;


        // --------------------------------------------------------
        // EVERYTHING STARTS GOLD
        // --------------------------------------------------------

        BodyPart[] allParts =
        {
            rightArm,
            leftArm,
            body,
            leftLeg,
            rightLeg,
            skull
        };


        for (int i = 0;
             i < allParts.Length;
             i++)
        {
            SetGold(
                allParts[i],
                1f);
        }


        // --------------------------------------------------------
        // LEGS
        // --------------------------------------------------------

        StartCoroutine(
            FadeGold(
                leftLeg));

        StartCoroutine(
            FadeGold(
                rightLeg));


        // --------------------------------------------------------
        // UPPER BODY
        // --------------------------------------------------------

        List<BodyPart> upperBody =
            new List<BodyPart>
            {
                rightArm,
                leftArm,
                body,
                skull
            };


        upperBody.RemoveAll(
            part =>
                part == null ||
                part.bone == null);


        // --------------------------------------------------------
        // RANDOMIZE ORDER
        // --------------------------------------------------------

        if (randomizeOrder)
        {
            Shuffle(
                upperBody);
        }


        // --------------------------------------------------------
        // START RANDOMIZED SEQUENCE
        // --------------------------------------------------------

        StartCoroutine(
            StartUpperBodySequence(
                upperBody));


        // --------------------------------------------------------
        // WAIT FOR EVERYTHING
        // --------------------------------------------------------

        while (true)
        {
            bool finished = true;


            for (int i = 0;
                 i < upperBody.Count;
                 i++)
            {
                BodyPart part =
                    upperBody[i];


                if (part.active ||
                    GetGold(part) > 0.001f)
                {
                    finished = false;
                    break;
                }
            }


            if (finished)
                break;


            yield return null;
        }


        // --------------------------------------------------------
        // COMPLETE
        // --------------------------------------------------------

        isPlaying = false;

        routine = null;
    }


    // ============================================================
    // UPPER BODY SEQUENCE
    // ============================================================

    private IEnumerator StartUpperBodySequence(
        List<BodyPart> upperBody)
    {
        float initialDelay =
            Random.Range(
                minimumStartDelay,
                maximumStartDelay);


        if (initialDelay > 0f)
        {
            yield return new WaitForSeconds(
                initialDelay);
        }


        for (int i = 0;
             i < upperBody.Count;
             i++)
        {
            BodyPart part =
                upperBody[i];


            StartCoroutine(
                StartBodyPart(
                    part));


            if (i < upperBody.Count - 1)
            {
                float gap =
                    Random.Range(
                        minimumStartGap,
                        maximumStartGap);


                if (gap > 0f)
                {
                    yield return new WaitForSeconds(
                        gap);
                }
            }
        }
    }


    // ============================================================
    // START BODY PART
    // ============================================================

    private IEnumerator StartBodyPart(
        BodyPart part)
    {
        if (part == null ||
            part.bone == null)
        {
            yield break;
        }


        // --------------------------------------------------------
        // INITIALIZE
        // --------------------------------------------------------

        part.active = true;

        part.influence = 0f;

        part.timer = 0f;


        // --------------------------------------------------------
        // RANDOM DURATIONS
        // --------------------------------------------------------

        part.breakDuration =
            Random.Range(
                minimumBreakDuration,
                maximumBreakDuration);

        part.lingerDuration =
            Random.Range(
                minimumLingerDuration,
                maximumLingerDuration);

        part.returnDuration =
            Random.Range(
                minimumReturnDuration,
                maximumReturnDuration);


        // --------------------------------------------------------
        // CAPTURE CURRENT ANIMATOR POSE
        // --------------------------------------------------------

        part.startRotation =
            part.bone.localRotation;


        // --------------------------------------------------------
        // RANDOM ABSOLUTE TARGET ROTATION
        // --------------------------------------------------------

        Vector3 randomRotation =
            new Vector3(
                Random.Range(
                    part.breakRotationMin.x,
                    part.breakRotationMax.x),

                Random.Range(
                    part.breakRotationMin.y,
                    part.breakRotationMax.y),

                Random.Range(
                    part.breakRotationMin.z,
                    part.breakRotationMax.z));


        part.targetRotation =
            Quaternion.Euler(
                randomRotation);


        // --------------------------------------------------------
        // BREAK
        // --------------------------------------------------------

        part.phase = 0;


        while (part.active)
        {
            yield return null;
        }


        // --------------------------------------------------------
        // SAFETY
        // --------------------------------------------------------

        SetGold(
            part,
            0f);
    }


    // ============================================================
    // LATE UPDATE
    // ============================================================

    private void LateUpdate()
    {
        UpdateBodyPart(
            rightArm);

        UpdateBodyPart(
            leftArm);

        UpdateBodyPart(
            body);

        UpdateBodyPart(
            skull);
    }


    // ============================================================
    // UPDATE BODY PART
    // ============================================================

    private void UpdateBodyPart(
        BodyPart part)
    {
        if (part == null ||
            part.bone == null ||
            !part.active)
        {
            return;
        }


        // --------------------------------------------------------
        // TIMER
        // --------------------------------------------------------

        part.timer +=
            Time.deltaTime;


        // ========================================================
        // BREAK
        // ========================================================

        if (part.phase == 0)
        {
            float normalized =
                Mathf.Clamp01(
                    part.timer /
                    Mathf.Max(
                        0.001f,
                        part.breakDuration));


            float smooth =
                SmoothStep(
                    normalized);


            part.influence =
                smooth;


            // ----------------------------------------------------
            // GOLD FOLLOWS BREAK
            // ----------------------------------------------------

            SetGold(
                part,
                1f - smooth);


            // ----------------------------------------------------
            // MOVE TO BREAK POSITION
            // ----------------------------------------------------

            part.bone.localRotation =
                Quaternion.Slerp(
                    part.startRotation,
                    part.targetRotation,
                    smooth);


            // ----------------------------------------------------
            // REACHED BREAK POSITION
            // ----------------------------------------------------

            if (normalized >= 1f)
            {
                part.influence = 1f;

                part.bone.localRotation =
                    part.targetRotation;

                SetGold(
                    part,
                    0f);


                // ------------------------------------------------
                // PLAY BONE-SPECIFIC PARTICLE
                // ------------------------------------------------

                PlayBreakParticles(
                    part);


                // ------------------------------------------------
                // ENTER LINGER
                // ------------------------------------------------

                part.phase = 1;

                part.timer = 0f;
            }

            return;
        }


        // ========================================================
        // LINGER
        // ========================================================

        if (part.phase == 1)
        {
            part.influence = 1f;

            part.bone.localRotation =
                part.targetRotation;

            SetGold(
                part,
                0f);


            if (part.timer >=
                part.lingerDuration)
            {
                part.phase = 2;

                part.timer = 0f;

                part.returnStartInfluence = 1f;
            }

            return;
        }


        // ========================================================
        // RETURN
        // ========================================================

        if (part.phase == 2)
        {
            float normalized =
                Mathf.Clamp01(
                    part.timer /
                    Mathf.Max(
                        0.001f,
                        part.returnDuration));


            float smooth =
                SmoothStep(
                    normalized);


            part.influence =
                Mathf.Lerp(
                    part.returnStartInfluence,
                    0f,
                    smooth);


            SetGold(
                part,
                0f);


            // ----------------------------------------------------
            // CURRENT ANIMATOR POSE
            // ----------------------------------------------------

            Quaternion animatorRotation =
                part.bone.localRotation;


            part.bone.localRotation =
                Quaternion.Slerp(
                    part.targetRotation,
                    animatorRotation,
                    smooth);


            // ----------------------------------------------------
            // RETURN COMPLETE
            // ----------------------------------------------------

            if (normalized >= 1f)
            {
                part.influence = 0f;

                part.active = false;

                SetGold(
                    part,
                    0f);

                return;
            }
        }
    }


    // ============================================================
    // PARTICLES
    // ============================================================

    private void PlayBreakParticles(
        BodyPart part)
    {
        if (part == null ||
            part.breakParticles == null)
        {
            return;
        }


        ParticleSystem particles =
            part.breakParticles;


        // --------------------------------------------------------
        // RESET
        // --------------------------------------------------------
        //
        // This makes sure a previous play doesn't affect this one.
        // --------------------------------------------------------

        particles.Stop(
            true,
            ParticleSystemStopBehavior.StopEmittingAndClear);


        particles.Play();
    }


    // ============================================================
    // STOP PARTICLES
    // ============================================================

    private void StopBreakParticles(
        BodyPart part)
    {
        if (part == null ||
            part.breakParticles == null)
        {
            return;
        }


        part.breakParticles.Stop(
            true,
            ParticleSystemStopBehavior.StopEmittingAndClear);
    }


    // ============================================================
    // SMOOTH STEP
    // ============================================================

    private float SmoothStep(
        float value)
    {
        value =
            Mathf.Clamp01(
                value);


        return
            value *
            value *
            (3f -
             2f *
             value);
    }


    // ============================================================
    // GOLD FADE
    // ============================================================

    private IEnumerator FadeGold(
        BodyPart part)
    {
        if (part == null ||
            part.renderer == null)
        {
            yield break;
        }


        float timer = 0f;


        float duration =
            Mathf.Max(
                0.001f,
                goldFadeDuration);


        while (timer < duration)
        {
            timer +=
                Time.deltaTime;


            float normalized =
                Mathf.Clamp01(
                    timer /
                    duration);


            SetGold(
                part,
                Mathf.Lerp(
                    1f,
                    0f,
                    normalized));


            yield return null;
        }


        SetGold(
            part,
            0f);
    }


    // ============================================================
    // GOLD
    // ============================================================

    private void SetGold(
        BodyPart part,
        float value)
    {
        if (part == null ||
            part.renderer == null)
        {
            return;
        }


        part.renderer.GetPropertyBlock(
            propertyBlock);


        propertyBlock.SetFloat(
            goldBlendID,
            Mathf.Clamp01(
                value));


        part.renderer.SetPropertyBlock(
            propertyBlock);
    }


    // ============================================================
    // GET GOLD
    // ============================================================

    private float GetGold(
        BodyPart part)
    {
        if (part == null ||
            part.renderer == null)
        {
            return 0f;
        }


        part.renderer.GetPropertyBlock(
            propertyBlock);


        return propertyBlock.GetFloat(
            goldBlendID);
    }


    // ============================================================
    // SHUFFLE
    // ============================================================

    private void Shuffle(
        List<BodyPart> list)
    {
        for (int i = list.Count - 1;
             i > 0;
             i--)
        {
            int randomIndex =
                Random.Range(
                    0,
                    i + 1);


            BodyPart temporary =
                list[i];


            list[i] =
                list[randomIndex];


            list[randomIndex] =
                temporary;
        }
    }


    // ============================================================
    // STATE
    // ============================================================

    public bool IsPlaying =>
        isPlaying;
}

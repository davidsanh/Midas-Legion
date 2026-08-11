using System.Collections;
using UnityEngine;


public class SkeletonVisuals : MonoBehaviour
{
    [SerializeField] private Transform awakeningTransform;


    [Header("Gold Shader")]
    [SerializeField] private string goldBlendProperty = "_GoldBlend";
    [SerializeField] private string skeletonSeedProperty = "_SkeletonSeed";


    [Header("Equipment")]
    [SerializeField] private Transform rightHandEquipment;
    [SerializeField] private Transform leftHandEquipment;

    [SerializeField] private Transform rightHandBone;
    [SerializeField] private Transform leftHandBone;


    private Renderer[] renderers;
    private MaterialPropertyBlock propertyBlock;


    private int goldBlendID;
    private int skeletonSeedID;


    private float currentGoldBlend;



    [Header("Awakening Delay")]
    [SerializeField] private float minimumAwakeningDelay = 0f;
    [SerializeField] private float maximumAwakeningDelay = 1f;



    [Header("Battle Gold")]
    [SerializeField] private float minimumBattleGold = .2f;
    [SerializeField] private float maximumBattleGold = .4f;



    [Header("Awakening Gold")]
    [SerializeField] private float awakeningGoldFlash = 1f;

    [SerializeField]
    private AnimationCurve goldAwakeningCurve =
        AnimationCurve.EaseInOut(0, 0, 1, 1);



    [Header("Awakening Animation")]
    [SerializeField] private AnimationCurve awakeningCurve;

    [SerializeField] private float minimumAwakeningDuration = 0.8f;
    [SerializeField] private float maximumAwakeningDuration = 1.8f;



    [Header("Awakening Effects")]
    [SerializeField] private ParticleSystem awakeningPuff;

    [SerializeField] private GameObject platform;



    private SkeletonControls controls;



    private void Awake()
    {
        renderers = System.Array.FindAll(
            GetComponentsInChildren<Renderer>(true),
            renderer =>
                renderer is SkinnedMeshRenderer ||
                renderer is MeshRenderer
        );


        propertyBlock =
            new MaterialPropertyBlock();


        goldBlendID =
            Shader.PropertyToID(goldBlendProperty);


        skeletonSeedID =
            Shader.PropertyToID(skeletonSeedProperty);


        controls =
            GetComponentInParent<SkeletonControls>();


        SetSkeletonSeed();
    }



    public void SetPregameVisuals(bool enabled)
    {
        if (!enabled)
            return;


        ApplyGoldBlend(1f);
    }



    public void Awaken()
    {
        StartCoroutine(AwakeningRoutine());
    }



    private IEnumerator AwakeningRoutine()
    {
        // Random delay before this skeleton awakens
        float delay =
            Random.Range(
                minimumAwakeningDelay,
                maximumAwakeningDelay);


        yield return new WaitForSeconds(delay);



        // Trigger animator AFTER delay
        controls.SetState(UnitState.Awakening);



        float curveDuration =
            awakeningCurve.keys[
                awakeningCurve.length - 1
            ].time;


        float timer = 0f;



        float finalBattleGold =
            Random.Range(
                minimumBattleGold,
                maximumBattleGold);



        while (timer < curveDuration)
        {
            timer += Time.deltaTime;


            float normalizedTime =
                timer / curveDuration;



            // =========================
            // Awakening Movement
            // =========================

            float yPosition =
                awakeningCurve.Evaluate(timer);


            Vector3 position =
                awakeningTransform.localPosition;


            position.y = yPosition;


            awakeningTransform.localPosition =
                position;



            // =========================
            // Awakening Gold Pulse
            // =========================

            float goldCurveValue =
                goldAwakeningCurve.Evaluate(
                    normalizedTime);


            float goldValue =
                Mathf.Lerp(
                    finalBattleGold,
                    awakeningGoldFlash,
                    goldCurveValue);



            ApplyGoldBlend(goldValue);



            yield return null;
        }



        // Guarantee exact final position
        Vector3 finalPosition =
            awakeningTransform.localPosition;


        finalPosition.y =
            awakeningCurve.Evaluate(
                curveDuration);


        awakeningTransform.localPosition =
            finalPosition;



        // Guarantee final gold amount
        ApplyGoldBlend(finalBattleGold);



        if (awakeningPuff != null)
            awakeningPuff.Play();



        if (platform != null)
            platform.SetActive(false);



        controls?.FinishAwakening();
    }





    private void SetSkeletonSeed()
    {
        float seed =
            Random.Range(1f, 100f);


        foreach (Renderer renderer in renderers)
        {
            renderer.GetPropertyBlock(
                propertyBlock);


            propertyBlock.SetFloat(
                skeletonSeedID,
                seed);


            renderer.SetPropertyBlock(
                propertyBlock);
        }
    }





    private void ApplyGoldBlend(float value)
    {
        currentGoldBlend =
            Mathf.Clamp01(value);


        foreach (Renderer renderer in renderers)
        {
            renderer.GetPropertyBlock(
                propertyBlock);


            propertyBlock.SetFloat(
                goldBlendID,
                currentGoldBlend);


            renderer.SetPropertyBlock(
                propertyBlock);
        }
    }
}
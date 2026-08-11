using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class BoneCounterUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private TMP_Text boneText;
    [SerializeField] private Image boneImage;
    [SerializeField] private GameObject popObject;

    [Header("Counting Animation")]
    [SerializeField] private float countSpeed = 0.15f;

    [Header("Pop Effect")]
    [SerializeField] private float popScale = 1.25f;
    [SerializeField] private float popSpeed = 10f;

    [Header("Colors")]
    [SerializeField] private Color normalTextColor = Color.white;
    [SerializeField] private Color normalImageColor = Color.white;

    [SerializeField] private Color spentColor = Color.red;
    [SerializeField] private Color gainedColor = Color.green;

    [SerializeField] private float colorReturnSpeed = 8f;

    private int displayedBones;

    private Vector3 defaultScale;

    private Coroutine countRoutine;
    private Coroutine popRoutine;
    private Coroutine colorRoutine;


    private void Awake()
    {
        if (popObject != null)
            defaultScale = popObject.transform.localScale;
    }


    private void OnEnable()
    {
        SkeletonPlacementManager.OnBonesChanged += UpdateBones;
    }


    private void OnDisable()
    {
        SkeletonPlacementManager.OnBonesChanged -= UpdateBones;
    }


    private void Start()
    {
        if (SkeletonPlacementManager.Instance != null)
        {
            displayedBones = SkeletonPlacementManager.Instance.Bones;
            boneText.text = displayedBones.ToString();
        }
    }


    private void UpdateBones(int amount)
    {
        bool spent = amount < displayedBones;

        if (countRoutine != null)
            StopCoroutine(countRoutine);

        countRoutine = StartCoroutine(AnimateCounter(amount));


        if (popRoutine != null)
            StopCoroutine(popRoutine);

        popRoutine = StartCoroutine(PopEffect());


        if (colorRoutine != null)
            StopCoroutine(colorRoutine);

        colorRoutine = StartCoroutine(ColorEffect(
            spent ? spentColor : gainedColor
        ));
    }


    private IEnumerator AnimateCounter(int targetAmount)
    {
        while (displayedBones != targetAmount)
        {
            if (displayedBones < targetAmount)
                displayedBones++;
            else
                displayedBones--;

            boneText.text = displayedBones.ToString();

            yield return new WaitForSecondsRealtime(countSpeed);
        }
    }


    private IEnumerator PopEffect()
    {
        if (popObject == null)
            yield break;


        float timer = 0f;

        popObject.transform.localScale = defaultScale * popScale;


        while (timer < 1f)
        {
            timer += Time.unscaledDeltaTime * popSpeed;

            popObject.transform.localScale = Vector3.Lerp(
                defaultScale * popScale,
                defaultScale,
                timer
            );

            yield return null;
        }


        popObject.transform.localScale = defaultScale;
    }


    private IEnumerator ColorEffect(Color effectColor)
    {
        boneText.color = effectColor;

        if (boneImage != null)
            boneImage.color = effectColor;


        while (true)
        {
            boneText.color = Color.Lerp(
                boneText.color,
                normalTextColor,
                Time.unscaledDeltaTime * colorReturnSpeed
            );


            if (boneImage != null)
            {
                boneImage.color = Color.Lerp(
                    boneImage.color,
                    normalImageColor,
                    Time.unscaledDeltaTime * colorReturnSpeed
                );
            }


            if (Vector4.Distance(boneText.color, normalTextColor) < 0.01f)
            {
                boneText.color = normalTextColor;

                if (boneImage != null)
                    boneImage.color = normalImageColor;

                break;
            }


            yield return null;
        }
    }


    private void SetColor(Color color)
    {
        boneText.color = color;

        if (boneImage != null)
            boneImage.color = color;
    }


    private Color GetCurrentColor()
    {
        return boneText.color;
    }
}
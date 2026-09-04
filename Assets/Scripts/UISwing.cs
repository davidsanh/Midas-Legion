using UnityEngine;

public class UISwing : MonoBehaviour
{
    [Header("Swing Settings")]
    [SerializeField] private float swingAmount = 15f;
    [SerializeField] private float swingSpeed = 2f;

    private RectTransform rectTransform;
    private float startingRotation;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        startingRotation = rectTransform.localEulerAngles.z;
    }

    private void Update()
    {
        float swing = Mathf.Sin(Time.time * swingSpeed) * swingAmount;

        rectTransform.localRotation =
            Quaternion.Euler(0f, 0f, startingRotation + swing);
    }
}
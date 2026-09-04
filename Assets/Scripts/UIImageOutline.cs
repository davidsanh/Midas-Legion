using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class UIImageOutline : MonoBehaviour
{
    [Header("Outline")]

    [SerializeField]
    private Color outlineColor = Color.white;

    [SerializeField]
    [Range(0f, 20f)]
    private float outlineWidth = 2f;

    [SerializeField]
    [Range(0f, 1f)]
    private float outlineAlpha = 1f;


    private Image image;
    private Material material;


    private static readonly int OutlineColorID =
        Shader.PropertyToID("_OutlineColor");

    private static readonly int OutlineWidthID =
        Shader.PropertyToID("_OutlineWidth");

    private static readonly int OutlineAlphaID =
        Shader.PropertyToID("_OutlineAlpha");


    private void Awake()
    {
        image = GetComponent<Image>();

        CreateMaterial();
        UpdateMaterial();
    }


    private void OnEnable()
    {
        if (image == null)
            image = GetComponent<Image>();

        if (material == null)
            CreateMaterial();

        UpdateMaterial();
    }


    private void OnValidate()
    {
        if (image == null)
            image = GetComponent<Image>();

        if (material == null)
            return;

        UpdateMaterial();
    }


    private void CreateMaterial()
    {
        Shader shader =
            Shader.Find("Midas/UI Sprite Outline");

        if (shader == null)
        {
            Debug.LogError(
                "Midas/UI Sprite Outline shader could not be found.",
                this
            );

            return;
        }

        material = new Material(shader);

        material.name =
            image.name + " Outline Material";

        image.material = material;
    }


    private void UpdateMaterial()
    {
        if (material == null)
            return;

        material.SetColor(
            OutlineColorID,
            outlineColor
        );

        material.SetFloat(
            OutlineWidthID,
            outlineWidth
        );

        material.SetFloat(
            OutlineAlphaID,
            outlineAlpha
        );
    }


    private void OnDestroy()
    {
        if (material != null)
        {
            Destroy(material);
        }
    }
}
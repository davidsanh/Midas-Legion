using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
public class UnitTextureVariation : MonoBehaviour
{
    [Header("Variation")]
    [Tooltip("If enabled, this script will apply random textures and accessories.")]
    [SerializeField]
    private bool runVariation = true;

    [Header("Texture Options")]
    [Tooltip("Textures randomly selected for _Texture01 and _Texture02.")]
    [SerializeField]
    private List<Texture2D> textureOptions = new List<Texture2D>();

    [Header("Renderer")]
    [Tooltip("Renderer using the Unit Shader.")]
    [SerializeField]
    private Renderer targetRenderer;

    [Header("Hat Options")]
    [Tooltip("Chance that this unit receives a hat.")]
    [Range(0f, 100f)]
    [SerializeField]
    private float hatChance = 50f;

    [Tooltip("All available hat GameObjects. One will be randomly enabled if the chance succeeds.")]
    [SerializeField]
    private List<GameObject> hatOptions = new List<GameObject>();

    [Header("Bag Options")]
    [Tooltip("Chance that this unit receives a bag.")]
    [Range(0f, 100f)]
    [SerializeField]
    private float bagChance = 50f;

    [Tooltip("All available bag GameObjects. One will be randomly enabled if the chance succeeds.")]
    [SerializeField]
    private List<GameObject> bagOptions = new List<GameObject>();

    [Header("Tool Options")]
    [Tooltip("Chance that this unit receives a tool.")]
    [Range(0f, 100f)]
    [SerializeField]
    private float toolChance = 30f;

    [Tooltip("All available tool GameObjects. One will be randomly enabled if the chance succeeds.")]
    [SerializeField]
    private List<GameObject> toolOptions = new List<GameObject>();

    private static readonly int Texture01Property =
        Shader.PropertyToID("_Texture01");

    private static readonly int Texture02Property =
        Shader.PropertyToID("_Texture02");

    private void OnEnable()
    {
        if (!runVariation)
            return;

        ApplyRandomVariation();
    }

    private void ApplyRandomVariation()
    {
        if (!runVariation)
            return;

        ApplyRandomTextures();
        ApplyRandomHat();
        ApplyRandomBag();
        ApplyRandomTool();
    }

    private void ApplyRandomTextures()
    {
        if (targetRenderer == null)
            return;

        if (textureOptions == null || textureOptions.Count == 0)
            return;

        List<Texture2D> validTextures = new List<Texture2D>();

        foreach (Texture2D texture in textureOptions)
        {
            if (texture != null)
                validTextures.Add(texture);
        }

        if (validTextures.Count == 0)
            return;

        Material material;

        if (Application.isPlaying)
        {
            material = targetRenderer.material;
        }
        else
        {
            material = targetRenderer.sharedMaterial;
        }

        if (material == null)
            return;

        if (!material.HasProperty(Texture01Property))
        {
            Debug.LogWarning(
                "UnitTextureVariation: Target material does not have _Texture01.",
                this
            );

            return;
        }

        if (!material.HasProperty(Texture02Property))
        {
            Debug.LogWarning(
                "UnitTextureVariation: Target material does not have _Texture02.",
                this
            );

            return;
        }

        Texture2D randomTexture01 =
            validTextures[Random.Range(0, validTextures.Count)];

        Texture2D randomTexture02 =
            validTextures[Random.Range(0, validTextures.Count)];

        material.SetTexture(
            Texture01Property,
            randomTexture01
        );

        material.SetTexture(
            Texture02Property,
            randomTexture02
        );
    }

    private void ApplyRandomHat()
    {
        DisableAll(hatOptions);

        if (hatOptions == null || hatOptions.Count == 0)
            return;

        if (Random.Range(0f, 100f) >= hatChance)
            return;

        GameObject selectedHat = GetRandomValidObject(hatOptions);

        if (selectedHat != null)
            selectedHat.SetActive(true);
    }

    private void ApplyRandomBag()
    {
        DisableAll(bagOptions);

        if (bagOptions == null || bagOptions.Count == 0)
            return;

        if (Random.Range(0f, 100f) >= bagChance)
            return;

        GameObject selectedBag = GetRandomValidObject(bagOptions);

        if (selectedBag != null)
            selectedBag.SetActive(true);
    }

    private void ApplyRandomTool()
    {
        DisableAll(toolOptions);

        if (toolOptions == null || toolOptions.Count == 0)
            return;

        if (Random.Range(0f, 100f) >= toolChance)
            return;

        GameObject selectedTool = GetRandomValidObject(toolOptions);

        if (selectedTool != null)
            selectedTool.SetActive(true);
    }

    private GameObject GetRandomValidObject(List<GameObject> options)
    {
        if (options == null || options.Count == 0)
            return null;

        List<GameObject> validObjects = new List<GameObject>();

        foreach (GameObject option in options)
        {
            if (option != null)
                validObjects.Add(option);
        }

        if (validObjects.Count == 0)
            return null;

        return validObjects[
            Random.Range(0, validObjects.Count)
        ];
    }

    private void DisableAll(List<GameObject> options)
    {
        if (options == null)
            return;

        foreach (GameObject option in options)
        {
            if (option != null)
                option.SetActive(false);
        }
    }
}
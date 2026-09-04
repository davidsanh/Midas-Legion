using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
public class UnitTextureVariation : MonoBehaviour
{
    // ============================================================
    // TEXTURE OPTIONS
    // ============================================================

    [Header("Texture Options")]
    [Tooltip("Textures randomly selected for both _Texture01 and _Texture02.")]
    [SerializeField]
    private List<Texture2D> textureOptions = new List<Texture2D>();


    // ============================================================
    // RENDERER
    // ============================================================

    [Header("Renderer")]
    [Tooltip("Renderer using the texture variation shader.")]
    [SerializeField]
    private Renderer targetRenderer;


    // ============================================================
    // HAT OPTIONS
    // ============================================================

    [Header("Hat Options")]
    [Tooltip("Chance that this Commoner receives a hat.")]
    [Range(0f, 100f)]
    [SerializeField]
    private float hatChance = 50f;

    [Tooltip("All available hat GameObjects. One will be randomly enabled if the chance succeeds.")]
    [SerializeField]
    private List<GameObject> hatOptions = new List<GameObject>();


    // ============================================================
    // BAG OPTIONS
    // ============================================================

    [Header("Bag Options")]
    [Tooltip("Chance that this Commoner receives a bag.")]
    [Range(0f, 100f)]
    [SerializeField]
    private float bagChance = 50f;

    [Tooltip("All available bag GameObjects. One will be randomly enabled if the chance succeeds.")]
    [SerializeField]
    private List<GameObject> bagOptions = new List<GameObject>();


    // ============================================================
    // TOOL OPTIONS
    // ============================================================

    [Header("Tool Options")]
    [Tooltip("Chance that this Commoner receives a tool.")]
    [Range(0f, 100f)]
    [SerializeField]
    private float toolChance = 30f;

    [Tooltip("All available tool GameObjects. One will be randomly enabled if the chance succeeds.")]
    [SerializeField]
    private List<GameObject> toolOptions = new List<GameObject>();


    // ============================================================
    // SHADER PROPERTIES
    // ============================================================

    private static readonly int Texture01Property =
        Shader.PropertyToID("_Texture01");

    private static readonly int Texture02Property =
        Shader.PropertyToID("_Texture02");


    // ============================================================
    // PROPERTY BLOCK
    // ============================================================

    private MaterialPropertyBlock propertyBlock;


    // ============================================================
    // ENABLE
    // ============================================================

    private void OnEnable()
    {
        ApplyRandomVariation();
    }


    // ============================================================
    // APPLY RANDOM VARIATION
    // ============================================================

    private void ApplyRandomVariation()
    {
        ApplyRandomTextures();

        ApplyRandomHat();

        ApplyRandomBag();

        ApplyRandomTool();
    }


    // ============================================================
    // TEXTURES
    // ============================================================

    private void ApplyRandomTextures()
    {
        if (targetRenderer == null)
            return;

        if (textureOptions == null || textureOptions.Count == 0)
            return;

        if (propertyBlock == null)
            propertyBlock = new MaterialPropertyBlock();


        // --------------------------------------------------------
        // GET EXISTING PROPERTY BLOCK
        // --------------------------------------------------------

        targetRenderer.GetPropertyBlock(propertyBlock);


        // --------------------------------------------------------
        // RANDOM TEXTURE 01
        // --------------------------------------------------------

        Texture2D randomTexture01 =
            textureOptions[
                Random.Range(0, textureOptions.Count)
            ];


        // --------------------------------------------------------
        // RANDOM TEXTURE 02
        // --------------------------------------------------------

        Texture2D randomTexture02 =
            textureOptions[
                Random.Range(0, textureOptions.Count)
            ];


        // --------------------------------------------------------
        // ASSIGN
        // --------------------------------------------------------

        propertyBlock.SetTexture(
            Texture01Property,
            randomTexture01
        );

        propertyBlock.SetTexture(
            Texture02Property,
            randomTexture02
        );


        // --------------------------------------------------------
        // APPLY
        // --------------------------------------------------------

        targetRenderer.SetPropertyBlock(propertyBlock);
    }


    // ============================================================
    // HAT
    // ============================================================

    private void ApplyRandomHat()
    {
        DisableAll(hatOptions);


        if (hatOptions == null || hatOptions.Count == 0)
            return;


        // --------------------------------------------------------
        // CHANCE ROLL
        // --------------------------------------------------------

        if (Random.Range(0f, 100f) >= hatChance)
            return;


        // --------------------------------------------------------
        // RANDOM HAT
        // --------------------------------------------------------

        int randomIndex =
            Random.Range(0, hatOptions.Count);


        GameObject selectedHat =
            hatOptions[randomIndex];


        if (selectedHat != null)
            selectedHat.SetActive(true);
    }


    // ============================================================
    // BAG
    // ============================================================

    private void ApplyRandomBag()
    {
        DisableAll(bagOptions);


        if (bagOptions == null || bagOptions.Count == 0)
            return;


        // --------------------------------------------------------
        // CHANCE ROLL
        // --------------------------------------------------------

        if (Random.Range(0f, 100f) >= bagChance)
            return;


        // --------------------------------------------------------
        // RANDOM BAG
        // --------------------------------------------------------

        int randomIndex =
            Random.Range(0, bagOptions.Count);


        GameObject selectedBag =
            bagOptions[randomIndex];


        if (selectedBag != null)
            selectedBag.SetActive(true);
    }


    // ============================================================
    // TOOL
    // ============================================================

    private void ApplyRandomTool()
    {
        DisableAll(toolOptions);


        if (toolOptions == null || toolOptions.Count == 0)
            return;


        // --------------------------------------------------------
        // CHANCE ROLL
        // --------------------------------------------------------

        if (Random.Range(0f, 100f) >= toolChance)
            return;


        // --------------------------------------------------------
        // RANDOM TOOL
        // --------------------------------------------------------

        int randomIndex =
            Random.Range(0, toolOptions.Count);


        GameObject selectedTool =
            toolOptions[randomIndex];


        if (selectedTool != null)
            selectedTool.SetActive(true);
    }


    // ============================================================
    // DISABLE ALL
    // ============================================================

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
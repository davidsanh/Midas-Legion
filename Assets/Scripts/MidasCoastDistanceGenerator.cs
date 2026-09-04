#if UNITY_EDITOR

using UnityEngine;
using UnityEditor;
using System.IO;

[ExecuteAlways]
public class MidasCoastDistanceGenerator : MonoBehaviour
{
    // ============================================================
    // MASK
    // ============================================================

    [Header("Land / Ocean Mask")]

    [SerializeField]
    private Texture2D landOceanMask;


    // ============================================================
    // OUTPUT
    // ============================================================

    [Header("Output")]

    [SerializeField]
    private int resolution = 1024;

    [SerializeField]
    private string outputFileName = "Midas_CoastDistance.png";


    // ============================================================
    // DISTANCE
    // ============================================================

    [Header("Distance")]

    [Tooltip(
        "How far the white coastline fades outward into the ocean."
    )]

    [SerializeField]
    private float fadeDistance = 0.1f;


    [Tooltip(
        "How far the white coastline fades inward into the land."
    )]

    [SerializeField]
    private float inwardFadeDistance = 0.01f;


    // ============================================================
    // MATERIAL
    // ============================================================

    [Header("Material")]

    [SerializeField]
    private Material targetMaterial;

    [SerializeField]
    private bool autoAssignToMaterial = true;


    // ============================================================
    // GENERATE
    // ============================================================

    [ContextMenu("Generate Coast Distance PNG")]
    public void Generate()
    {
        if (landOceanMask == null)
        {
            Debug.LogError(
                "Midas Coast Distance: No Land/Ocean Mask assigned."
            );

            return;
        }


        if (!landOceanMask.isReadable)
        {
            Debug.LogError(
                "Midas Coast Distance: Land/Ocean Mask must have " +
                "Read/Write enabled in its import settings."
            );

            return;
        }


        resolution =
            Mathf.Max(
                16,
                resolution
            );


        fadeDistance =
            Mathf.Max(
                0.000001f,
                fadeDistance
            );


        inwardFadeDistance =
            Mathf.Max(
                0.000001f,
                inwardFadeDistance
            );


        Debug.Log(
            "Midas Coast Distance: Generating " +
            resolution +
            "x" +
            resolution +
            "distance field..."
        );


        // ========================================================
        // SAMPLE MASK
        // ========================================================

        Color[] maskPixels =
            landOceanMask.GetPixels(
                0
            );


        int sourceWidth =
            landOceanMask.width;


        int sourceHeight =
            landOceanMask.height;


        // ========================================================
        // CREATE BINARY MASK
        // ========================================================

        bool[] land =
            new bool[
                resolution *
                resolution
            ];


        for (int y = 0; y < resolution; y++)
        {
            float v =
                resolution <= 1
                    ? 0f
                    : (float)y /
                      (resolution - 1);


            int sourceY =
                Mathf.Clamp(
                    Mathf.RoundToInt(
                        v *
                        (sourceHeight - 1)
                    ),
                    0,
                    sourceHeight - 1
                );


            for (int x = 0; x < resolution; x++)
            {
                float u =
                    resolution <= 1
                        ? 0f
                        : (float)x /
                          (resolution - 1);


                int sourceX =
                    Mathf.Clamp(
                        Mathf.RoundToInt(
                            u *
                            (sourceWidth - 1)
                        ),
                        0,
                        sourceWidth - 1
                    );


                Color pixel =
                    maskPixels[
                        sourceY *
                        sourceWidth +
                        sourceX
                    ];


                land[
                    y *
                    resolution +
                    x
                ] =
                    pixel.r >= 0.5f;
            }
        }


        // ========================================================
        // FIND COASTLINE PIXELS
        // ========================================================

        /*
         * We create TWO coastline masks.
         *
         * oceanCoast:
         *     Ocean pixels directly touching land.
         *
         * landCoast:
         *     Land pixels directly touching ocean.
         *
         * Both represent distance = 0.
         *
         * Therefore both sides of the coastline can begin WHITE.
         */

        bool[] oceanCoast =
            new bool[
                resolution *
                resolution
            ];


        bool[] landCoast =
            new bool[
                resolution *
                resolution
            ];


        for (int y = 0; y < resolution; y++)
        {
            for (int x = 0; x < resolution; x++)
            {
                int index =
                    y *
                    resolution +
                    x;


                bool currentLand =
                    land[index];


                bool adjacentLand =
                    false;


                bool adjacentOcean =
                    false;


                // ------------------------------------------------
                // LEFT
                // ------------------------------------------------

                if (x > 0)
                {
                    bool neighbor =
                        land[index - 1];

                    if (neighbor)
                        adjacentLand = true;
                    else
                        adjacentOcean = true;
                }


                // ------------------------------------------------
                // RIGHT
                // ------------------------------------------------

                if (x < resolution - 1)
                {
                    bool neighbor =
                        land[index + 1];

                    if (neighbor)
                        adjacentLand = true;
                    else
                        adjacentOcean = true;
                }


                // ------------------------------------------------
                // DOWN
                // ------------------------------------------------

                if (y > 0)
                {
                    bool neighbor =
                        land[index - resolution];

                    if (neighbor)
                        adjacentLand = true;
                    else
                        adjacentOcean = true;
                }


                // ------------------------------------------------
                // UP
                // ------------------------------------------------

                if (y < resolution - 1)
                {
                    bool neighbor =
                        land[index + resolution];

                    if (neighbor)
                        adjacentLand = true;
                    else
                        adjacentOcean = true;
                }


                // ------------------------------------------------
                // OCEAN COAST
                // ------------------------------------------------

                if (!currentLand && adjacentLand)
                {
                    oceanCoast[index] =
                        true;
                }


                // ------------------------------------------------
                // LAND COAST
                // ------------------------------------------------

                if (currentLand && adjacentOcean)
                {
                    landCoast[index] =
                        true;
                }
            }
        }


        // ========================================================
        // OCEAN DISTANCE FIELD
        // ========================================================

        float[] oceanDistanceSquared =
            new float[
                resolution *
                resolution
            ];


        // ========================================================
        // LAND DISTANCE FIELD
        // ========================================================

        float[] landDistanceSquared =
            new float[
                resolution *
                resolution
            ];


        const float INF =
            1000000000f;


        // ========================================================
        // INITIALIZE DISTANCE FIELDS
        // ========================================================

        for (int i = 0; i < oceanDistanceSquared.Length; i++)
        {
            oceanDistanceSquared[i] =
                oceanCoast[i]
                    ? 0f
                    : INF;


            landDistanceSquared[i] =
                landCoast[i]
                    ? 0f
                    : INF;
        }


        // ========================================================
        // HORIZONTAL PASS
        // ========================================================

        float[] rowInput =
            new float[
                resolution
            ];


        float[] rowOutput =
            new float[
                resolution
            ];


        // --------------------------------------------------------
        // OCEAN
        // --------------------------------------------------------

        for (int y = 0; y < resolution; y++)
        {
            int offset =
                y *
                resolution;


            for (int x = 0; x < resolution; x++)
            {
                rowInput[x] =
                    oceanDistanceSquared[
                        offset +
                        x
                    ];
            }


            DistanceTransform1D(
                rowInput,
                rowOutput,
                resolution
            );


            for (int x = 0; x < resolution; x++)
            {
                oceanDistanceSquared[
                    offset +
                    x
                ] =
                    rowOutput[x];
            }
        }


        // --------------------------------------------------------
        // LAND
        // --------------------------------------------------------

        for (int y = 0; y < resolution; y++)
        {
            int offset =
                y *
                resolution;


            for (int x = 0; x < resolution; x++)
            {
                rowInput[x] =
                    landDistanceSquared[
                        offset +
                        x
                    ];
            }


            DistanceTransform1D(
                rowInput,
                rowOutput,
                resolution
            );


            for (int x = 0; x < resolution; x++)
            {
                landDistanceSquared[
                    offset +
                    x
                ] =
                    rowOutput[x];
            }
        }


        // ========================================================
        // VERTICAL PASS
        // ========================================================

        float[] columnInput =
            new float[
                resolution
            ];


        float[] columnOutput =
            new float[
                resolution
            ];


        // --------------------------------------------------------
        // OCEAN
        // --------------------------------------------------------

        for (int x = 0; x < resolution; x++)
        {
            for (int y = 0; y < resolution; y++)
            {
                columnInput[y] =
                    oceanDistanceSquared[
                        y *
                        resolution +
                        x
                    ];
            }


            DistanceTransform1D(
                columnInput,
                columnOutput,
                resolution
            );


            for (int y = 0; y < resolution; y++)
            {
                oceanDistanceSquared[
                    y *
                    resolution +
                    x
                ] =
                    columnOutput[y];
            }
        }


        // --------------------------------------------------------
        // LAND
        // --------------------------------------------------------

        for (int x = 0; x < resolution; x++)
        {
            for (int y = 0; y < resolution; y++)
            {
                columnInput[y] =
                    landDistanceSquared[
                        y *
                        resolution +
                        x
                    ];
            }


            DistanceTransform1D(
                columnInput,
                columnOutput,
                resolution
            );


            for (int y = 0; y < resolution; y++)
            {
                landDistanceSquared[
                    y *
                    resolution +
                    x
                ] =
                    columnOutput[y];
            }
        }


        // ========================================================
        // PIXEL -> UV
        // ========================================================

        float pixelToUV =
            1.0f /
            Mathf.Max(
                1,
                resolution - 1
            );


        // ========================================================
        // CREATE OUTPUT
        // ========================================================

        Texture2D output =
            new Texture2D(
                resolution,
                resolution,
                TextureFormat.R8,
                false,
                true
            );


        Color[] outputPixels =
            new Color[
                resolution *
                resolution
            ];


        // ========================================================
        // WRITE DISTANCE FIELD
        // ========================================================

        for (int y = 0; y < resolution; y++)
        {
            for (int x = 0; x < resolution; x++)
            {
                int index =
                    y *
                    resolution +
                    x;


                // =================================================
                // OCEAN
                // =================================================

                if (!land[index])
                {
                    float pixelDistance =
                        Mathf.Sqrt(
                            oceanDistanceSquared[index]
                        );


                    float uvDistance =
                        pixelDistance *
                        pixelToUV;


                    /*
                     * OCEAN:
                     *
                     * Coast:
                     *     WHITE
                     *
                     * Farther ocean:
                     *     WHITE -> BLACK
                     */

                    float value =
                        1.0f -
                        Mathf.Clamp01(
                            uvDistance /
                            fadeDistance
                        );


                    outputPixels[index] =
                        new Color(
                            value,
                            value,
                            value,
                            1f
                        );


                    continue;
                }


                // =================================================
                // LAND
                // =================================================

                float landPixelDistance =
                    Mathf.Sqrt(
                        landDistanceSquared[index]
                    );


                float landUVDistance =
                    landPixelDistance *
                    pixelToUV;


                /*
                 * LAND:
                 *
                 * Coast:
                 *     WHITE
                 *
                 * Moving inward:
                 *     WHITE -> BLACK
                 *
                 * This creates a very small fade on the
                 * land side of the coastline.
                 */

                float landValue =
                    1.0f -
                    Mathf.Clamp01(
                        landUVDistance /
                        inwardFadeDistance
                    );


                outputPixels[index] =
                    new Color(
                        landValue,
                        landValue,
                        landValue,
                        1f
                    );
            }
        }


        // ========================================================
        // APPLY
        // ========================================================

        output.SetPixels(
            outputPixels
        );


        output.Apply(
            false,
            false
        );


        // ========================================================
        // SAVE
        // ========================================================

        string path =
            Path.Combine(
                Application.dataPath,
                outputFileName
            );


        byte[] png =
            output.EncodeToPNG();


        File.WriteAllBytes(
            path,
            png
        );


        DestroyImmediate(
            output
        );


        // ========================================================
        // IMPORT
        // ========================================================

        AssetDatabase.Refresh();


        string assetPath =
            "Assets/" +
            outputFileName;


        TextureImporter importer =
            AssetImporter.GetAtPath(
                assetPath
            ) as TextureImporter;


        if (importer != null)
        {
            importer.textureType =
                TextureImporterType.Default;


            importer.sRGBTexture =
                false;


            importer.mipmapEnabled =
                false;


            importer.wrapMode =
                TextureWrapMode.Clamp;


            importer.filterMode =
                FilterMode.Bilinear;


            importer.isReadable =
                true;


            importer.SaveAndReimport();
        }


        // ========================================================
        // ASSIGN MATERIAL
        // ========================================================

        Texture2D generatedTexture =
            AssetDatabase.LoadAssetAtPath<Texture2D>(
                assetPath
            );


        if (
            autoAssignToMaterial &&
            targetMaterial != null &&
            generatedTexture != null
        )
        {
            if (
                targetMaterial.HasProperty(
                    "_CoastDistance"
                )
            )
            {
                targetMaterial.SetTexture(
                    "_CoastDistance",
                    generatedTexture
                );
            }
        }


        // ========================================================
        // DONE
        // ========================================================

        Debug.Log(
            "Midas Coast Distance: Generated successfully.\n" +
            "Coast = WHITE\n" +
            "Ocean = WHITE -> BLACK\n" +
            "Land = WHITE -> BLACK\n" +
            "Ocean Fade Distance = " +
            fadeDistance +
            "\n" +
            "Inward Fade Distance = " +
            inwardFadeDistance +
            "\n" +
            assetPath
        );
    }


    // ============================================================
    // 1D EUCLIDEAN DISTANCE TRANSFORM
    // ============================================================

    private static void DistanceTransform1D(
        float[] f,
        float[] d,
        int n
    )
    {
        int[] v =
            new int[n];


        float[] z =
            new float[n + 1];


        int k =
            0;


        v[0] =
            0;


        z[0] =
            float.NegativeInfinity;


        z[1] =
            float.PositiveInfinity;


        for (int q = 1; q < n; q++)
        {
            float s;


            while (true)
            {
                int vk =
                    v[k];


                s =
                    (
                        f[q] +
                        q * q -
                        (
                            f[vk] +
                            vk * vk
                        )
                    )
                    /
                    (
                        2f *
                        (q - vk)
                    );


                if (s > z[k])
                    break;


                k--;


                if (k < 0)
                {
                    k = 0;
                    break;
                }
            }


            k++;


            v[k] =
                q;


            z[k] =
                s;


            z[k + 1] =
                float.PositiveInfinity;
        }


        k = 0;


        for (int q = 0; q < n; q++)
        {
            while (
                z[k + 1] <
                q
            )
            {
                k++;
            }


            float difference =
                q -
                v[k];


            d[q] =
                difference *
                difference +
                f[v[k]];
        }
    }
}

#endif
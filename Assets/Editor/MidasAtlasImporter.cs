using System;
using System.IO;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;

// Import from the original PNGs so the player only needs the final array.
// Each layer retains its own complete mip chain. Only one source is decoded at a time.
[ScriptedImporter(1, "midasatlas")]
public sealed class MidasAtlasImporter : ScriptedImporter
{
    const int Size = 2048, Columns = 8, Rows = 4;

    public override void OnImportAsset(AssetImportContext ctx)
    {
        string folder = Path.GetDirectoryName(ctx.assetPath).Replace('\\', '/');
        var format = ctx.selectedBuildTarget switch
        {
            BuildTarget.Android or BuildTarget.iOS => TextureFormat.ASTC_4x4,
            _ => TextureFormat.BC7
        };
        var atlas = new Texture2DArray(Size, Size, Rows * Columns, format, true, false)
        {
            name = "World Map 8x4",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Trilinear,
            anisoLevel = 1
        };
        try
        {
            for (int layer = 0; layer < Rows * Columns; layer++)
            {
                string file = $"{folder}/R{layer / Columns + 1:D2}_C{layer % Columns + 1:D2}.png";
                ctx.DependsOnSourceAsset(file);
                var source = new Texture2D(2, 2, TextureFormat.RGBA32, true, false);
                try
                {
                    if (!source.LoadImage(File.ReadAllBytes(file), false) ||
                        source.width != Size || source.height != Size)
                        throw new InvalidDataException($"Expected a {Size} x {Size} PNG at {file}");
                    source.Apply(true, false);
                    EditorUtility.CompressTexture(source, format, TextureCompressionQuality.Normal);
                    if (source.format != format || source.mipmapCount != atlas.mipmapCount)
                        throw new InvalidDataException($"Invalid compressed mip chain for {file}");
                    for (int mip = 0; mip < atlas.mipmapCount; mip++)
                        atlas.SetPixelData(source.GetPixelData<byte>(mip), mip, layer);
                }
                finally { DestroyImmediate(source); }
            }
            atlas.Apply(false, true);
            ctx.AddObjectToAsset("atlas", atlas);
            ctx.SetMainObject(atlas);
        }
        catch
        {
            DestroyImmediate(atlas);
            throw;
        }
    }
}

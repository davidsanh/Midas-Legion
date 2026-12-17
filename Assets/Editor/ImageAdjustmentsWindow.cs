using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public sealed class ImageAdjustmentsWindow : EditorWindow
{
    private const string Menu = "Assets/Adjust Brightness and Contrast";
    [SerializeField] private Texture2D source;
    [SerializeField] private int brightness, contrast;
    private Texture2D preview;
    private Color32[] original, adjusted;
    private byte[] fileBytes;
    private string error;
    private bool live;
    private Sprite replacement;
    private readonly List<Image> images = new();
    private readonly List<RawImage> rawImages = new();

    [MenuItem(Menu, true)]
    private static bool CanOpen() => Supported(AssetDatabase.GetAssetPath(Selection.activeObject));

    private static bool Supported(string path)
    {
        return path.StartsWith("Assets/", StringComparison.Ordinal) &&
            Path.GetExtension(path).ToLowerInvariant() is ".png" or ".jpg" or ".jpeg";
    }

    [InitializeOnLoadMethod]
    private static void RegisterImporterButton()
    {
        Editor.finishedDefaultHeaderGUI += DrawImporterButton;
    }

    private static void DrawImporterButton(Editor editor)
    {
        if (editor.targets.Length != 1 || editor.target is not TextureImporter importer ||
            !Supported(importer.assetPath)) return;
        if (GUILayout.Button("Adjust Brightness and Contrast"))
            ShowImage(AssetDatabase.LoadAssetAtPath<Texture2D>(importer.assetPath));
    }

    [MenuItem(Menu)]
    [MenuItem("Tools/Image Adjustments")]
    private static void Open()
    {
        string path = AssetDatabase.GetAssetPath(Selection.activeObject);
        ShowImage(Supported(path) ? AssetDatabase.LoadAssetAtPath<Texture2D>(path) : null);
    }

    private static void ShowImage(Texture2D texture)
    {
        var window = GetWindow<ImageAdjustmentsWindow>("Image Adjustments");
        window.minSize = new Vector2(350, 430);
        if (texture && texture != window.source) window.Load(texture);
    }

    private void OnEnable()
    {
        EditorApplication.playModeStateChanged += PlayStateChanged;
        if (source) Load(source, false);
    }

    private void PlayStateChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.ExitingPlayMode) StopLive();
        Repaint();
    }

    private void OnDisable()
    {
        EditorApplication.playModeStateChanged -= PlayStateChanged;
        ClearPreview();
    }

    private void ClearPreview()
    {
        StopLive();
        if (preview) DestroyImmediate(preview);
        original = adjusted = null;
        fileBytes = null;
    }

    private static Texture2D Decode(byte[] bytes)
    {
        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        if (texture.LoadImage(bytes)) return texture;
        DestroyImmediate(texture);
        throw new InvalidDataException("Unity could not decode this image.");
    }

    private void Load(Texture2D texture, bool reset = true)
    {
        ClearPreview();
        source = texture;
        error = null;
        if (reset) brightness = contrast = 0;
        if (!source) return;
        string path = AssetDatabase.GetAssetPath(source);
        if (!Supported(path))
        {
            error = "Choose a PNG or JPEG file in Assets.";
            return;
        }

        Texture2D full = null;
        try
        {
            fileBytes = File.ReadAllBytes(path);
            full = Decode(fileBytes);
            var pixels = full.GetPixels32();
            // Bound the work per slider event. Apply always uses the original resolution.
            float scale = Mathf.Min(1f, 1024f / Mathf.Max(full.width, full.height));
            int w = Mathf.Max(1, Mathf.RoundToInt(full.width * scale));
            int h = Mathf.Max(1, Mathf.RoundToInt(full.height * scale));
            original = new Color32[w * h];
            int width = full.width, height = full.height;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    original[y * w + x] = pixels[(y * height / h) * width + x * width / w];

            adjusted = new Color32[original.Length];
            preview = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp
            };
            RefreshPreview();
        }
        catch (Exception e) { ClearPreview(); error = e.Message; }
        finally { if (full) DestroyImmediate(full); }
    }

    private static void Adjust(Color32[] input, Color32[] output, int brightness, int contrast)
    {
        var table = new byte[256];
        float gain = contrast < 0 ? 1 + contrast / 100f : 1 + contrast / 50f;
        for (int i = 0; i < table.Length; i++)
            table[i] = (byte)Mathf.Clamp(Mathf.RoundToInt(
                (i - 127.5f) * gain + 127.5f + brightness * 2.55f), 0, 255);

        for (int i = 0; i < input.Length; i++)
        {
            Color32 c = input[i];
            output[i] = new Color32(table[c.r], table[c.g], table[c.b], c.a);
        }
    }

    private void RefreshPreview()
    {
        Adjust(original, adjusted, brightness, contrast);
        preview.SetPixels32(adjusted);
        preview.Apply(false);
        EditorApplication.QueuePlayerLoopUpdate();
    }

    private void OnGUI()
    {
        var next = (Texture2D)EditorGUILayout.ObjectField("Source", source, typeof(Texture2D), false);
        if (next != source) Load(next);
        if (!source)
        {
            EditorGUILayout.HelpBox("Select a PNG or JPEG from Assets to preview adjustments.", MessageType.Info);
            return;
        }
        if (error != null) EditorGUILayout.HelpBox(error, MessageType.Error);
        if (GUILayout.Button("Reload Original")) Load(source);
        if (!preview) return;

        Rect area = GUILayoutUtility.GetRect(100, 120, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
        EditorGUI.DrawTextureTransparent(area, preview, ScaleMode.ScaleToFit);
        EditorGUI.BeginChangeCheck();
        brightness = EditorGUILayout.IntSlider("Brightness", brightness, -100, 100);
        contrast = EditorGUILayout.IntSlider("Contrast", contrast, -100, 100);
        if (EditorGUI.EndChangeCheck()) RefreshPreview();

        using (new EditorGUI.DisabledScope(!Application.isPlaying))
        {
            bool toggle = EditorGUILayout.ToggleLeft("Preview on UI in Play Mode", live);
            if (toggle != live)
            {
                if (toggle) StartLive();
                else StopLive();
            }
        }
        if (live) EditorGUILayout.LabelField($"Previewing {images.Count + rawImages.Count} UI images");
        using var row = new EditorGUILayout.HorizontalScope();
        using var disabled = new EditorGUI.DisabledScope(brightness == 0 && contrast == 0);
        if (GUILayout.Button("Reset"))
        {
            brightness = contrast = 0;
            RefreshPreview();
        }
        if (GUILayout.Button("Apply to File")) Save();
    }

    private void StartLive()
    {
        live = true;
        foreach (var raw in FindObjectsByType<RawImage>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!Application.IsPlaying(raw.gameObject) || raw.texture != source) continue;
            rawImages.Add(raw);
            raw.texture = preview;
        }

        string path = AssetDatabase.GetAssetPath(source);
        if (AssetImporter.GetAtPath(path) is not TextureImporter importer ||
            importer.spriteImportMode != SpriteImportMode.Single) return;
        foreach (var image in FindObjectsByType<Image>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var sprite = image.sprite;
            if (!Application.IsPlaying(image.gameObject) || !sprite || image.overrideSprite != sprite ||
                AssetDatabase.GetAssetPath(sprite) != path) continue;
            if (!replacement)
            {
                var size = sprite.rect.size;
                float scale = preview.width / size.x;
                replacement = Sprite.Create(preview, new Rect(0, 0, preview.width, preview.height),
                    sprite.pivot / size, sprite.pixelsPerUnit * scale, 0, SpriteMeshType.FullRect,
                    sprite.border * scale);
                replacement.hideFlags = HideFlags.HideAndDontSave;
            }
            images.Add(image);
            image.overrideSprite = replacement;
        }
    }

    private void StopLive()
    {
        foreach (var image in images)
            if (image && image.overrideSprite == replacement) image.overrideSprite = null;
        foreach (var raw in rawImages)
            if (raw && raw.texture == preview) raw.texture = source;
        images.Clear();
        rawImages.Clear();
        if (replacement) DestroyImmediate(replacement);
        live = false;
    }

    private void Save()
    {
        string path = AssetDatabase.GetAssetPath(source);
        bool png = Path.GetExtension(path).Equals(".png", StringComparison.OrdinalIgnoreCase);
        string warning = png ? "" : "\nJPEG will be re-encoded at quality 100.";
        if (!EditorUtility.DisplayDialog("Apply image adjustments?",
            $"Overwrite {path} for all uses?\nA backup will be saved in Library/ImageAdjustmentBackups.{warning}",
            "Apply to File", "Cancel")) return;

        Texture2D full = null;
        string temp = null;
        try
        {
            if (!Supported(path) || !File.ReadAllBytes(path).SequenceEqual(fileBytes))
                throw new IOException("The source changed on disk. Reload Original before applying.");
            full = Decode(fileBytes);
            var pixels = full.GetPixels32();
            Adjust(pixels, pixels, brightness, contrast);
            if (full.format != TextureFormat.RGBA32 &&
                !full.Reinitialize(full.width, full.height, TextureFormat.RGBA32, false))
                throw new IOException("Could not prepare the full-resolution image for encoding.");
            full.SetPixels32(pixels);
            full.Apply(false);
            byte[] bytes = png ? full.EncodeToPNG() : full.EncodeToJPG(100);
            if (bytes == null || bytes.Length == 0) throw new IOException("Image encoding failed.");
            string folder = Directory.CreateDirectory("Library/ImageAdjustmentBackups").FullName;
            string backup = Path.Combine(folder, $"{DateTime.Now:yyyyMMdd-HHmmss-fffffff}-{Path.GetFileName(path)}");
            temp = backup + ".tmp";
            File.WriteAllBytes(temp, bytes);
            StopLive();
            File.Replace(temp, path, backup);
            Debug.Log($"Updated {path}. Original saved to {backup}");
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            Load(source);
        }
        catch (Exception e) { error = e.Message; }
        finally
        {
            if (full) DestroyImmediate(full);
            if (temp != null && File.Exists(temp)) File.Delete(temp);
        }
    }
}

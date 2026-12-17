using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[RequireComponent(typeof(MainMenuCamera))]
public sealed class ChapterPaint : MonoBehaviour
{
    [SerializeField] private Material goldMaterial;
    [SerializeField] private Shader rayShader;
    private Mesh rays;
    private Material rayMaterial;
    private readonly Dictionary<Renderer, Material> originalMaterials = new();
    // Keep in sync with the world land shader.
    private const int Capacity = 64;
    private const int Size = 256;
    private readonly Vector4[] regions = new Vector4[Capacity];
    private readonly List<ChapterBorder> painted = new();
    private Texture2DArray masks;
    private MainMenuCamera rig;
    private bool busy;

    private void OnEnable()
    {
        rig = GetComponent<MainMenuCamera>();
        SyncGoldMaterial();
        StartCoroutine(LoadPaint());
    }

    private void SyncGoldMaterial()
    {
        Color gold = goldMaterial ? goldMaterial.GetColor("_BaseColor") : new Color(1f, 0.722f, 0f);
        Shader.SetGlobalVector("_ChapterGoldTint",
            QualitySettings.activeColorSpace == ColorSpace.Linear ? gold.linear : gold);
        Shader.SetGlobalFloat("_ChapterGoldMetallic", goldMaterial ? goldMaterial.GetFloat("_Metallic") : 0.7f);
        Shader.SetGlobalFloat("_ChapterGoldSmoothness", goldMaterial ? goldMaterial.GetFloat("_Smoothness") : 0.6f);
    }

    private void GildModel(ChapterBorder border)
    {
        var model = border.worldModel;
        if (!model || !goldMaterial || originalMaterials.ContainsKey(model)) return;
        originalMaterials.Add(model, model.sharedMaterial);
        model.sharedMaterial = goldMaterial;
    }

    private IEnumerator LoadPaint()
    {
        busy = true;
        var queue = new List<ChapterBorder>();
        var borders = FindObjectsByType<ChapterBorder>(FindObjectsInactive.Include, FindObjectsSortMode.None);
#if UNITY_EDITOR
        testBorders = Array.FindAll(borders, b => b.chapterNumber >= 0);
        testMarkers = FindObjectsByType<UIMapObject>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        Array.Sort(testBorders, (a, b) => a.chapterNumber.CompareTo(b.chapterNumber));
#endif
        foreach (var border in borders)
        {
            if (!border.enabled || border.chapterNumber < 0 || border.points.Count < 3) continue;
            if (!ChapterProgress.IsCompleted(border.chapterNumber, border.chapterPartNumber, out bool pending)) continue;
            GildModel(border);
            if (pending) queue.Add(border);
            else painted.Add(border);
        }
        RefreshMasks();
        foreach (var border in queue)
            yield return Reveal(border, false);
        busy = false;
    }

    private void RefreshMasks()
    {
        Shader.SetGlobalInt("_GoldCount", 0);
        if (masks) Destroy(masks);
        if (painted.Count == 0) return;
        if (painted.Count > Capacity)
            Debug.LogWarning("World land shader supports up to 64 completed borders.");
        int count = Mathf.Min(Capacity, painted.Count);
        // Coarser mask levels give the shader a smooth slope along the polygon rim.
        masks = new Texture2DArray(Size, Size, count, TextureFormat.R8, true, true)
        {
            wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
        };
        for (int i = 0; i < count; i++)
        {
            var border = painted[i];
            Vector3 center = border.transform.position;
            float radius = MaskRadius(border);
            regions[i] = new Vector4(center.x, center.z, radius, 1f / (2f * radius));
            masks.SetPixelData(Mask(border, radius), 0, i);
        }
        masks.Apply(true, true);
        Shader.SetGlobalTexture("_GoldMasks", masks);
        Shader.SetGlobalVectorArray("_GoldRegions", regions);
        Shader.SetGlobalInt("_GoldCount", count);
    }

    private static float MaskRadius(ChapterBorder border)
    {
        float radius = 0.001f;
        foreach (var p in border.points) radius = Mathf.Max(radius, p.magnitude);
        return radius * 1.02f; // Leave black padding for bilinear sampling.
    }

    internal static Texture2D CreateSelectionMask(ChapterBorder border, out float radius)
    {
        radius = MaskRadius(border);
        var data = new byte[Size * Size];
        FillMask(border, radius, data);
        var mask = new Texture2D(Size, Size, TextureFormat.R8, false, true)
        {
            wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
        };
        mask.SetPixelData(data, 0);
        mask.Apply(false, true);
        return mask;
    }

    private static byte[] Mask(ChapterBorder border, float radius)
    {
        var hash = Hash128.Compute("chapter-mask-v1-" + Size);
        foreach (var p in border.points) { hash.Append(p.x); hash.Append(p.y); }
        string folder = Path.Combine(Application.persistentDataPath, "ChapterMasks");
        string path = Path.Combine(folder, $"{border.chapterNumber}-{border.chapterPartNumber}-{hash}.png");
        var image = new Texture2D(Size, Size, TextureFormat.RGB24, false, true);
        var data = new byte[Size * Size];
        try
        {
            if (File.Exists(path) && image.LoadImage(File.ReadAllBytes(path)) &&
                image.width == Size && image.height == Size)
            {
                var pixels = image.GetPixels32();
                for (int i = 0; i < data.Length; i++) data[i] = pixels[i].r;
                return data;
            }
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            Debug.LogWarning($"Rebuilding chapter mask: {e.Message}");
        }
        finally { Destroy(image); }

        FillMask(border, radius, data);
        SaveMask(folder, path, data);
        return data;
    }

    private static void FillMask(ChapterBorder border, float radius, byte[] data)
    {
        // Even-odd scanline fill handles concave polygons and either winding.
        var points = border.points;
        var hits = new List<float>();
        for (int row = 0; row < Size; row++)
        {
            float z = ((row + 0.5f) / Size * 2 - 1) * radius;
            hits.Clear();
            for (int j = 0; j < points.Count; j++)
            {
                Vector2 a = points[j], b = points[(j + 1) % points.Count];
                if ((a.y > z) == (b.y > z)) continue;
                float x = a.x + (z - a.y) * (b.x - a.x) / (b.y - a.y);
                hits.Add((x / radius + 1) * 0.5f * Size);
            }
            hits.Sort();
            for (int j = 1; j < hits.Count; j += 2)
            {
                int left = Mathf.CeilToInt(hits[j - 1] - 0.5f);
                int right = Mathf.CeilToInt(hits[j] - 0.5f);
                for (int x = left; x < right; x++) data[row * Size + x] = 255;
            }
        }
    }

    private static void SaveMask(string folder, string path, byte[] data)
    {
        var output = new Texture2D(Size, Size, TextureFormat.RGB24, false, true);
        try
        {
            var pixels = new Color32[data.Length];
            for (int i = 0; i < data.Length; i++)
                pixels[i] = new Color32(data[i], data[i], data[i], 255);
            output.SetPixels32(pixels);
            output.Apply();
            Directory.CreateDirectory(folder);
            File.WriteAllBytes(path, output.EncodeToPNG());
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            Debug.LogWarning($"Using in-memory chapter mask: {e.Message}");
        }
        finally { Destroy(output); }
    }

    private static bool Ready => UIManager.Instance == null || UIManager.Instance.MenuReady;

    private void PrepareRays()
    {
        if (rays || !rayShader) return;
        const int count = 48;
        var directions = new Vector3[count * 4];
        var uv = new Vector2[count * 4];
        var indices = new int[count * 6];
        for (int i = 0; i < count; i++)
        {
            // Equal-area bands and golden-angle spacing cover the upper hemisphere.
            float y = (i + 0.5f) / count;
            float radius = Mathf.Sqrt(1f - y * y);
            float angle = i * 2.39996323f;
            var direction = new Vector3(radius * Mathf.Cos(angle), y, radius * Mathf.Sin(angle));
            int v = i * 4;
            for (int j = 0; j < 4; j++)
            {
                directions[v + j] = direction;
                uv[v + j] = new Vector2(j % 2, j / 2);
            }
            int k = i * 6;
            indices[k] = v;
            indices[k + 1] = indices[k + 3] = v + 1;
            indices[k + 2] = indices[k + 4] = v + 2;
            indices[k + 5] = v + 3;
        }
        rays = new Mesh { name = "Chapter gold rays", vertices = directions, uv = uv, triangles = indices };
        rays.bounds = new Bounds(Vector3.zero, Vector3.one * 3f);
        rayMaterial = new Material(rayShader);
    }

    private IEnumerator Reveal(ChapterBorder border, bool preview)
    {
        busy = true;
        while (!Ready || rig.IsReturningToMap) yield return null;
        try
        {
            // Run the effect inside this iterator so a failed effect also releases input.
            var effect = PlayReveal(border, preview);
            while (effect.MoveNext()) yield return effect.Current;
            if (!preview) ChapterProgress.FinishReveal(border.chapterNumber, border.chapterPartNumber);
        }
        finally
        {
            Shader.SetGlobalInt("_GoldActive", 0);
            if (rig && rig.ShowingCompletion) rig.EndCompletion();
            if (preview) busy = false;
        }
        while (rig.IsReturningToMap) yield return null;
    }

    private IEnumerator PlayReveal(ChapterBorder border, bool preview)
    {
        SyncGoldMaterial();
        GildModel(border);
        rig.ShowCompletion(border);
        while (rig.IsTransitioning) yield return null;
        int index = painted.IndexOf(border);
        bool added = index < 0;
        if (added)
        {
            index = painted.Count;
            painted.Add(border);
        }
        Vector3 origin = border.worldModel ? border.worldModel.transform.position : border.transform.position;
        Shader.SetGlobalVector("_GoldBurstOrigin", new Vector4(origin.x, origin.z, 0f, 0f));
        Shader.SetGlobalInt("_GoldActive", index < Capacity ? index + 1 : 0);
        Shader.SetGlobalFloat("_GoldProgress", 0);
        if (added || preview) RefreshMasks();
        PrepareRays();
        float duration = Mathf.Max(0.1f, border.paintDuration);
        float radius = index < Capacity ? regions[index].z : 1f;
        var burst = Matrix4x4.TRS(origin, Quaternion.identity, Vector3.one * radius);
        float t = 0;
        while (true)
        {
            Shader.SetGlobalFloat("_GoldProgress", t);
            rig.ShakeCompletion(t, duration);
            if (t >= 1f) break;
            if (rays)
                Graphics.DrawMesh(rays, burst, rayMaterial, 0, null, 0, null,
                    UnityEngine.Rendering.ShadowCastingMode.Off, false);
            yield return null;
            if (Ready) t = Mathf.Min(1f, t + Time.unscaledDeltaTime / duration);
        }
        Shader.SetGlobalInt("_GoldActive", 0);
        yield return new WaitForSecondsRealtime(0.65f);
    }

#if UNITY_EDITOR
    private ChapterBorder[] testBorders;
    private UIMapObject[] testMarkers;
    private int testIndex;

    private bool CanPreview(ChapterBorder border)
    {
        if (busy || !border || !border.isActiveAndEnabled || border.points.Count < 3 || rig.IsReturningToMap || rig.Launching)
            return false;
        var ui = UIManager.Instance;
        return Ready || (ui && !ui.IsPopupOpen() && ui.GetCurrentState() == UIManager.UIState.ChapterFocus
                         && rig.FocusedBorder == border);
    }

    private void OnGUI()
    {
        if (busy || rig.IsReturningToMap || testBorders == null || testBorders.Length == 0) return;
        if (!Ready && !CanPreview(rig.FocusedBorder)) return;
        testIndex = Mathf.Clamp(testIndex, 0, testBorders.Length - 1);
        var border = rig.FocusedBorder ? rig.FocusedBorder : testBorders[testIndex];
        GUILayout.BeginArea(new Rect(16, Screen.height - 216, 390, 208), GUI.skin.box);
        GUILayout.BeginHorizontal();
        if (!rig.FocusedBorder && GUILayout.Button("<", GUILayout.Width(32)))
            testIndex = (testIndex + testBorders.Length - 1) % testBorders.Length;
        GUILayout.Label($"{border.chapterNumber}  {border.name}");
        if (!rig.FocusedBorder && GUILayout.Button(">", GUILayout.Width(32)))
            testIndex = (testIndex + 1) % testBorders.Length;
        GUILayout.EndHorizontal();
        DrawTestButtons(border, this);
        if (CanPreview(border) && GUILayout.Button("Preview Gold Reveal (unsaved)")) Preview(border);
        GUILayout.EndArea();
    }

    public static void DrawTestButtons(ChapterBorder border, ChapterPaint paint)
    {
        int chapter = border.chapterNumber, part = border.chapterPartNumber;
        var state = ChapterProgress.IsCompleted(chapter, part, out _)
            ? ChapterProgress.TestState.Completed : ChapterProgress.GetTestState(chapter, part);
        var markers = paint ? paint.testMarkers : FindObjectsByType<UIMapObject>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);
        var marker = Array.Find(markers, m => m && m.Target == border.transform);
        string current = marker ? marker.ResolveStatus().ToString() : state.ToString();
        GUILayout.Label($"Chapter state — {current}");
        GUILayout.BeginHorizontal();
        void Button(ChapterProgress.TestState next)
        {
            if (!GUILayout.Button(next.ToString())) return;
            if (paint && paint.busy) return;
            ChapterProgress.SetTestState(chapter, part, next);
            if (paint && next == ChapterProgress.TestState.Completed && paint.CanPreview(border))
            {
                // Progress is already saved. Replay even when testing an existing victory.
                paint.Preview(border);
                return;
            }
            if (paint) paint.RefreshTestState(border);
        }
        Button(ChapterProgress.TestState.Locked);
        Button(ChapterProgress.TestState.Unlocked);
        Button(ChapterProgress.TestState.Incomplete);
        Button(ChapterProgress.TestState.Completed);
        GUILayout.EndHorizontal();
        GUILayout.BeginHorizontal();
        Button(ChapterProgress.TestState.Default);
        GUILayout.Label("Restore normal access rules");
        GUILayout.EndHorizontal();

        GUILayout.Label("Set all chapters (only Completed keeps victories)");
        GUILayout.BeginHorizontal();
        void All(string label, ChapterProgress.TestState next)
        {
            if (!GUILayout.Button(label) || (paint && (paint.busy || paint.rig.Launching))) return;
            var borders = paint ? paint.testBorders : FindObjectsByType<ChapterBorder>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            ChapterProgress.SetAllTestStates(borders, next);
            if (!paint) return;
            foreach (var item in borders) paint.UpdateTestPaint(item);
            paint.RefreshTestView();
        }
        All("Locked", ChapterProgress.TestState.Locked);
        All("Unlocked", ChapterProgress.TestState.Unlocked);
        All("Incomplete", ChapterProgress.TestState.Incomplete);
        All("Completed", ChapterProgress.TestState.Completed);
        GUILayout.EndHorizontal();
    }

    private void RefreshTestState(ChapterBorder border)
    {
        UpdateTestPaint(border);
        RefreshTestView();
    }

    private void UpdateTestPaint(ChapterBorder border)
    {
        if (ChapterProgress.IsCompleted(border.chapterNumber, border.chapterPartNumber, out _))
        {
            GildModel(border);
            if (!painted.Contains(border)) painted.Add(border);
        }
        else
        {
            painted.Remove(border);
            var model = border.worldModel;
            if (model && originalMaterials.Remove(model, out var original))
                model.sharedMaterial = original;
        }
    }

    private void RefreshTestView()
    {
        RefreshMasks();
        if (rig.FocusedBorder && !rig.FocusedBorder.isActiveAndEnabled)
            UIManager.Instance?.CloseUI();
        else if (ChapterPanel.Active) ChapterPanel.Active.RefreshProgress();
    }

    public void Preview(ChapterBorder border)
    {
        if (!CanPreview(border))
        {
            Debug.LogWarning("Open the map or this chapter and wait for the current transition to finish.");
            return;
        }
        // Keep the camera in place when starting from an already focused chapter.
        if (rig.FocusedBorder == border)
        {
            rig.ShowCompletion(border);
            UIManager.Instance?.CloseUI();
        }
        StartCoroutine(Reveal(border, true));
    }
#endif

    private void OnDisable()
    {
        StopAllCoroutines();
        if (rig && rig.ShowingCompletion) rig.EndCompletion();
        Shader.SetGlobalInt("_GoldCount", 0);
        Shader.SetGlobalInt("_GoldActive", 0);
        Shader.SetGlobalTexture("_GoldMasks", null);
        if (rays) Destroy(rays);
        if (rayMaterial) Destroy(rayMaterial);
        if (masks) Destroy(masks);
        foreach (var pair in originalMaterials)
            if (pair.Key) pair.Key.sharedMaterial = pair.Value;
        originalMaterials.Clear();
        painted.Clear();
    }
}

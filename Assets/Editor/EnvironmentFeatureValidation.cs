using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Runs in an isolated preview scene; never changes the user's open scenes.
public static class EnvironmentFeatureValidation
{
    [MenuItem("Tools/Midas Legion/Validate Environment Optimizations")]
    public static void Run()
    {
        var report = new StringBuilder();
        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var footstepSettings = Resources.Load<FootstepVFXSettings>("FootstepVFXSettings");
            Check(footstepSettings != null && footstepSettings.material != null, "footstep defaults and material load");
            var stride = new FootstepStride();
            stride.Reset(Vector3.zero);
            Check(!stride.Advance(Vector3.zero, 0.65f, 8), "stationary unit does not step");
            Check(stride.Advance(Vector3.right * 0.7f, 0.65f, 8), "moving unit steps");
            Check(!stride.Advance(Vector3.right * 100, 0.65f, 8), "teleport does not step");
            Check(!stride.Advance(Vector3.right * 100.1f, 0.65f, 8), "teleport has no emission backlog");
            stride.Reset(Vector3.zero);
            int slowSteps = 0;
            for (int i = 1; i <= 1000; i++)
                if (stride.Advance(Vector3.right * (i * 0.001f), 0.65f, 8)) slowSteps++;
            Check(slowSteps == 1, "slow units accumulate distance");
            report.AppendLine("PASS: footstep defaults, movement, slow movement, and teleport suppression.");
            var root = new GameObject("Environment validation");
            SceneManager.MoveGameObjectToScene(root, scene);
            root.transform.position = new Vector3(100000, 100000, 100000);
            var surfaceObject = new GameObject("Surface");
            surfaceObject.transform.SetParent(root.transform, false);
            var surface = surfaceObject.AddComponent<DirtSurface>();
            surface.dirtMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Environment/MedianTexture.mat");
            Check(surface.Rebuild(), "surface builds");
            var renderer = surface.GetComponent<MeshRenderer>();
            var properties = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(properties);
            var texture = (Texture2D)properties.GetTexture("_DirtDistanceTex");
            uint updateCount = texture.updateCount;
            var mesh = surface.GetComponent<MeshFilter>().sharedMesh;
            var watch = Stopwatch.StartNew();
            for (int i = 0; i < 100; i++)
            {
                surface.surfaceHeight += 0.001f;
                Check(surface.Rebuild(), "height edit builds");
            }
            watch.Stop();
            Check(texture.updateCount == updateCount, "height edits reuse distance data without uploads");
            Check(surface.GetComponent<MeshFilter>().sharedMesh == mesh, "height edits reuse mesh");
            report.AppendLine($"100 height edits: {watch.Elapsed.TotalMilliseconds:F2} ms; no distance texture uploads.");
            surface.opacity = 0;
            surface.Rebuild();
            Check(renderer.forceRenderingOff, "invisible surfaces skip rendering");
            surface.opacity = 1;
            surface.borderSeed++;
            surface.Rebuild();
            Check(!renderer.forceRenderingOff && renderer.enabled, "opacity restores rendering");
            Check(texture.updateCount == updateCount, "opacity and border seed reuse distance data");
            surface.textureScale = 2;
            surface.Rebuild();
            Check(texture.updateCount == updateCount, "texture scale reuses distance data");
            var outline = new System.Collections.Generic.List<Vector2>(surface.Boundary);
            outline[0] += Vector2.left * 0.1f;
            Check(surface.SetBoundary(outline), "outline edit builds");
            Check(texture.updateCount != updateCount, "outline edit regenerates distance data");
            surface.isBottomSurface = true;
            surface.heightOffset = -0.2f;
            surface.surfaceHeight = -0.2f;
            Check(surface.Rebuild(), "bottom surface allows negative heights");
            Check(mesh.vertexCount == 4 && mesh.GetIndexCount(0) == 6, "bottom carrier stays at two triangles");
            renderer.GetPropertyBlock(properties);
            Check(properties.GetVector("_BottomBorder").x == 1, "bottom border mode published");
            surface.distanceResolution = 64;
            surface.Rebuild();
            renderer.GetPropertyBlock(properties);
            var smaller = (Texture2D)properties.GetTexture("_DirtDistanceTex");
            Check(smaller.width == 64 && smaller != texture, "resolution edit replaces distance data");
            uint smallerCount = smaller.updateCount;
            surface.enabled = false;
            surface.enabled = true;
            Check(smaller.updateCount == smallerCount, "re-enabling reuses distance data");

            var cameraObject = new GameObject("Marker test camera");
            cameraObject.transform.SetParent(root.transform, false);
            var camera = cameraObject.AddComponent<Camera>();
            camera.enabled = false;
            camera.farClipPlane = 10;
            camera.cullingMask = 1 << TacticalMarkerRendering.MarkerLayer;
            var marker = GameObject.CreatePrimitive(PrimitiveType.Quad);
            marker.transform.SetParent(root.transform, false);
            marker.transform.localPosition = Vector3.forward * 3;
            TacticalMarkerRendering.ConfigureMarker(marker);
            TacticalMarkerRendering.ConfigureMarker(marker);
            Check(marker.GetComponents<TacticalMarkerVisibility>().Length == 1, "marker setup is idempotent");
            Check(TacticalMarkerVisibility.HasVisibleMarker(camera), "active marker detected");
            marker.SetActive(false);
            Check(!TacticalMarkerVisibility.HasVisibleMarker(camera), "inactive markers skip the pass");
            marker.SetActive(true);
            marker.transform.localPosition = Vector3.right * 100;
            Check(!TacticalMarkerVisibility.HasVisibleMarker(camera), "off-camera markers skip the pass");
            report.AppendLine("PASS: distance invalidation, opacity, bottom geometry, re-enable, and marker visibility checks.");

            foreach (string path in new[] { "Assets/Materials/Environment/MedianTexture.mat",
                "Assets/Models/Grass/GrassMaterial.mat", "Assets/Shaders/Midas_Unit Shader.mat",
                "Assets/VFX/Materials/Footstep.mat", "Assets/Shaders/Custom_Height Fade.mat",
                "Assets/Models/Environment/Yurts/YurtSway.mat", "Assets/VFX/Materials/BloodSpray.mat",
                "Assets/VFX/Materials/BloodStain.mat" })
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                Check(material != null, "validation material exists: " + path);
                for (int pass = 0; pass < material.passCount; pass++) ShaderUtil.CompilePass(material, pass, true);
                foreach (var message in ShaderUtil.GetShaderMessages(material.shader))
                    Check(message.severity.ToString() != "Error", material.shader.name + ": " + message.message);
                report.AppendLine("PASS: shader compilation: " + material.shader.name);
            }
        }
        catch (Exception exception)
        {
            report.AppendLine("FAIL: " + exception);
            UnityEngine.Debug.LogException(exception);
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
            File.WriteAllText("Library/EnvironmentFeatureValidation.txt", report.ToString());
        }
        UnityEngine.Debug.Log(report.ToString());
    }

    private static void Check(bool success, string description)
    {
        if (!success) throw new InvalidOperationException(description);
    }
}

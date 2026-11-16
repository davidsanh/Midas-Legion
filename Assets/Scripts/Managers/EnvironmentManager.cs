using UnityEngine;

/// <summary>One scene-wide wind controller for all Midas/Tree Wind materials.</summary>
[ExecuteAlways]
[DisallowMultipleComponent]
[AddComponentMenu("Midas Legion/Environment Manager")]
public sealed class EnvironmentManager : MonoBehaviour
{
    [Header("Scene Wind")]
    [Tooltip("0 is calm; 1 uses the material's authored sway; higher values make stronger wind.")]
    [Range(0f, 3f)] public float windStrength = 1f;
    [Tooltip("Controls motion speed without jumping the animation phase. Zero freezes motion.")]
    [Range(0f, 5f)] public float windSpeed = 1f;
    [Tooltip("World-space X and Z direction.")]
    public Vector2 windDirection = new Vector2(1f, 0.4f);
    [Range(0f, 3f)] public float leafFlutter = 1f;

    [Header("Gusts and Transitions")]
    [Range(0f, 1f)] public float gustStrength = 0.2f;
    [Min(0f)] public float gustSpeed = 0.35f;
    [Tooltip("Seconds for changes to blend toward their new settings. Zero applies immediately.")]
    [Min(0f)] public float transitionTime = 0.8f;
    public bool previewInEditMode = true;

    private static readonly int WindId = Shader.PropertyToID("_MidasTreeWind");
    private static readonly int DirectionId = Shader.PropertyToID("_MidasTreeWindDirection");
    private static EnvironmentManager active;
    private float strength, speed, flutter, gust, gustRate;
    private Vector2 direction;
    private double windTime, gustTime;
    private bool hasPublished;
    private Vector4 publishedWind, publishedDirection;
#if UNITY_EDITOR
    private double lastEditorTime;
#endif

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetGlobals()
    {
        active = null;
        Shader.SetGlobalVector(WindId, Vector4.zero);
        Shader.SetGlobalVector(DirectionId, Vector4.zero);
    }

    private bool CanControlScene()
    {
        if (!gameObject.scene.IsValid() || !gameObject.scene.isLoaded) return false;
#if UNITY_EDITOR
        if (UnityEditor.EditorUtility.IsPersistent(this) ||
            UnityEditor.SceneManagement.EditorSceneManager.IsPreviewScene(gameObject.scene)) return false;
#endif
        return true;
    }

    private void OnEnable()
    {
#if UNITY_EDITOR
        lastEditorTime = UnityEditor.EditorApplication.timeSinceStartup;
        UnityEditor.EditorApplication.update += EditorTick;
#endif
        if (CanControlScene() && (active == null || active == this))
        {
            active = this;
            ApplyImmediately();
        }
    }

    private void OnDisable()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.update -= EditorTick;
#endif
        if (active != this) return;
        hasPublished = false;
        active = null;
        Shader.SetGlobalVector(WindId, Vector4.zero);
        Shader.SetGlobalVector(DirectionId, Vector4.zero);
    }

    private void Update()
    {
        if (Application.isPlaying) Tick(Time.deltaTime);
    }

#if UNITY_EDITOR
    private void EditorTick()
    {
        double now = UnityEditor.EditorApplication.timeSinceStartup;
        float delta = (float)System.Math.Min(now - lastEditorTime, 0.1);
        lastEditorTime = now;
        if (Application.isPlaying || !isActiveAndEnabled) return;
        Tick(previewInEditMode ? delta : 0f);
        if (previewInEditMode && active == this) UnityEditor.SceneView.RepaintAll();
    }
#endif

    private void Tick(float delta)
    {
        if (!CanControlScene()) return;
        if (active != null && active != this) return;
        if (active == null) { active = this; ApplyImmediately(); }
        float blend = transitionTime <= 0f ? 1f : 1f - Mathf.Exp(-delta / transitionTime);
        strength = Mathf.Lerp(strength, Mathf.Max(0f, windStrength), blend);
        speed = Mathf.Lerp(speed, Mathf.Max(0f, windSpeed), blend);
        flutter = Mathf.Lerp(flutter, Mathf.Max(0f, leafFlutter), blend);
        gust = Mathf.Lerp(gust, Mathf.Clamp01(gustStrength), blend);
        gustRate = Mathf.Lerp(gustRate, Mathf.Max(0f, gustSpeed), blend);
        direction = Vector2.Lerp(direction, windDirection, blend);
        // Integrating speed keeps the motion continuous when weather changes.
        windTime += delta * speed;
        gustTime += delta * speed * gustRate;
        Publish();
    }

    /// <summary>Set target weather values; changes blend using transitionTime.</summary>
    public void SetWind(float newStrength, float newSpeed)
    {
        windStrength = Mathf.Max(0f, newStrength);
        windSpeed = Mathf.Max(0f, newSpeed);
    }

    [ContextMenu("Apply Wind Immediately")]
    public void ApplyImmediately()
    {
        if (!CanControlScene() || (active != null && active != this)) return;
        active = this;
        hasPublished = false;
        strength = Mathf.Max(0f, windStrength);
        speed = Mathf.Max(0f, windSpeed);
        flutter = Mathf.Max(0f, leafFlutter);
        gust = Mathf.Clamp01(gustStrength);
        gustRate = Mathf.Max(0f, gustSpeed);
        direction = windDirection;
        Publish();
    }

    private void Publish()
    {
        float wave = 0.65f * (float)System.Math.Sin(gustTime) +
                     0.35f * (float)System.Math.Sin(gustTime * 1.73 + 1.2);
        var wind = new Vector4(strength * (1f + wave * gust), flutter, (float)windTime, 1f);
        Vector2 normalized = direction / Mathf.Max(direction.magnitude, 0.0001f);
        var windDirectionValue = new Vector4(normalized.x, 0f, normalized.y, 0f);
        if (!hasPublished || !wind.Equals(publishedWind)) Shader.SetGlobalVector(WindId, wind);
        if (!hasPublished || !windDirectionValue.Equals(publishedDirection)) Shader.SetGlobalVector(DirectionId, windDirectionValue);
        publishedWind = wind;
        publishedDirection = windDirectionValue;
        hasPublished = true;
    }
}

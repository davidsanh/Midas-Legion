using UnityEngine;

/// <summary>Add to each AudioSource to route it through a settings category.
/// Change BaseVolume, rather than AudioSource.volume, for runtime fades.</summary>
[RequireComponent(typeof(AudioSource))]
[DisallowMultipleComponent]
public class SettingsAudioSource : MonoBehaviour
{
    public enum Channel { VFX, Music, Voicelines }
    [SerializeField] private Channel channel = Channel.VFX;
    private AudioSource source;
    private float baseVolume;
    public float BaseVolume { get => baseVolume; set { baseVolume = Mathf.Clamp01(value); Refresh(); } }
    private void Awake() { source = GetComponent<AudioSource>(); baseVolume = source.volume; }
    private void OnEnable()
    {
        GameSettings.Initialize();
        GameSettings.AudioChanged += Refresh;
        Refresh();
    }
    private void OnDisable()
    {
        GameSettings.AudioChanged -= Refresh;
        if (source != null) source.volume = baseVolume;
    }
    private void Refresh()
    {
        if (source == null || GameSettings.Current == null) return;
        var data = GameSettings.Current;
        source.volume = baseVolume * (channel == Channel.Music ? data.music :
            channel == Channel.Voicelines ? data.voice : data.vfx);
    }
}

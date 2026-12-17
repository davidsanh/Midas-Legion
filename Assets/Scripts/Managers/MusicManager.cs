using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Scene music owned by the persistent Game UI.</summary>
[DisallowMultipleComponent]
public sealed class MusicManager : MonoBehaviour
{
    [Serializable]
    public class SceneMusic
    {
        [Tooltip("Exact scene name, without the .unity extension.")]
        public string sceneName;
        [InspectorName("Scene / Preparation Track")]
        [Tooltip("Loops in menu scenes, or during preparation in gameplay scenes.")]
        public AudioClip track;
        [Tooltip("Optional gameplay version. Switches to this track when battle starts.")]
        public AudioClip battleTrack;
        [SerializeField, HideInInspector, UnityEngine.Serialization.FormerlySerializedAs("tracks")]
        private AudioClip[] legacyTracks;
        [SerializeField, HideInInspector, UnityEngine.Serialization.FormerlySerializedAs("clip")]
        private AudioClip legacyClip;
        public AudioClip GetPreparationTrack()
        {
            if (track != null) return track;
            if (legacyTracks != null)
                foreach (var clip in legacyTracks)
                    if (clip != null) return clip;
            return legacyClip;
        }
        [Range(0f, 1f)] public float volume = 1f;
    }

    public static MusicManager Instance { get; private set; }
    [SerializeField] private SceneMusic[] sceneMusic =
    {
        new SceneMusic { sceneName = "MainMenu" },
        new SceneMusic { sceneName = "00 - Phrygia" },
        new SceneMusic { sceneName = "00 - Cimmerians" }
    };
    [Tooltip("Used for scenes with no entry. Leave empty for silence.")]
    [SerializeField] private AudioClip fallbackMusic;
    private AudioSource source;
    private float trackVolume = 1f;
    private string currentScene;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        GameOptions.Initialize();
        // Own a separate source so music cannot interrupt UI sounds.
        var player = new GameObject("Music Player", typeof(AudioSource));
        player.transform.SetParent(transform, false);
        source = player.GetComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = true;
        source.spatialBlend = 0f;
        RefreshVolume();
    }

    private void OnEnable()
    {
        if (Instance != this) return;
        SceneManager.activeSceneChanged += OnActiveSceneChanged;
        GameOptions.AudioChanged += RefreshVolume;
        GameStateManager.OnGameStateChanged += OnGameStateChanged;
        PlayForScene(SceneManager.GetActiveScene().name);
    }

    private void OnDisable()
    {
        SceneManager.activeSceneChanged -= OnActiveSceneChanged;
        GameOptions.AudioChanged -= RefreshVolume;
        GameStateManager.OnGameStateChanged -= OnGameStateChanged;
        if (source != null) source.Stop();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (source != null) Destroy(source.gameObject);
    }

    private void OnActiveSceneChanged(Scene previous, Scene current) => PlayForScene(current.name);

    private void OnGameStateChanged(GameState state)
    {
        // Victory/defeat keep the current music; preparation can start a new round.
        if (state == GameState.Preparation || state == GameState.Battle)
            SetSceneTrack(currentScene, state == GameState.Battle);
    }

    public void PlayForScene(string sceneName)
    {
        currentScene = sceneName;
        var game = GameStateManager.Instance;
        bool battle = game != null && game.gameObject.scene.name == sceneName &&
            game.CurrentState != GameState.Preparation;
        SetSceneTrack(sceneName, battle);
    }

    private void SetSceneTrack(string sceneName, bool battle)
    {
        if (source == null) return;
        AudioClip clip = fallbackMusic;
        trackVolume = 1f;
        if (sceneMusic != null)
            foreach (var entry in sceneMusic)
                if (entry != null && entry.sceneName == sceneName)
                {
                    clip = battle && entry.battleTrack != null
                        ? entry.battleTrack : entry.GetPreparationTrack();
                    trackVolume = Mathf.Clamp01(entry.volume);
                    break;
                }
        RefreshVolume();
        if (source.clip != clip)
        {
            source.Stop();
            source.clip = clip;
        }
        if (clip != null && !source.isPlaying && !AudioListener.pause) source.Play();
    }

    private void RefreshVolume()
    {
        if (source != null && GameOptions.Current != null)
            source.volume = trackVolume * GameOptions.Current.music;
        // Master volume is applied globally by GameOptions through AudioListener.
    }
}

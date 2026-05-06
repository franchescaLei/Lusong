using UnityEngine;
using UnityEngine.Audio;
using System.Collections;

public class SoundManager : MonoBehaviour
{
    public static SoundManager Instance { get; private set; }

    [Header("Audio Mixer Groups")]
    public AudioMixerGroup backgroundMusicGroup;
    public AudioMixerGroup sfxGroup;
    public AudioMixerGroup environmentGroup;
    public AudioMixerGroup dialogueGroup;

    [Header("Audio Sources")]
    public AudioSource backgroundMusicSource;
    public AudioSource sfxSource;
    public AudioSource environmentSource;
    public AudioSource dialogueSource;

    [Header("Volume Settings")]
    [Range(0f, 1f)] public float masterVolume = 1f;
    [Range(0f, 1f)] public float backgroundMusicVolume = 0.8f;
    [Range(0f, 1f)] public float sfxVolume = 1f;
    [Range(0f, 1f)] public float environmentVolume = 0.7f;
    [Range(0f, 1f)] public float dialogueVolume = 1f;

    [Header("Fade Settings")]
    public float musicFadeTime = 2f;
    public float sfxFadeTime = 0.5f;

    [Header("Save Settings")]
    public string volumePrefsKey = "LusongVolumeSettings";
    public bool persistVolumeSettings = true;

    // Events for UI updates
    public System.Action<float> OnMasterVolumeChanged;
    public System.Action<float> OnBackgroundMusicVolumeChanged;
    public System.Action<float> OnSFXVolumeChanged;
    public System.Action<float> OnEnvironmentVolumeChanged;
    public System.Action<float> OnDialogueVolumeChanged;

    // Current playing tracks
    private AudioClip currentBackgroundMusic;
    private AudioClip currentIslandMusic;
    private AudioClip currentTimeBasedMusic;

    // Fade coroutines (ensure only one runs at a time on backgroundMusicSource)
    private Coroutine backgroundMusicFadeCoroutine;
    private Coroutine islandMusicFadeCoroutine;
    private Coroutine timeBasedMusicFadeCoroutine;

    // Helper to cancel any ongoing fades on the background source
    private void StopAllMusicFades()
    {
        if (backgroundMusicFadeCoroutine != null) { StopCoroutine(backgroundMusicFadeCoroutine); backgroundMusicFadeCoroutine = null; }
        if (islandMusicFadeCoroutine != null) { StopCoroutine(islandMusicFadeCoroutine); islandMusicFadeCoroutine = null; }
        if (timeBasedMusicFadeCoroutine != null) { StopCoroutine(timeBasedMusicFadeCoroutine); timeBasedMusicFadeCoroutine = null; }
    }

    void Awake()
    {
        // Singleton pattern
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        // Initialize audio sources if not assigned
        InitializeAudioSources();

        // Load saved volume settings
        if (persistVolumeSettings)
        {
            LoadVolumeSettings();
        }

        // Apply initial volumes
        ApplyVolumeSettings();

        // Subscribe to scene loading for sound system management
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy()
    {
        // Unsubscribe from scene loading
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        Debug.Log($"[SoundManager] Scene loaded: {scene.name}");
        
        // Handle scene-specific sound management
        if (scene.name == "MainScene" || scene.name == "Game")
        {
            // MainScene - ensure sound controllers are enabled
            EnableSoundControllers();
            
            // Additional safety: Force enable controllers if they're still disabled
            // This handles cases where controllers get disabled during loading scene transitions
            StartCoroutine(EnsureControllersEnabledAfterDelay());
        }
        else
        {
            // Non-MainScene - disable island and environment music controllers
            DisableSoundControllers();
        }
    }

    void InitializeAudioSources()
    {
        // Create audio sources if not assigned
        if (backgroundMusicSource == null)
        {
            backgroundMusicSource = gameObject.AddComponent<AudioSource>();
            backgroundMusicSource.loop = true;
            backgroundMusicSource.playOnAwake = false;
            backgroundMusicSource.ignoreListenerPause = true; // music should not be muted by UI pauses
            backgroundMusicSource.spatialBlend = 0f; // force 2D for BGM
        }

        if (sfxSource == null)
        {
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.loop = false;
            sfxSource.playOnAwake = false;
            sfxSource.ignoreListenerPause = false;
            sfxSource.spatialBlend = 0f;
        }

        if (environmentSource == null)
        {
            environmentSource = gameObject.AddComponent<AudioSource>();
            environmentSource.loop = true;
            environmentSource.playOnAwake = false;
            environmentSource.ignoreListenerPause = false;
            environmentSource.spatialBlend = 0f;
        }

        if (dialogueSource == null)
        {
            dialogueSource = gameObject.AddComponent<AudioSource>();
            dialogueSource.loop = false;
            dialogueSource.playOnAwake = false;
            dialogueSource.ignoreListenerPause = false;
            dialogueSource.spatialBlend = 0f;
        }

        // Assign mixer groups
        if (backgroundMusicGroup != null) backgroundMusicSource.outputAudioMixerGroup = backgroundMusicGroup;
        if (sfxGroup != null) sfxSource.outputAudioMixerGroup = sfxGroup;
        if (environmentGroup != null) environmentSource.outputAudioMixerGroup = environmentGroup;
        if (dialogueGroup != null) dialogueSource.outputAudioMixerGroup = dialogueGroup;
    }

    #region Volume Control Methods

    public void SetMasterVolume(float volume)
    {
        masterVolume = Mathf.Clamp01(volume);
        ApplyVolumeSettings();
        OnMasterVolumeChanged?.Invoke(masterVolume);
        if (persistVolumeSettings) SaveVolumeSettings();
    }

    public void SetBackgroundMusicVolume(float volume)
    {
        backgroundMusicVolume = Mathf.Clamp01(volume);
        ApplyVolumeSettings();
        OnBackgroundMusicVolumeChanged?.Invoke(backgroundMusicVolume);
        if (persistVolumeSettings) SaveVolumeSettings();
    }

    public void SetSFXVolume(float volume)
    {
        sfxVolume = Mathf.Clamp01(volume);
        ApplyVolumeSettings();
        OnSFXVolumeChanged?.Invoke(sfxVolume);
        if (persistVolumeSettings) SaveVolumeSettings();
    }

    public void SetEnvironmentVolume(float volume)
    {
        environmentVolume = Mathf.Clamp01(volume);
        ApplyVolumeSettings();
        OnEnvironmentVolumeChanged?.Invoke(environmentVolume);
        if (persistVolumeSettings) SaveVolumeSettings();
    }

    public void SetDialogueVolume(float volume)
    {
        dialogueVolume = Mathf.Clamp01(volume);
        ApplyVolumeSettings();
        OnDialogueVolumeChanged?.Invoke(dialogueVolume);
        if (persistVolumeSettings) SaveVolumeSettings();
    }

    private void ApplyVolumeSettings()
    {
        if (backgroundMusicSource != null)
            backgroundMusicSource.volume = backgroundMusicVolume * masterVolume;
        
        if (sfxSource != null)
            sfxSource.volume = sfxVolume * masterVolume;
        
        if (environmentSource != null)
            environmentSource.volume = environmentVolume * masterVolume;
        
        if (dialogueSource != null)
            dialogueSource.volume = dialogueVolume * masterVolume;
    }

    #endregion

    #region Background Music Methods

    public void PlayBackgroundMusic(AudioClip clip, bool fadeIn = true)
    {
        if (clip == null) return;

        currentBackgroundMusic = clip;
        
        if (backgroundMusicFadeCoroutine != null)
            StopCoroutine(backgroundMusicFadeCoroutine);

        backgroundMusicFadeCoroutine = StartCoroutine(PlayMusicWithFade(backgroundMusicSource, clip, fadeIn));
    }

    public void StopBackgroundMusic(bool fadeOut = true)
    {
        if (backgroundMusicFadeCoroutine != null)
            StopCoroutine(backgroundMusicFadeCoroutine);

        if (fadeOut)
        {
            backgroundMusicFadeCoroutine = StartCoroutine(FadeOutMusic(backgroundMusicSource));
        }
        else
        {
            backgroundMusicSource.Stop();
        }
    }

    #endregion

    #region Island Music Methods

    public void PlayIslandMusic(AudioClip clip, bool fadeIn = true)
    {
        if (clip == null) return;

        currentIslandMusic = clip;

        // Ensure no overlapping fades; cross-fade on the same source
        StopAllMusicFades();
        islandMusicFadeCoroutine = StartCoroutine(PlayMusicWithFade(backgroundMusicSource, clip, fadeIn));
    }

    public void StopIslandMusic(bool fadeOut = true)
    {
        if (islandMusicFadeCoroutine != null) { StopCoroutine(islandMusicFadeCoroutine); islandMusicFadeCoroutine = null; }

        // Also cancel any other fades on the background source
        if (backgroundMusicFadeCoroutine != null) { StopCoroutine(backgroundMusicFadeCoroutine); backgroundMusicFadeCoroutine = null; }
        if (timeBasedMusicFadeCoroutine != null) { StopCoroutine(timeBasedMusicFadeCoroutine); timeBasedMusicFadeCoroutine = null; }

        if (fadeOut) islandMusicFadeCoroutine = StartCoroutine(FadeOutMusic(backgroundMusicSource));
        else backgroundMusicSource.Stop();

        // Mark that island music is no longer the intended mode
        currentIslandMusic = null;
    }

    #endregion

    #region Time-Based Music Methods

    public void PlayTimeBasedMusic(AudioClip clip, bool fadeIn = true)
    {
        if (clip == null) return;

        currentTimeBasedMusic = clip;

        // Always cross-fade to requested time-based clip; GameManager controls when this is called
        StopAllMusicFades();
        timeBasedMusicFadeCoroutine = StartCoroutine(PlayMusicWithFade(backgroundMusicSource, clip, fadeIn));
    }

    public void StopTimeBasedMusic(bool fadeOut = true)
    {
        if (timeBasedMusicFadeCoroutine != null) { StopCoroutine(timeBasedMusicFadeCoroutine); timeBasedMusicFadeCoroutine = null; }

        // Only stop if this is the current time-based music
        if (currentIslandMusic == null && backgroundMusicSource.clip == currentTimeBasedMusic)
        {
            // Also cancel any other fades to avoid race conditions
            if (backgroundMusicFadeCoroutine != null) { StopCoroutine(backgroundMusicFadeCoroutine); backgroundMusicFadeCoroutine = null; }
            if (islandMusicFadeCoroutine != null) { StopCoroutine(islandMusicFadeCoroutine); islandMusicFadeCoroutine = null; }

            if (fadeOut) timeBasedMusicFadeCoroutine = StartCoroutine(FadeOutMusic(backgroundMusicSource));
            else backgroundMusicSource.Stop();
        }
    }

    #endregion

    #region SFX Methods

    public void PlaySFX(AudioClip clip, float volumeMultiplier = 1f)
    {
        if (clip == null || sfxSource == null) return;

        sfxSource.PlayOneShot(clip, volumeMultiplier);
    }

    public void PlaySFX(AudioClip clip, Vector3 position, float volumeMultiplier = 1f)
    {
        if (clip == null) return;

        AudioSource.PlayClipAtPoint(clip, position, sfxVolume * masterVolume * volumeMultiplier);
    }

    #endregion

    #region Environment Audio Methods

    public void PlayEnvironmentAudio(AudioClip clip, bool loop = true)
    {
        if (clip == null || environmentSource == null) return;

        environmentSource.clip = clip;
        environmentSource.loop = loop;
        environmentSource.Play();
    }

    public void StopEnvironmentAudio(bool fadeOut = true)
    {
        if (environmentSource == null) return;

        if (fadeOut)
        {
            StartCoroutine(FadeOutMusic(environmentSource));
        }
        else
        {
            environmentSource.Stop();
        }
    }

    #endregion

    #region Dialogue Methods

    public void PlayDialogue(AudioClip clip)
    {
        if (clip == null || dialogueSource == null) return;

        dialogueSource.clip = clip;
        dialogueSource.loop = false;
        dialogueSource.Play();
    }

    public void StopDialogue()
    {
        if (dialogueSource != null)
            dialogueSource.Stop();
    }

    public bool IsDialoguePlaying()
    {
        return dialogueSource != null && dialogueSource.isPlaying;
    }

    #endregion

    #region Fade Coroutines

    private IEnumerator PlayMusicWithFade(AudioSource source, AudioClip clip, bool fadeIn)
    {
        // If something is currently playing, fade it down first (no parallel fades)
        if (source.isPlaying) yield return FadeOutMusic(source);

        // Set new clip and fade in
        source.clip = clip;
        source.Play();

        if (fadeIn)
        {
            float startVolume = backgroundMusicVolume * masterVolume;
            source.volume = 0f;
            
            float elapsed = 0f;
            while (elapsed < musicFadeTime)
            {
                elapsed += Time.deltaTime;
                source.volume = Mathf.Lerp(0f, startVolume, elapsed / musicFadeTime);
                yield return null;
            }
            source.volume = startVolume;
        }
    }

    private IEnumerator FadeOutMusic(AudioSource source)
    {
        if (source == null || !source.isPlaying) yield break;

        float startVolume = source.volume;
        float elapsed = 0f;

        while (elapsed < musicFadeTime)
        {
            elapsed += Time.deltaTime;
            source.volume = Mathf.Lerp(startVolume, 0f, elapsed / musicFadeTime);
            yield return null;
        }

        source.Stop();
        source.volume = startVolume; // Restore original volume for next play
    }

    #endregion

    #region Save/Load Methods

    private void SaveVolumeSettings()
    {
        string settings = JsonUtility.ToJson(new VolumeSettings
        {
            masterVolume = this.masterVolume,
            backgroundMusicVolume = this.backgroundMusicVolume,
            sfxVolume = this.sfxVolume,
            environmentVolume = this.environmentVolume,
            dialogueVolume = this.dialogueVolume
        });

        PlayerPrefs.SetString(volumePrefsKey, settings);
        PlayerPrefs.Save();
    }

    private void LoadVolumeSettings()
    {
        if (PlayerPrefs.HasKey(volumePrefsKey))
        {
            string settings = PlayerPrefs.GetString(volumePrefsKey);
            VolumeSettings volumeSettings = JsonUtility.FromJson<VolumeSettings>(settings);
            
            masterVolume = volumeSettings.masterVolume;
            backgroundMusicVolume = volumeSettings.backgroundMusicVolume;
            sfxVolume = volumeSettings.sfxVolume;
            environmentVolume = volumeSettings.environmentVolume;
            dialogueVolume = volumeSettings.dialogueVolume;
        }
    }

    [System.Serializable]
    private class VolumeSettings
    {
        public float masterVolume;
        public float backgroundMusicVolume;
        public float sfxVolume;
        public float environmentVolume;
        public float dialogueVolume;
    }

    #endregion

    #region Sound Controller Management

    /// <summary>
    /// Enable sound controllers for MainScene
    /// </summary>
    public void EnableSoundControllers()
    {
        Debug.Log("[SoundManager] Enabling sound controllers for MainScene");
        
        // Enable IslandMusicController
        var islandController = FindObjectOfType<IslandMusicController>();
        if (islandController != null)
        {
            islandController.enabled = true;
            Debug.Log("[SoundManager] Enabled IslandMusicController");
        }
        else
        {
            Debug.LogWarning("[SoundManager] IslandMusicController not found in scene");
        }

        // Enable TimeBasedMusicController (includes environment music)
        var timeBasedController = FindObjectOfType<TimeBasedMusicController>();
        if (timeBasedController != null)
        {
            timeBasedController.enabled = true;
            Debug.Log("[SoundManager] Enabled TimeBasedMusicController");
        }
        else
        {
            Debug.LogWarning("[SoundManager] TimeBasedMusicController not found in scene");
        }
    }

    /// <summary>
    /// Disable sound controllers for non-MainScene scenes
    /// </summary>
    public void DisableSoundControllers()
    {
        Debug.Log("[SoundManager] Disabling sound controllers for non-MainScene");
        
        // Disable IslandMusicController
        var islandController = FindObjectOfType<IslandMusicController>();
        if (islandController != null)
        {
            islandController.enabled = false;
            Debug.Log("[SoundManager] Disabled IslandMusicController");
        }

        // Disable TimeBasedMusicController (includes environment music)
        var timeBasedController = FindObjectOfType<TimeBasedMusicController>();
        if (timeBasedController != null)
        {
            timeBasedController.enabled = false;
            Debug.Log("[SoundManager] Disabled TimeBasedMusicController");
        }
    }

    /// <summary>
    /// Force refresh sound controllers - useful after scene transitions
    /// </summary>
    public void RefreshSoundControllers()
    {
        Debug.Log("[SoundManager] Refreshing sound controllers");
        
        // Stop all current music to prevent conflicts
        StopBackgroundMusic(false);
        StopIslandMusic(false);
        StopTimeBasedMusic(false);
        StopEnvironmentAudio(false);
        
        // Re-enable controllers if in MainScene
        var currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (currentScene.name == "MainScene" || currentScene.name == "Game")
        {
            EnableSoundControllers();
        }
    }

    /// <summary>
    /// Log comprehensive sound system state for debugging
    /// </summary>
    [ContextMenu("Log Sound System State")]
    public void LogSoundSystemState()
    {
        Debug.Log("=== SOUND SYSTEM STATE ===");
        Debug.Log($"SoundManager Instance: {(Instance != null ? "EXISTS" : "NULL")}");
        Debug.Log($"Current Scene: {UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}");
        Debug.Log($"Master Volume: {masterVolume:F2}");
        Debug.Log($"Background Music Volume: {backgroundMusicVolume:F2}");
        Debug.Log($"SFX Volume: {sfxVolume:F2}");
        Debug.Log($"Environment Volume: {environmentVolume:F2}");
        Debug.Log($"Dialogue Volume: {dialogueVolume:F2}");
        
        Debug.Log($"Background Music Playing: {IsBackgroundMusicPlaying()}");
        Debug.Log($"Island Music Playing: {IsIslandMusicPlaying()}");
        Debug.Log($"Time-Based Music Playing: {IsTimeBasedMusicPlaying()}");
        
        // Check controllers
        var islandController = FindObjectOfType<IslandMusicController>();
        if (islandController != null)
        {
            Debug.Log($"IslandMusicController: EXISTS, Enabled: {islandController.enabled}, Current Island: {islandController.GetCurrentIslandName()}, On Island: {islandController.IsOnIsland()}");
        }
        else
        {
            Debug.Log("IslandMusicController: NOT FOUND");
        }
        
        var timeBasedController = FindObjectOfType<TimeBasedMusicController>();
        if (timeBasedController != null)
        {
            Debug.Log($"TimeBasedMusicController: EXISTS, Enabled: {timeBasedController.enabled}, Morning: {timeBasedController.IsPlayingMorningMusic()}, Night: {timeBasedController.IsPlayingNightMusic()}");
        }
        else
        {
            Debug.Log("TimeBasedMusicController: NOT FOUND");
        }
        
        Debug.Log("=== END SOUND SYSTEM STATE ===");
    }

    #endregion

    #region Coroutines

    /// <summary>
    /// Ensures sound controllers are enabled after a short delay
    /// This handles edge cases where controllers might still be disabled after scene loading
    /// </summary>
    private System.Collections.IEnumerator EnsureControllersEnabledAfterDelay()
    {
        // Wait a frame to ensure all scene loading is complete
        yield return null;
        
        // Check and force enable controllers if needed
        var islandController = FindObjectOfType<IslandMusicController>();
        if (islandController != null && !islandController.enabled)
        {
            islandController.enabled = true;
            Debug.Log("[SoundManager] Force enabled IslandMusicController after delay");
        }
        
        var timeBasedController = FindObjectOfType<TimeBasedMusicController>();
        if (timeBasedController != null && !timeBasedController.enabled)
        {
            timeBasedController.enabled = true;
            Debug.Log("[SoundManager] Force enabled TimeBasedMusicController after delay");
        }
    }

    #endregion

    #region Public Getters

    public float GetMasterVolume() => masterVolume;
    public float GetBackgroundMusicVolume() => backgroundMusicVolume;
    public float GetSFXVolume() => sfxVolume;
    public float GetEnvironmentVolume() => environmentVolume;
    public float GetDialogueVolume() => dialogueVolume;

    public bool IsBackgroundMusicPlaying() => backgroundMusicSource != null && backgroundMusicSource.isPlaying;
    public bool IsIslandMusicPlaying() => currentIslandMusic != null && backgroundMusicSource != null && backgroundMusicSource.clip == currentIslandMusic && backgroundMusicSource.isPlaying;
    public bool IsTimeBasedMusicPlaying() => currentTimeBasedMusic != null && backgroundMusicSource != null && backgroundMusicSource.clip == currentTimeBasedMusic && backgroundMusicSource.isPlaying;
    
    /// <summary>
    /// Debug method to log current music state
    /// </summary>
    public void LogCurrentMusicState()
    {
        Debug.Log($"[SoundManager] Music State - Background Playing: {IsBackgroundMusicPlaying()}, Island Playing: {IsIslandMusicPlaying()}, Time-Based Playing: {IsTimeBasedMusicPlaying()}");
        Debug.Log($"[SoundManager] Current Clips - Island: {currentIslandMusic?.name ?? "null"}, Time-Based: {currentTimeBasedMusic?.name ?? "null"}, Background Source Clip: {backgroundMusicSource?.clip?.name ?? "null"}");
        Debug.Log($"[SoundManager] Background Source - Playing: {backgroundMusicSource?.isPlaying}, Volume: {backgroundMusicSource?.volume}");
    }

    #endregion
}

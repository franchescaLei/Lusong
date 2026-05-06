using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Audio;

/// <summary>
/// Simple audio manager for main menu scene
/// Handles background music and button click SFX
/// Integrates with existing SoundManager volume system
/// </summary>
public class MainMenuAudioManager : MonoBehaviour
{
    [Header("Audio Sources")]
    public AudioSource musicSource;
    public AudioSource sfxSource;
    
    [Header("Audio Clips")]
    public AudioClip backgroundMusic;
    public AudioClip buttonClickSFX;
    
    [Header("Audio Mixer Groups (Optional)")]
    public AudioMixerGroup backgroundMusicGroup;
    public AudioMixerGroup sfxGroup;
    
    public static MainMenuAudioManager Instance { get; private set; }
    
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
        
        // Subscribe to scene changes
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
    }
    
    void OnDestroy()
    {
        // Unsubscribe from scene changes
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
        
        // Unsubscribe from SoundManager events
        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.OnMasterVolumeChanged -= OnMasterVolumeChanged;
            SoundManager.Instance.OnBackgroundMusicVolumeChanged -= OnBackgroundMusicVolumeChanged;
            SoundManager.Instance.OnSFXVolumeChanged -= OnSFXVolumeChanged;
        }
    }
    
    private void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        Debug.Log($"[MainMenuAudioManager] Scene loaded: {scene.name}");
        
        if (IsMainMenuScene())
        {
            Debug.Log("[MainMenuAudioManager] Main menu scene detected, enabling audio");
            enabled = true;
            EnableMainMenuAudio();
        }
        else
        {
            Debug.Log("[MainMenuAudioManager] Non-main menu scene detected, disabling audio");
            DisableMainMenuAudio();
        }
    }
    
    void Start()
    {
        // Check if we're in the main menu scene
        if (IsMainMenuScene())
        {
            EnableMainMenuAudio();
        }
        else
        {
            DisableMainMenuAudio();
        }
    }

    void OnEnable()
    {
        // Check scene when component is enabled
        if (!IsMainMenuScene())
        {
            DisableMainMenuAudio();
        }
    }

    void Update()
    {
        // Continuously check scene and enable/disable accordingly
        if (IsMainMenuScene())
        {
            // We're in main menu scene - ensure audio is enabled
            if (!enabled)
            {
                Debug.Log("[MainMenuAudioManager] Detected main menu scene, re-enabling audio");
                enabled = true;
                EnableMainMenuAudio();
            }
        }
        else
        {
            // We're not in main menu scene - disable audio
            if (enabled)
            {
                DisableMainMenuAudio();
            }
        }
    }

    private void EnableMainMenuAudio()
    {
        Debug.Log("[MainMenuAudioManager] Enabling main menu audio");
        
        // Setup audio sources if not assigned
        if (musicSource == null)
        {
            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.loop = true;
            musicSource.playOnAwake = false;
        }
        
        if (sfxSource == null)
        {
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.loop = false;
            sfxSource.playOnAwake = false;
        }
        
        // Assign mixer groups if available
        if (backgroundMusicGroup != null) musicSource.outputAudioMixerGroup = backgroundMusicGroup;
        if (sfxGroup != null) sfxSource.outputAudioMixerGroup = sfxGroup;
        
        // Apply volume settings from SoundManager
        ApplyVolumeSettings();
        
        // Start playing background music
        PlayBackgroundMusic();
        
        // Setup button listeners for all buttons in the scene
        SetupButtonListeners();
        
        // Subscribe to SoundManager volume changes
        SubscribeToVolumeChanges();
    }

    private void DisableMainMenuAudio()
    {
        Debug.Log("[MainMenuAudioManager] Disabling main menu audio - not in main menu scene");
        
        // Stop all audio
        if (musicSource != null)
        {
            musicSource.Stop();
        }
        
        if (sfxSource != null)
        {
            sfxSource.Stop();
        }
        
        // Disable this component
        enabled = false;
    }

    /// <summary>
    /// Re-enable the main menu audio manager when returning to main menu
    /// </summary>
    public void ReEnableForMainMenu()
    {
        if (IsMainMenuScene())
        {
            Debug.Log("[MainMenuAudioManager] Re-enabling main menu audio for main menu scene");
            enabled = true;
            EnableMainMenuAudio();
        }
    }

    private bool IsMainMenuScene()
    {
        string currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        return currentScene == "MainMenu" || currentScene == "Main Menu";
    }
    
    void SetupButtonListeners()
    {
        // Find all buttons in the scene and add click listeners
        Button[] allButtons = FindObjectsOfType<Button>();
        
        foreach (Button button in allButtons)
        {
            button.onClick.AddListener(() => PlayButtonClickSFX());
        }
        
        Debug.Log($"[MainMenuAudioManager] Set up audio for {allButtons.Length} buttons");
    }
    
    public void PlayBackgroundMusic()
    {
        if (backgroundMusic != null && musicSource != null)
        {
            musicSource.clip = backgroundMusic;
            musicSource.Play();
            Debug.Log("[MainMenuAudioManager] Started playing background music");
        }
        else
        {
            Debug.LogWarning("[MainMenuAudioManager] Background music clip or music source not assigned!");
        }
    }
    
    public void StopBackgroundMusic()
    {
        if (musicSource != null)
        {
            musicSource.Stop();
            Debug.Log("[MainMenuAudioManager] Stopped background music");
        }
    }

    /// <summary>
    /// Stop all audio and disable the main menu audio manager
    /// This should be called when transitioning to gameplay scenes
    /// </summary>
    public void StopAndDestroy()
    {
        Debug.Log("[MainMenuAudioManager] Stopping and disabling main menu audio manager");
        
        // Stop all audio
        if (musicSource != null)
        {
            musicSource.Stop();
        }
        
        if (sfxSource != null)
        {
            sfxSource.Stop();
        }
        
        // Disable this component
        enabled = false;
    }
    
    public void PlayButtonClickSFX()
    {
        if (buttonClickSFX != null && sfxSource != null)
        {
            sfxSource.PlayOneShot(buttonClickSFX);
        }
    }
    
    void SubscribeToVolumeChanges()
    {
        // Subscribe to SoundManager volume change events
        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.OnMasterVolumeChanged += OnMasterVolumeChanged;
            SoundManager.Instance.OnBackgroundMusicVolumeChanged += OnBackgroundMusicVolumeChanged;
            SoundManager.Instance.OnSFXVolumeChanged += OnSFXVolumeChanged;
        }
    }
    
    
    private void OnMasterVolumeChanged(float volume)
    {
        ApplyVolumeSettings();
    }
    
    private void OnBackgroundMusicVolumeChanged(float volume)
    {
        ApplyVolumeSettings();
    }
    
    private void OnSFXVolumeChanged(float volume)
    {
        ApplyVolumeSettings();
    }
    
    private void ApplyVolumeSettings()
    {
        if (SoundManager.Instance != null)
        {
            // Use SoundManager's volume settings
            float masterVolume = SoundManager.Instance.GetMasterVolume();
            float musicVolume = SoundManager.Instance.GetBackgroundMusicVolume();
            float sfxVolume = SoundManager.Instance.GetSFXVolume();
            
            if (musicSource != null)
                musicSource.volume = musicVolume * masterVolume;
            
            if (sfxSource != null)
                sfxSource.volume = sfxVolume * masterVolume;
        }
        else
        {
            // Fallback to default volumes if SoundManager not available
            if (musicSource != null)
                musicSource.volume = 0.7f;
            
            if (sfxSource != null)
                sfxSource.volume = 1f;
        }
    }
    
    // Optional: Fade in/out methods
    public void FadeInMusic(float duration = 2f)
    {
        if (musicSource != null)
        {
            float targetVolume = SoundManager.Instance != null ? 
                SoundManager.Instance.GetBackgroundMusicVolume() * SoundManager.Instance.GetMasterVolume() : 0.7f;
            StartCoroutine(FadeAudio(musicSource, 0f, targetVolume, duration));
        }
    }
    
    public void FadeOutMusic(float duration = 2f)
    {
        if (musicSource != null)
        {
            StartCoroutine(FadeAudio(musicSource, musicSource.volume, 0f, duration));
        }
    }
    
    private System.Collections.IEnumerator FadeAudio(AudioSource source, float startVolume, float targetVolume, float duration)
    {
        float currentTime = 0f;
        
        while (currentTime < duration)
        {
            currentTime += Time.deltaTime;
            source.volume = Mathf.Lerp(startVolume, targetVolume, currentTime / duration);
            yield return null;
        }
        
        source.volume = targetVolume;
    }
}

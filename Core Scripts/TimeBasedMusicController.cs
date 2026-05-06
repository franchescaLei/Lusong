using UnityEngine;

[System.Serializable]
public class TimeBasedMusicData
{
    [Header("Time Settings")]
    public float startHour = 5f;  // 5 AM
    public float endHour = 19f;   // 7 PM
    
    [Header("Music")]
    public AudioClip musicClip;
    [TextArea(2, 4)]
    public string description;
    
    [Header("Fade Settings")]
    public float fadeInTime = 2f;
    public float fadeOutTime = 2f;
}

public class TimeBasedMusicController : MonoBehaviour
{
    public static TimeBasedMusicController Instance { get; private set; }

    [Header("Time-Based Music Settings")]
    public TimeBasedMusicData morningMusic = new TimeBasedMusicData
    {
        startHour = 5f,
        endHour = 19f,
        description = "Morning/Day music (5 AM - 7 PM)"
    };
    
    public TimeBasedMusicData nightMusic = new TimeBasedMusicData
    {
        startHour = 19f,
        endHour = 5f,
        description = "Night music (7 PM - 5 AM)"
    };

    [Header("Environment Ambience (optional)")]
    [Tooltip("Daytime environment/ambience clip routed to Environment mixer group.")]
    public AudioClip environmentDayClip;
    [Tooltip("Nighttime environment/ambience clip routed to Environment mixer group.")]
    public AudioClip environmentNightClip;
    [Tooltip("Play environment ambience only when undocked (recommended).")]
    public bool playEnvironmentWhenUndocked = true;
    [Tooltip("Mute environment ambience while dock UI is open.")]
    public bool muteEnvironmentInDockView = true;

    [Header("Persistence Settings")]
    public bool persistAcrossScenes = true;
    public bool autoEnableInMainScene = true;

    [Header("Debug")]
    public bool enableDebugLogs = true;
    public bool showCurrentTimeInInspector = true;

    [Header("Runtime Info (Read Only)")]
    [SerializeField] private float currentHour;
    [SerializeField] private bool isMorningTime;
    [SerializeField] private bool isNightTime;
    [SerializeField] private AudioClip currentlyPlayingClip;
    [SerializeField] private AudioClip currentEnvironmentClip;

    private bool isPlayingMorningMusic = false;
    private bool isPlayingNightMusic = false;
    private bool wasOnIslandLastFrame = false;
    private bool wasIslandMusicPlayingLastFrame = false;
    private bool wasEnabledBeforeSceneChange = false;

    void Awake()
    {
        // Singleton pattern for persistence
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        
        if (persistAcrossScenes)
        {
            DontDestroyOnLoad(gameObject);
        }

        // Subscribe to scene loading for automatic enabling/disabling
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy()
    {
        // Unsubscribe from scene loading
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void Start()
    {
        if (enableDebugLogs)
            Debug.Log("[TimeBasedMusicController] Initialized and ready to play time-based music");
        
        // Ensure we're enabled if we're in the MainScene
        var currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (autoEnableInMainScene && (currentScene.name == "MainScene" || currentScene.name == "Game"))
        {
            enabled = true;
            Debug.Log("[TimeBasedMusicController] Force enabled in Start() for MainScene");
        }
    }

    private void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        Debug.Log($"[TimeBasedMusicController] Scene loaded: {scene.name}");
        
        if (autoEnableInMainScene && (scene.name == "MainScene" || scene.name == "Game"))
        {
            // Always enable for MainScene, regardless of previous state
            // This fixes the issue where controller gets disabled during LoadingScene transition
            enabled = true;
            Debug.Log("[TimeBasedMusicController] Enabled for MainScene");
            
            // Reset the state tracking
            wasEnabledBeforeSceneChange = false;
        }
        else if (scene.name != "MainScene" && scene.name != "Game")
        {
            // Only disable for non-MainScene scenes that are not loading scenes
            // Don't disable during LoadingScene to prevent the re-enable issue
            if (scene.name != "LoadingScene" && scene.name != "LoadingScreen")
            {
                wasEnabledBeforeSceneChange = enabled;
                enabled = false;
                Debug.Log("[TimeBasedMusicController] Disabled for non-MainScene");
            }
            else
            {
                Debug.Log("[TimeBasedMusicController] Keeping enabled during loading scene transition");
            }
        }
    }

    void Update()
    {
        if (GameManager.Instance == null) return;

        // Update current time info
        currentHour = GameManager.Instance.currentHour;
        isMorningTime = IsInTimeRange(currentHour, morningMusic.startHour, morningMusic.endHour);
        isNightTime = IsInTimeRange(currentHour, nightMusic.startHour, nightMusic.endHour);

        // Only suppress time-based music while the dock UI is actually open
        bool currentlyOnIsland = GameManager.Instance.IsInDockView;

        // Debug logging to help diagnose the issue
        if (enableDebugLogs && currentlyOnIsland != wasOnIslandLastFrame)
        {
            Debug.Log($"[TimeBasedMusicController] Island state changed: {wasOnIslandLastFrame} -> {currentlyOnIsland}");
        }

        // Only play time-based music when NOT on an island
        if (!currentlyOnIsland)
        {
            // Check if we just left an island
            if (wasOnIslandLastFrame)
            {
                OnExitIsland();
            }

            // Play appropriate time-based music (but only if no island music is playing)
            bool islandMusicPlaying = SoundManager.Instance != null && SoundManager.Instance.IsIslandMusicPlaying();
            
            // Only log when the state changes, not every frame
            if (islandMusicPlaying != wasIslandMusicPlayingLastFrame && enableDebugLogs)
            {
                if (islandMusicPlaying)
                {
                    Debug.Log("[TimeBasedMusicController] Island music started - skipping time-based music");
                }
                else
                {
                    Debug.Log("[TimeBasedMusicController] Island music stopped - resuming time-based music");
                }
                
                // Log detailed music state when state changes
                if (SoundManager.Instance != null)
                {
                    SoundManager.Instance.LogCurrentMusicState();
                }
            }
            wasIslandMusicPlayingLastFrame = islandMusicPlaying;
            
            if (!islandMusicPlaying)
            {
                if (isMorningTime && !isPlayingMorningMusic)
                {
                    PlayMorningMusic();
                }
                else if (isNightTime && !isPlayingNightMusic)
                {
                    PlayNightMusic();
                }
            }

            // Environment ambience (optional)
            if (playEnvironmentWhenUndocked)
            {
                if (isMorningTime)
                    EnsureEnvironment(environmentDayClip);
                else if (isNightTime)
                    EnsureEnvironment(environmentNightClip);
            }
        }
        else
        {
            // We're on an island, stop time-based music if playing
            if (isPlayingMorningMusic || isPlayingNightMusic)
            {
                if (enableDebugLogs)
                    Debug.Log("[TimeBasedMusicController] On island - stopping time-based music");
                StopTimeBasedMusic();
            }

            // Mute environment ambience while docked (optional)
            if (muteEnvironmentInDockView && currentEnvironmentClip != null)
            {
                StopEnvironment();
            }
        }

        wasOnIslandLastFrame = currentlyOnIsland;
    }

    private bool IsInTimeRange(float currentHour, float startHour, float endHour)
    {
        // Handle the case where the time range crosses midnight (e.g., 19:00 to 05:00)
        if (startHour > endHour)
        {
            return currentHour >= startHour || currentHour < endHour;
        }
        else
        {
            return currentHour >= startHour && currentHour < endHour;
        }
    }

    private void PlayMorningMusic()
    {
        if (morningMusic.musicClip == null)
        {
            if (enableDebugLogs)
                Debug.LogWarning("[TimeBasedMusicController] Morning music clip is not assigned!");
            return;
        }

        if (enableDebugLogs)
            Debug.Log($"[TimeBasedMusicController] Playing morning music: {morningMusic.musicClip.name}");

        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.PlayTimeBasedMusic(morningMusic.musicClip, true);
        }

        isPlayingMorningMusic = true;
        isPlayingNightMusic = false;
        currentlyPlayingClip = morningMusic.musicClip;

        // Debug state logging
        if (enableDebugLogs)
        {
            Debug.Log($"[TimeBasedMusicController] State Update - Morning: {isPlayingMorningMusic}, Night: {isPlayingNightMusic}, Enabled: {enabled}, Current Hour: {currentHour:F1}");
        }
    }

    private void PlayNightMusic()
    {
        if (nightMusic.musicClip == null)
        {
            if (enableDebugLogs)
                Debug.LogWarning("[TimeBasedMusicController] Night music clip is not assigned!");
            return;
        }

        if (enableDebugLogs)
            Debug.Log($"[TimeBasedMusicController] Playing night music: {nightMusic.musicClip.name}");

        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.PlayTimeBasedMusic(nightMusic.musicClip, true);
        }

        isPlayingNightMusic = true;
        isPlayingMorningMusic = false;
        currentlyPlayingClip = nightMusic.musicClip;

        // Debug state logging
        if (enableDebugLogs)
        {
            Debug.Log($"[TimeBasedMusicController] State Update - Morning: {isPlayingMorningMusic}, Night: {isPlayingNightMusic}, Enabled: {enabled}, Current Hour: {currentHour:F1}");
        }
    }

    private void StopTimeBasedMusic()
    {
        if (enableDebugLogs)
            Debug.Log("[TimeBasedMusicController] Stopping time-based music");

        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.StopTimeBasedMusic(true);
        }

        isPlayingMorningMusic = false;
        isPlayingNightMusic = false;
        currentlyPlayingClip = null;
    }

    // ---------- Environment helpers ----------
    private void EnsureEnvironment(AudioClip clip)
    {
        if (!clip) return;
        if (currentEnvironmentClip == clip) return;
        currentEnvironmentClip = clip;
        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.PlayEnvironmentAudio(clip, true);
        }
        if (enableDebugLogs)
            Debug.Log($"[TimeBasedMusicController] Environment: {clip.name}");
    }

    private void StopEnvironment()
    {
        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.StopEnvironmentAudio(true);
        }
        currentEnvironmentClip = null;
    }

    private void OnExitIsland()
    {
        if (enableDebugLogs)
            Debug.Log("[TimeBasedMusicController] Exited island, resuming time-based music check");

        // The Update method will handle playing the appropriate music
    }

    // Public methods for manual control
    public void ForcePlayMorningMusic()
    {
        PlayMorningMusic();
    }

    public void ForcePlayNightMusic()
    {
        PlayNightMusic();
    }

    public void ForceStopTimeBasedMusic()
    {
        StopTimeBasedMusic();
    }

    // Public getters
    public bool IsPlayingMorningMusic() => isPlayingMorningMusic;
    public bool IsPlayingNightMusic() => isPlayingNightMusic;
    public bool IsPlayingTimeBasedMusic() => isPlayingMorningMusic || isPlayingNightMusic;
    public AudioClip GetCurrentlyPlayingClip() => currentlyPlayingClip;
    public float GetCurrentHour() => currentHour;
    public bool IsMorningTime() => isMorningTime;
    public bool IsNightTime() => isNightTime;

    // Method to validate setup
    [ContextMenu("Validate Time-Based Music Setup")]
    public void ValidateSetup()
    {
        Debug.Log("[TimeBasedMusicController] Validating setup...");

        if (morningMusic.musicClip == null)
        {
            Debug.LogWarning("[TimeBasedMusicController] Morning music clip is not assigned!");
        }
        else
        {
            Debug.Log($"[TimeBasedMusicController] ✓ Morning music: {morningMusic.musicClip.name} ({morningMusic.startHour:00}:00 - {morningMusic.endHour:00}:00)");
        }

        if (nightMusic.musicClip == null)
        {
            Debug.LogWarning("[TimeBasedMusicController] Night music clip is not assigned!");
        }
        else
        {
            Debug.Log($"[TimeBasedMusicController] ✓ Night music: {nightMusic.musicClip.name} ({nightMusic.startHour:00}:00 - {nightMusic.endHour:00}:00)");
        }

        if (SoundManager.Instance == null)
        {
            Debug.LogWarning("[TimeBasedMusicController] SoundManager instance not found!");
        }
        else
        {
            Debug.Log("[TimeBasedMusicController] ✓ SoundManager instance found");
        }

        Debug.Log("[TimeBasedMusicController] Validation complete");
    }

    // Method to test music at specific times (useful for debugging)
    public void TestMusicAtTime(float hour)
    {
        if (enableDebugLogs)
            Debug.Log($"[TimeBasedMusicController] Testing music at hour: {hour:00}:00");

        bool testMorning = IsInTimeRange(hour, morningMusic.startHour, morningMusic.endHour);
        bool testNight = IsInTimeRange(hour, nightMusic.startHour, nightMusic.endHour);

        Debug.Log($"Morning time range ({morningMusic.startHour:00}:00 - {morningMusic.endHour:00}:00): {testMorning}");
        Debug.Log($"Night time range ({nightMusic.startHour:00}:00 - {nightMusic.endHour:00}:00): {testNight}");
    }
}

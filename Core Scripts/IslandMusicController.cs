using UnityEngine;

[System.Serializable]
public class IslandMusicData
{
    public string islandName;
    public AudioClip islandMusic;
    [TextArea(2, 4)]
    public string description;
}

public class IslandMusicController : MonoBehaviour
{
    public static IslandMusicController Instance { get; private set; }

    [Header("Island Music Settings")]
    public IslandMusicData[] islandMusicTracks = new IslandMusicData[4];
    
    [Header("Fade Settings")]
    public float fadeInTime = 2f;
    public float fadeOutTime = 2f;
    
    [Header("Persistence Settings")]
    public bool persistAcrossScenes = true;
    public bool autoEnableInMainScene = true;
    
    [Header("Debug")]
    public bool enableDebugLogs = true;

    private string currentIslandName = "";
    private bool isOnIsland = false;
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
        Debug.Log($"[IslandMusicController] Start() called - Enabled: {enabled}, GameObject Active: {gameObject.activeInHierarchy}");
        
        // Subscribe to GameManager events if available
        if (GameManager.Instance != null)
        {
            // We'll hook into the docking system through GameManager
            Debug.Log("[IslandMusicController] Initialized and ready to play island music");
        }
        else
        {
            Debug.LogWarning("[IslandMusicController] GameManager.Instance is null in Start()");
        }
        
        // Ensure we're enabled if we're in the MainScene
        var currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (autoEnableInMainScene && (currentScene.name == "MainScene" || currentScene.name == "Game"))
        {
            enabled = true;
            Debug.Log("[IslandMusicController] Force enabled in Start() for MainScene");
        }
        
        // Debug island music tracks
        if (islandMusicTracks != null)
        {
            Debug.Log($"[IslandMusicController] Island music tracks configured: {islandMusicTracks.Length}");
            for (int i = 0; i < islandMusicTracks.Length; i++)
            {
                if (islandMusicTracks[i] != null)
                {
                    Debug.Log($"[IslandMusicController] Track {i}: {islandMusicTracks[i].islandName} -> {islandMusicTracks[i].islandMusic?.name}");
                }
            }
        }
        else
        {
            Debug.LogWarning("[IslandMusicController] islandMusicTracks is null!");
        }
    }

    private void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        Debug.Log($"[IslandMusicController] Scene loaded: {scene.name}");
        
        if (autoEnableInMainScene && (scene.name == "MainScene" || scene.name == "Game"))
        {
            // Always enable for MainScene, regardless of previous state
            // This fixes the issue where controller gets disabled during LoadingScene transition
            enabled = true;
            Debug.Log("[IslandMusicController] Enabled for MainScene");
            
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
                Debug.Log("[IslandMusicController] Disabled for non-MainScene");
            }
            else
            {
                Debug.Log("[IslandMusicController] Keeping enabled during loading scene transition");
            }
        }
    }

    // Polling removed; GameManager will call PlayIslandMusic/StopIslandMusic at exact dock enter/exit

    private void OnEnterIsland(string islandName)
    {
        if (string.IsNullOrEmpty(islandName)) 
        {
            if (enableDebugLogs)
                Debug.LogWarning("[IslandMusicController] OnEnterIsland called with null or empty island name");
            return;
        }

        if (enableDebugLogs)
            Debug.Log($"[IslandMusicController] OnEnterIsland called with: '{islandName}'");

        currentIslandName = islandName;
        isOnIsland = true;

        // Stop any time-based music that might be playing
        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.StopTimeBasedMusic(true);
            if (enableDebugLogs)
                Debug.Log("[IslandMusicController] Stopped time-based music before playing island music");
        }
        else if (enableDebugLogs)
        {
            Debug.LogWarning("[IslandMusicController] SoundManager.Instance is null");
        }

        AudioClip islandMusic = GetIslandMusic(islandName);
        if (islandMusic != null && SoundManager.Instance != null)
        {
            if (enableDebugLogs)
                Debug.Log($"[IslandMusicController] Entering island: {islandName}, playing music: {islandMusic.name}");
            
            SoundManager.Instance.PlayIslandMusic(islandMusic, true);
        }
        else if (enableDebugLogs)
        {
            Debug.LogWarning($"[IslandMusicController] Cannot play music - IslandMusic: {islandMusic != null}, SoundManager: {SoundManager.Instance != null}");
        }

        // Debug state logging
        if (enableDebugLogs)
        {
            Debug.Log($"[IslandMusicController] State Update - Current Island: {currentIslandName}, On Island: {isOnIsland}, Enabled: {enabled}");
        }
    }

    private void OnExitIsland()
    {
        if (string.IsNullOrEmpty(currentIslandName)) return;

        if (enableDebugLogs)
            Debug.Log($"[IslandMusicController] Exiting island: {currentIslandName}");

        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.StopIslandMusic(true);
        }

        currentIslandName = "";
        isOnIsland = false;

        // Debug state logging
        if (enableDebugLogs)
        {
            Debug.Log($"[IslandMusicController] State Update - Current Island: {currentIslandName}, On Island: {isOnIsland}, Enabled: {enabled}");
        }
    }

    private void OnSwitchIsland(string newIslandName)
    {
        if (string.IsNullOrEmpty(newIslandName)) return;

        if (enableDebugLogs)
            Debug.Log($"[IslandMusicController] Switching from {currentIslandName} to {newIslandName}");

        OnExitIsland();
        OnEnterIsland(newIslandName);
    }

    private AudioClip GetIslandMusic(string islandName)
    {
        if (islandMusicTracks == null) 
        {
            if (enableDebugLogs)
                Debug.LogWarning("[IslandMusicController] islandMusicTracks is null");
            return null;
        }

        if (enableDebugLogs)
            Debug.Log($"[IslandMusicController] Looking for music for island: '{islandName}'");

        // First try exact match
        foreach (var track in islandMusicTracks)
        {
            if (track != null && track.islandName == islandName)
            {
                if (enableDebugLogs)
                    Debug.Log($"[IslandMusicController] Found exact match: {track.islandName} -> {track.islandMusic?.name}");
                return track.islandMusic;
            }
        }

        // Try case-insensitive match
        foreach (var track in islandMusicTracks)
        {
            if (track != null && string.Equals(track.islandName, islandName, System.StringComparison.OrdinalIgnoreCase))
            {
                if (enableDebugLogs)
                    Debug.Log($"[IslandMusicController] Found case-insensitive match: {track.islandName} -> {track.islandMusic?.name}");
                return track.islandMusic;
            }
        }

        // Try partial match (contains)
        foreach (var track in islandMusicTracks)
        {
            if (track != null && (track.islandName.Contains(islandName) || islandName.Contains(track.islandName)))
            {
                if (enableDebugLogs)
                    Debug.Log($"[IslandMusicController] Found partial match: {track.islandName} -> {track.islandMusic?.name}");
                return track.islandMusic;
            }
        }

        // Fallback: use first available track if none match
        if (islandMusicTracks.Length > 0 && islandMusicTracks[0] != null && islandMusicTracks[0].islandMusic != null)
        {
            if (enableDebugLogs)
                Debug.Log($"[IslandMusicController] Using fallback music: {islandMusicTracks[0].islandName} -> {islandMusicTracks[0].islandMusic.name}");
            return islandMusicTracks[0].islandMusic;
        }

        if (enableDebugLogs)
            Debug.LogWarning($"[IslandMusicController] No music found for island: '{islandName}' and no fallback available");
        return null;
    }

    // Public method to manually trigger island music (useful for testing or special cases)
    public void PlayIslandMusic(string islandName)
    {
        OnEnterIsland(islandName);
    }

    // Public method to stop island music
    public void StopIslandMusic()
    {
        OnExitIsland();
    }

    // Method to get current island name
    public string GetCurrentIslandName()
    {
        return currentIslandName;
    }

    // Method to check if currently on an island
    public bool IsOnIsland()
    {
        return isOnIsland;
    }

    // Method to get all available island names
    public string[] GetAvailableIslandNames()
    {
        if (islandMusicTracks == null) return new string[0];

        var names = new System.Collections.Generic.List<string>();
        foreach (var track in islandMusicTracks)
        {
            if (track != null && !string.IsNullOrEmpty(track.islandName))
            {
                names.Add(track.islandName);
            }
        }
        return names.ToArray();
    }

    // Method to validate island music setup
    [ContextMenu("Validate Island Music Setup")]
    public void ValidateSetup()
    {
        if (islandMusicTracks == null || islandMusicTracks.Length == 0)
        {
            Debug.LogWarning("[IslandMusicController] No island music tracks configured!");
            return;
        }

        int validTracks = 0;
        for (int i = 0; i < islandMusicTracks.Length; i++)
        {
            var track = islandMusicTracks[i];
            if (track == null)
            {
                Debug.LogWarning($"[IslandMusicController] Track {i} is null!");
                continue;
            }

            if (string.IsNullOrEmpty(track.islandName))
            {
                Debug.LogWarning($"[IslandMusicController] Track {i} has no island name!");
                continue;
            }

            if (track.islandMusic == null)
            {
                Debug.LogWarning($"[IslandMusicController] Track {i} ({track.islandName}) has no audio clip!");
                continue;
            }

            validTracks++;
            Debug.Log($"[IslandMusicController] ✓ Track {i}: {track.islandName} -> {track.islandMusic.name}");
        }

        Debug.Log($"[IslandMusicController] Validation complete: {validTracks}/{islandMusicTracks.Length} tracks are valid");
    }
}

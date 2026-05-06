using UnityEngine;

/// <summary>
/// This script helps set up the complete sound system for Lusong.
/// Attach this to a GameObject in your scene and use the context menu to set up everything automatically.
/// </summary>
public class SoundSystemSetup : MonoBehaviour
{
    [Header("Auto-Setup")]
    [Tooltip("Automatically set up the sound system when the scene starts")]
    public bool autoSetupOnStart = true;

    [Header("Sound System Components")]
    [SerializeField] private SoundManager soundManager;
    [SerializeField] private IslandMusicController islandMusicController;
    [SerializeField] private TimeBasedMusicController timeBasedMusicController;
    [SerializeField] private SoundEffectsManager soundEffectsManager;

    [Header("UI Components")]
    [SerializeField] private VolumeSettingsUI mainMenuVolumeUI;
    [SerializeField] private VolumeSettingsUI gameplayVolumeUI;

    void Start()
    {
        if (autoSetupOnStart)
        {
            SetupSoundSystem();
        }
    }

    [ContextMenu("Setup Sound System")]
    public void SetupSoundSystem()
    {
        Debug.Log("[SoundSystemSetup] Setting up Lusong sound system...");

        // Create SoundManager if it doesn't exist
        if (soundManager == null)
        {
            GameObject soundManagerObject = new GameObject("SoundManager");
            soundManager = soundManagerObject.AddComponent<SoundManager>();
            Debug.Log("[SoundSystemSetup] Created SoundManager");
        }

        // Create IslandMusicController if it doesn't exist
        if (islandMusicController == null)
        {
            GameObject islandMusicObject = new GameObject("IslandMusicController");
            islandMusicController = islandMusicObject.AddComponent<IslandMusicController>();
            Debug.Log("[SoundSystemSetup] Created IslandMusicController");
        }

        // Create TimeBasedMusicController if it doesn't exist
        if (timeBasedMusicController == null)
        {
            GameObject timeBasedMusicObject = new GameObject("TimeBasedMusicController");
            timeBasedMusicController = timeBasedMusicObject.AddComponent<TimeBasedMusicController>();
            Debug.Log("[SoundSystemSetup] Created TimeBasedMusicController");
        }

        // Create SoundEffectsManager if it doesn't exist
        if (soundEffectsManager == null)
        {
            GameObject soundEffectsObject = new GameObject("SoundEffectsManager");
            soundEffectsManager = soundEffectsObject.AddComponent<SoundEffectsManager>();
            Debug.Log("[SoundSystemSetup] Created SoundEffectsManager");
        }

        // Parent all sound system objects under this GameObject
        if (soundManager != null)
            soundManager.transform.SetParent(transform);
        if (islandMusicController != null)
            islandMusicController.transform.SetParent(transform);
        if (timeBasedMusicController != null)
            timeBasedMusicController.transform.SetParent(transform);
        if (soundEffectsManager != null)
            soundEffectsManager.transform.SetParent(transform);

        Debug.Log("[SoundSystemSetup] Sound system setup complete!");
        Debug.Log("[SoundSystemSetup] Next steps:");
        Debug.Log("1. Assign your Audio Mixer Groups to SoundManager");
        Debug.Log("2. Assign island music clips to IslandMusicController");
        Debug.Log("3. Assign morning/night music clips to TimeBasedMusicController");
        Debug.Log("4. Assign sound effects and dialogue clips to SoundEffectsManager");
        Debug.Log("5. Create VolumeSettingsUI components for your main menu and gameplay settings panels");
    }

    [ContextMenu("Validate Sound System")]
    public void ValidateSoundSystem()
    {
        Debug.Log("[SoundSystemSetup] Validating sound system...");

        bool allValid = true;

        // Validate SoundManager
        if (soundManager == null)
        {
            Debug.LogError("[SoundSystemSetup] SoundManager is missing!");
            allValid = false;
        }
        else
        {
            Debug.Log("[SoundSystemSetup] ✓ SoundManager found");
        }

        // Validate IslandMusicController
        if (islandMusicController == null)
        {
            Debug.LogError("[SoundSystemSetup] IslandMusicController is missing!");
            allValid = false;
        }
        else
        {
            Debug.Log("[SoundSystemSetup] ✓ IslandMusicController found");
            islandMusicController.ValidateSetup();
        }

        // Validate TimeBasedMusicController
        if (timeBasedMusicController == null)
        {
            Debug.LogError("[SoundSystemSetup] TimeBasedMusicController is missing!");
            allValid = false;
        }
        else
        {
            Debug.Log("[SoundSystemSetup] ✓ TimeBasedMusicController found");
            timeBasedMusicController.ValidateSetup();
        }

        // Validate SoundEffectsManager
        if (soundEffectsManager == null)
        {
            Debug.LogError("[SoundSystemSetup] SoundEffectsManager is missing!");
            allValid = false;
        }
        else
        {
            Debug.Log("[SoundSystemSetup] ✓ SoundEffectsManager found");
            soundEffectsManager.ValidateSetup();
        }

        // Validate UI Components
        if (mainMenuVolumeUI == null)
        {
            Debug.LogWarning("[SoundSystemSetup] Main menu VolumeSettingsUI is not assigned");
        }
        else
        {
            Debug.Log("[SoundSystemSetup] ✓ Main menu VolumeSettingsUI found");
        }

        if (gameplayVolumeUI == null)
        {
            Debug.LogWarning("[SoundSystemSetup] Gameplay VolumeSettingsUI is not assigned");
        }
        else
        {
            Debug.Log("[SoundSystemSetup] ✓ Gameplay VolumeSettingsUI found");
        }

        if (allValid)
        {
            Debug.Log("[SoundSystemSetup] ✓ Sound system validation passed!");
        }
        else
        {
            Debug.LogError("[SoundSystemSetup] ✗ Sound system validation failed!");
        }
    }

    [ContextMenu("Create Example Audio Mixer")]
    public void CreateExampleAudioMixer()
    {
        Debug.Log("[SoundSystemSetup] To create an Audio Mixer:");
        Debug.Log("1. Right-click in Project window");
        Debug.Log("2. Create > Audio > Audio Mixer");
        Debug.Log("3. Name it 'LusongAudioMixer'");
        Debug.Log("4. Create 4 Groups: 'BackgroundMusic', 'SFX', 'Environment', 'Dialogue'");
        Debug.Log("5. Assign these groups to SoundManager in the inspector");
    }

    [ContextMenu("Show Setup Instructions")]
    public void ShowSetupInstructions()
    {
        Debug.Log("=== LUSONG SOUND SYSTEM SETUP INSTRUCTIONS ===");
        Debug.Log("");
        Debug.Log("1. AUDIO MIXER SETUP:");
        Debug.Log("   - Create an Audio Mixer (Right-click > Create > Audio > Audio Mixer)");
        Debug.Log("   - Create 4 groups: BackgroundMusic, SFX, Environment, Dialogue");
        Debug.Log("   - Assign these groups to SoundManager");
        Debug.Log("");
        Debug.Log("2. ISLAND MUSIC SETUP:");
        Debug.Log("   - Assign 4 island music clips to IslandMusicController");
        Debug.Log("   - Set island names to match your Island.cs islandName values");
        Debug.Log("   - Music will automatically play when docking to islands");
        Debug.Log("");
        Debug.Log("3. TIME-BASED MUSIC SETUP:");
        Debug.Log("   - Assign morning music clip (plays 5 AM - 7 PM)");
        Debug.Log("   - Assign night music clip (plays 7 PM - 5 AM)");
        Debug.Log("   - Music will automatically switch based on game time");
        Debug.Log("");
        Debug.Log("4. SOUND EFFECTS SETUP:");
        Debug.Log("   - Add sound effect entries to SoundEffectsManager");
        Debug.Log("   - Add dialogue entries to SoundEffectsManager");
        Debug.Log("   - Use PlaySoundEffect() and PlayDialogue() methods in code");
        Debug.Log("");
        Debug.Log("5. VOLUME UI SETUP:");
        Debug.Log("   - Add VolumeSettingsUI component to your settings panels");
        Debug.Log("   - Assign sliders and labels for each volume type");
        Debug.Log("   - UI will automatically sync with SoundManager");
        Debug.Log("");
        Debug.Log("6. USAGE IN CODE:");
        Debug.Log("   - SoundManager.Instance.PlaySFX(clip)");
        Debug.Log("   - SoundEffectsManager.Instance.PlaySoundEffect('effectName')");
        Debug.Log("   - SoundEffectsManager.Instance.PlayDialogue('dialogueID')");
        Debug.Log("");
        Debug.Log("=== SETUP COMPLETE ===");
    }
}

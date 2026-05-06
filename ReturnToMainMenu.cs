using UnityEngine;
using UnityEngine.SceneManagement;
using SaveSystem;

public class ReturnToMainMenu : MonoBehaviour
{
    public string mainMenuScene = "MainMenu";
    
    public void Go()
    {
        Debug.Log("[ReturnToMainMenu] Starting comprehensive cleanup before returning to main menu...");
        
        // SFX: main menu button clicked
        if (SoundEffectsManager.Instance != null)
            SoundEffectsManager.Instance.PlaySoundEffect("MenuButton");

        // CRITICAL: Stop ALL gameplay music and disable controllers before returning to main menu
        StopAllGameplayMusic();

        // Minimal cleanup - just close panels, don't mess with references
        var gameplayButtons = FindObjectOfType<GameplayUIButtons>();
        if (gameplayButtons != null)
        {
            gameplayButtons.ForceCloseAllPanels();
        }

        // CRITICAL: Save current progress ONLY if user explicitly saves
        // NO AUTO-SAVE when returning to main menu
        Debug.Log("[ReturnToMainMenu] NO AUTO-SAVE - user must manually save if desired");

        // CRITICAL: Clear ALL persistent data to prevent contamination
        ClearAllPersistentData();
        
        // Use loading scene to transition to main menu
        // Main menu return flow: MainScene → LoadingScreen → MainMenu
        // CRITICAL: Use current slot instead of 0 to preserve slot context
        int currentSlot = GameLoadRequest.SelectedSlot > 0 ? GameLoadRequest.SelectedSlot : 1;
        GameLoadRequest.RequestLoadWithLoading(currentSlot, mainMenuScene);
        
        // CRITICAL: Re-enable main menu audio when returning to main menu
        ReEnableMainMenuMusic();
    }

    /// <summary>
    /// CRITICAL: Stop ALL gameplay music and disable controllers before returning to main menu
    /// This prevents night music from playing in main menu and intro cutscene
    /// </summary>
    private void StopAllGameplayMusic()
    {
        Debug.Log("[ReturnToMainMenu] Stopping ALL gameplay music and disabling controllers...");
        
        try
        {
            // 1. Stop all SoundManager music
            if (SoundManager.Instance != null)
            {
                SoundManager.Instance.StopBackgroundMusic(false); // Immediate stop
                SoundManager.Instance.StopIslandMusic(false); // Immediate stop
                SoundManager.Instance.StopTimeBasedMusic(false); // Immediate stop
                SoundManager.Instance.StopEnvironmentAudio(false); // Immediate stop
                Debug.Log("[ReturnToMainMenu] Stopped all SoundManager music");
            }
            
            // 2. Disable IslandMusicController
            var islandController = FindFirstObjectByType<IslandMusicController>();
            if (islandController != null)
            {
                islandController.enabled = false;
                Debug.Log("[ReturnToMainMenu] Disabled IslandMusicController");
            }
            
            // 3. Disable TimeBasedMusicController (this prevents night music in main menu)
            var timeBasedController = FindFirstObjectByType<TimeBasedMusicController>();
            if (timeBasedController != null)
            {
                timeBasedController.enabled = false;
                Debug.Log("[ReturnToMainMenu] Disabled TimeBasedMusicController");
            }
            
            // 4. Disable SoundManager sound controllers
            if (SoundManager.Instance != null)
            {
                SoundManager.Instance.DisableSoundControllers();
                Debug.Log("[ReturnToMainMenu] Disabled SoundManager sound controllers");
            }
            
            Debug.Log("[ReturnToMainMenu] Successfully stopped all gameplay music and disabled controllers");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[ReturnToMainMenu] Error stopping gameplay music: {e.Message}");
        }
    }

    /// <summary>
    /// CRITICAL: Re-enable main menu music when returning to main menu
    /// This ensures main menu music plays correctly
    /// </summary>
    private void ReEnableMainMenuMusic()
    {
        Debug.Log("[ReturnToMainMenu] Re-enabling main menu music...");
        
        try
        {
            // Re-enable MainMenuAudioManager
        if (MainMenuAudioManager.Instance != null)
            {
                MainMenuAudioManager.Instance.ReEnableForMainMenu();
                Debug.Log("[ReturnToMainMenu] Re-enabled MainMenuAudioManager");
            }
            else
            {
                Debug.LogWarning("[ReturnToMainMenu] MainMenuAudioManager.Instance is null");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[ReturnToMainMenu] Error re-enabling main menu music: {e.Message}");
        }
    }

    /// <summary>
    /// CRITICAL: Clear ALL persistent data to prevent contamination when returning to main menu
    /// This ensures that no data from the previous session persists in singletons
    /// </summary>
    private void ClearAllPersistentData()
    {
        Debug.Log("[ReturnToMainMenu] Clearing ALL persistent data to prevent contamination...");
        
        try
        {
            // 1. Clear GameManager data
            ClearGameManagerData();
            
            // 2. Clear all inventory data
            ClearAllInventoryData();
            
            // 3. Clear all quest and story data
            ClearAllQuestAndStoryData();
            
            // 4. Clear all achievement data
            ClearAllAchievementData();
            
            // 5. Clear all fishdex data
            ClearAllFishdexData();
            
            // 6. Clear all encounter data
            ClearAllEncounterData();
            
            // 7. Clear all collector data
            ClearAllCollectorData();
            
            // 8. Clear all PlayerPrefs data for current slot
            ClearAllPlayerPrefsForCurrentSlot();
            
        Debug.Log("[ReturnToMainMenu] Successfully cleared ALL persistent data");
    }
    catch (System.Exception e)
    {
        Debug.LogError($"[ReturnToMainMenu] Error clearing persistent data: {e.Message}");
    }
}

/// <summary>
/// Clear all first meet flags using PlayerPrefs directly
/// </summary>
private void ClearAllFirstMeetFlags()
{
    Debug.Log("[ReturnToMainMenu] Clearing all first meet flags...");
    
    try
    {
        // Get current slot prefix
        int currentSlot = GameLoadRequest.SelectedSlot;
        string slotPrefix = currentSlot > 0 ? $"S{currentSlot}_" : "";
        
        Debug.Log($"[ReturnToMainMenu] Clearing first meet flags for slot prefix: '{slotPrefix}' (GameLoadRequest.SelectedSlot: {currentSlot})");
        
        // Clear all first meet flags for the current slot
        var knownNPCs = new[] { "Mayor", "Andeng", "Carding", "Jopay", "Kulas", "Kyla", "Researcher" };
        foreach (var npc in knownNPCs)
        {
            // Clear both QuestProgressTracker and PlayerPrefs versions
            QuestProgressTracker.SetBool($"FirstMeet_{npc}IntroDone", false);
            PlayerPrefs.DeleteKey($"{slotPrefix}FirstMeet_{npc}IntroDone");
        }
        
        // Clear any other first meet flags that might exist
        PlayerPrefs.DeleteKey($"{slotPrefix}FirstMeet_Mayor");
        PlayerPrefs.DeleteKey($"{slotPrefix}FirstMeet_Andeng");
        PlayerPrefs.DeleteKey($"{slotPrefix}FirstMeet_Carding");
        PlayerPrefs.DeleteKey($"{slotPrefix}FirstMeet_Jopay");
        PlayerPrefs.DeleteKey($"{slotPrefix}FirstMeet_Kulas");
        PlayerPrefs.DeleteKey($"{slotPrefix}FirstMeet_Kyla");
        PlayerPrefs.DeleteKey($"{slotPrefix}FirstMeet_Researcher");
        
        PlayerPrefs.Save();
        Debug.Log($"[ReturnToMainMenu] Cleared all first meet flags for slot {currentSlot}");
    }
    catch (System.Exception e)
    {
        Debug.LogError($"[ReturnToMainMenu] Error clearing first meet flags: {e.Message}");
    }
}

    /// <summary>
    /// Clear GameManager data
    /// </summary>
    private void ClearGameManagerData()
    {
        Debug.Log("[ReturnToMainMenu] Clearing GameManager data...");
        
        var gameManager = GameManager.Instance;
        if (gameManager != null)
        {
            // Reset to default values
            gameManager.ResetToDefaultValues();
            Debug.Log("[ReturnToMainMenu] Cleared GameManager data");
        }
    }

    /// <summary>
    /// Clear all inventory data
    /// </summary>
    private void ClearAllInventoryData()
    {
        Debug.Log("[ReturnToMainMenu] Clearing all inventory data...");
        
        try
        {
            // Clear boat inventory
            var boatManager = InventoryManager.I;
            if (boatManager != null)
            {
                ClearInventoryManager(boatManager, "boat inventory");
            }
            
            // Clear rig engines
            var engineManager = EngineInventoryManager.I;
            if (engineManager != null)
            {
                ClearInventoryManager(engineManager, "rig engine");
            }
            
            // Clear rig gear
            var gearManager = RigGearInventoryManager.I;
            if (gearManager != null)
            {
                ClearInventoryManager(gearManager, "rig gear");
            }
            
            Debug.Log("[ReturnToMainMenu] Cleared all inventory data");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[ReturnToMainMenu] Error clearing inventory data: {e.Message}");
        }
    }

    /// <summary>
    /// Clear a specific inventory manager using reflection
    /// </summary>
    private void ClearInventoryManager(object manager, string managerType)
    {
        try
        {
            var itemsField = manager.GetType().GetField("items", 
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var byGridIdField = manager.GetType().GetField("byGridId",
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            
            if (itemsField != null)
            {
                var items = itemsField.GetValue(manager) as System.Collections.IList;
                if (items != null) 
                {
                    items.Clear();
                    Debug.Log($"[ReturnToMainMenu] Cleared {managerType} items list");
                }
            }
            
            if (byGridIdField != null)
            {
                var byGridId = byGridIdField.GetValue(manager) as System.Collections.IDictionary;
                if (byGridId != null)
                {
                    byGridId.Clear();
                    Debug.Log($"[ReturnToMainMenu] Cleared {managerType} byGridId dictionary");
                }
            }
            
            // Trigger change event
            try
            {
                var onChangedField = manager.GetType().GetField("onChanged",
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (onChangedField != null)
                {
                    var onChanged = onChangedField.GetValue(manager) as System.Action;
                    onChanged?.Invoke();
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[ReturnToMainMenu] Could not trigger {managerType} change event: {ex.Message}");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[ReturnToMainMenu] Error clearing {managerType} manager: {e.Message}");
        }
    }

    /// <summary>
    /// Clear all quest and story data
    /// </summary>
    private void ClearAllQuestAndStoryData()
    {
        Debug.Log("[ReturnToMainMenu] Clearing all quest and story data...");
        
        try
        {
            // Clear QuestManager data
            var questManager = QuestManager.Instance;
            if (questManager != null)
            {
                questManager.ResetAll(silent: true);
                Debug.Log("[ReturnToMainMenu] Cleared QuestManager data");
            }
            
            // Clear QuestProgressTracker data
            QuestProgressTracker.ClearAllProgress();
            Debug.Log("[ReturnToMainMenu] Cleared QuestProgressTracker data");
            
            // Clear NPC meeting data
            var npcBridge = NPCDataBridge.Instance;
            if (npcBridge != null)
            {
                // Clear all NPC meeting flags
                var knownNPCs = new[] { "Mayor", "Andeng", "Carding", "Jopay", "Kulas", "Kyla", "Researcher" };
                foreach (var npc in knownNPCs)
                {
                    QuestProgressTracker.SetBool($"FirstMeet_{npc}IntroDone", false);
                }
                Debug.Log("[ReturnToMainMenu] Cleared NPC meeting data");
            }
            
            // Clear all first meet flags using PlayerPrefs directly
            ClearAllFirstMeetFlags();
            
            // Clear all global flags
            var knownGlobalFlags = new[]
            {
                "PollutionMeterUnlocked", "KarmaMeterUnlocked",
                "BakunawaSeen10", "BakunawaSeen20", "BakunawaSeen30", "BakunawaSeen40", "BakunawaSeen50",
                "BakunawaSeen60", "BakunawaSeen70", "BakunawaSeen80", "BakunawaSeen90", "BakunawaSeen100"
            };
            
            foreach (var flag in knownGlobalFlags)
            {
                QuestProgressTracker.SetBool(flag, false);
            }
            Debug.Log("[ReturnToMainMenu] Cleared all global flags");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[ReturnToMainMenu] Error clearing quest and story data: {e.Message}");
        }
    }

    /// <summary>
    /// Clear all achievement data
    /// </summary>
    private void ClearAllAchievementData()
    {
        Debug.Log("[ReturnToMainMenu] Clearing all achievement data...");
        
        try
        {
            // Clear achievements using the proper method
            AchievementTracker.ResetAllAchievements();
            Debug.Log("[ReturnToMainMenu] Cleared all achievements");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[ReturnToMainMenu] Error clearing achievements: {e.Message}");
        }
    }

    /// <summary>
    /// Clear all fishdex data
    /// </summary>
    private void ClearAllFishdexData()
    {
        Debug.Log("[ReturnToMainMenu] Clearing all fishdex data...");
        
        try
        {
            // Clear FishdexTracker data
            var clearMethod = typeof(FishdexTracker).GetMethod("ClearAllCaughtFish", 
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            if (clearMethod != null)
            {
                clearMethod.Invoke(null, null);
                Debug.Log("[ReturnToMainMenu] Cleared all fishdex data");
            }
            else
            {
                Debug.LogWarning("[ReturnToMainMenu] Could not find ClearAllCaughtFish method");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[ReturnToMainMenu] Error clearing fishdex data: {e.Message}");
        }
    }

    /// <summary>
    /// Clear all encounter data
    /// </summary>
    private void ClearAllEncounterData()
    {
        Debug.Log("[ReturnToMainMenu] Clearing all encounter data...");
        
        try
        {
            var knownEncounters = new[] { "Shokoy", "Sirena", "Berberoka", "Bakunawa" };
            foreach (var encounter in knownEncounters)
            {
                EncounterTracker.Clear(encounter);
            }
            Debug.Log("[ReturnToMainMenu] Cleared all encounters");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[ReturnToMainMenu] Error clearing encounters: {e.Message}");
        }
    }

    /// <summary>
    /// Clear all collector data
    /// </summary>
    private void ClearAllCollectorData()
    {
        Debug.Log("[ReturnToMainMenu] Clearing all collector data...");
        
        try
        {
            var collectorDeployer = FindFirstObjectByType<CollectorDeployer>();
            if (collectorDeployer != null)
            {
                collectorDeployer.ClearAllDeployedCollectors();
                Debug.Log("[ReturnToMainMenu] Cleared all deployed collectors");
            }
            else
            {
                Debug.LogWarning("[ReturnToMainMenu] CollectorDeployer not found - cannot clear collectors");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[ReturnToMainMenu] Error clearing collectors: {e.Message}");
        }
    }

    /// <summary>
    /// Clear all PlayerPrefs data for the current slot
    /// </summary>
    private void ClearAllPlayerPrefsForCurrentSlot()
    {
        Debug.Log("[ReturnToMainMenu] Clearing all PlayerPrefs data for current slot...");
        
        try
        {
            int currentSlot = GameLoadRequest.SelectedSlot;
            string slotPrefix = $"S{Mathf.Clamp(currentSlot, 1, 3)}_";
            
            // Clear all known PlayerPrefs keys for this slot
            var knownKeys = new[]
            {
                // Quest progress keys
                "questProgressInts", "questProgressBools", "questProgressStrings",
                
                // First meet flags
                "FirstMeet_MayorIntroDone", "FirstMeet_AndengIntroDone", "FirstMeet_CardingIntroDone",
                "FirstMeet_JopayIntroDone", "FirstMeet_KulasIntroDone", "FirstMeet_KylaIntroDone", "FirstMeet_ResearcherIntroDone",
                
                // Global flags
                "PollutionMeterUnlocked", "KarmaMeterUnlocked",
                "BakunawaSeen10", "BakunawaSeen20", "BakunawaSeen30", "BakunawaSeen40", "BakunawaSeen50",
                "BakunawaSeen60", "BakunawaSeen70", "BakunawaSeen80", "BakunawaSeen90", "BakunawaSeen100",
                
                // Achievement keys
                "pollution_zero_3_days", "karma_zero_3_days", "sell_50_trash", "sell_50_oil", "catch_50_fish",
                "catch_all_species", "use_all_traditional_methods", "mercy_catch", "tycoon_of_tides",
                
                // Fishdex keys
                "caught_fish_", "fishdex_",
                
                // Encounter keys
                "encounter_Shokoy", "encounter_Sirena", "encounter_Berberoka", "encounter_Bakunawa",
                
                // Player data keys
                "PLAYER_COINS", "PLAYER_POSITION_X", "PLAYER_POSITION_Y", "PLAYER_POSITION_Z",
                "PLAYER_ROTATION_X", "PLAYER_ROTATION_Y", "PLAYER_ROTATION_Z", "PLAYER_ROTATION_W"
            };
            
            foreach (var key in knownKeys)
            {
                string fullKey = $"{slotPrefix}{key}";
                if (PlayerPrefs.HasKey(fullKey))
                {
                    PlayerPrefs.DeleteKey(fullKey);
                }
            }
            
            // Also clear non-slot-specific keys that might persist
            foreach (var key in knownKeys)
            {
                if (PlayerPrefs.HasKey(key))
                {
                    PlayerPrefs.DeleteKey(key);
                }
            }
            
            // Clear any remaining keys that start with the slot prefix
            // Note: Unity doesn't provide a way to enumerate PlayerPrefs keys, so we clear known ones
            
            Debug.Log($"[ReturnToMainMenu] Cleared all PlayerPrefs data for slot {currentSlot} (prefix: {slotPrefix})");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[ReturnToMainMenu] Error clearing PlayerPrefs data: {e.Message}");
        }
    }
}

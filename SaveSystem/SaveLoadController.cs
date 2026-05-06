using UnityEngine;
using UnityEngine.SceneManagement;

namespace SaveSystem
{
    /// <summary>
    /// Main controller for save/load functionality
    /// </summary>
    public class SaveLoadController : MonoBehaviour
    {
        public static SaveLoadController Instance { get; private set; }

        [Header("UI References")]
        public SaveSlotPanel saveSlotPanel;
        public GameObject mainMenuUI;
        public GameObject gameplayUI;

        [Header("Configuration")]
        public string gameplaySceneName = "MainScene";
        public string mainMenuSceneName = "MainMenu";

        private bool isLoadingFromMainMenu = false;

        void OnEnable()
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        void OnDisable()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        void Awake()
        {
            // Set static instance
            if (Instance == null)
            {
                Instance = this;
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            // Ensure SaveManager exists
            if (SaveManager.Instance == null)
            {
                var saveManagerGO = new GameObject("SaveManager");
                saveManagerGO.AddComponent<SaveManager>();
            }

            // Ensure bridge components exist
            if (QuestDataBridge.Instance == null)
            {
                var questBridgeGO = new GameObject("QuestDataBridge");
                questBridgeGO.AddComponent<QuestDataBridge>();
            }

            if (InventoryDataBridge.Instance == null)
            {
                var inventoryBridgeGO = new GameObject("InventoryDataBridge");
                inventoryBridgeGO.AddComponent<InventoryDataBridge>();
            }

            if (NPCDataBridge.Instance == null)
            {
                var npcBridgeGO = new GameObject("NPCDataBridge");
                npcBridgeGO.AddComponent<NPCDataBridge>();
            }

        }

        void Start()
        {
            string currentScene = SceneManager.GetActiveScene().name;
            Debug.Log($"[SaveLoadController] Start() called in scene: {currentScene} - GameLoadRequest.LoadSaveOnStart: {GameLoadRequest.LoadSaveOnStart}, GameLoadRequest.SelectedSlot: {GameLoadRequest.SelectedSlot}");
            
            // CRITICAL: Validate slot number (must be 1, 2, or 3)
            if (GameLoadRequest.SelectedSlot < 1 || GameLoadRequest.SelectedSlot > 3)
            {
                Debug.LogError($"[SaveLoadController] CRITICAL: Invalid slot {GameLoadRequest.SelectedSlot} - must be between 1 and 3! Defaulting to slot 1.");
                GameLoadRequest.SetSelectedSlot(1);
            }
            
            // Only handle loading logic in the MainScene, not in MainMenu
            if (currentScene == mainMenuSceneName)
            {
                Debug.Log($"[SaveLoadController] SaveLoadController started in MainMenu scene - this should not happen. SaveLoadController should only be in MainScene.");
                return;
            }
            
            // Check if we should load a save on start
            if (GameLoadRequest.LoadSaveOnStart == true)
            {
                Debug.Log($"[SaveLoadController] LoadSaveOnStart is true, calling LoadGameOnStart()");
                LoadGameOnStart();
            }
            else if (GameLoadRequest.LoadSaveOnStart == false)
            {
                // New game - load the slot data that was created in main menu
                Debug.Log($"[SaveLoadController] New game detected, loading slot {GameLoadRequest.SelectedSlot} data");
                
                // CRITICAL: Load the slot data that was created in the main menu
                // This ensures the new game uses the correct slot's data (1, 2, or 3)
                Debug.Log($"[SaveLoadController] Loading new game data from slot {GameLoadRequest.SelectedSlot}");
                LoadGameOnStart(); // This will load the slot data that was created
            }
            else
            {
                // LoadSaveOnStart is null - this shouldn't happen in normal flow
                Debug.LogWarning($"[SaveLoadController] LoadSaveOnStart is null in scene {currentScene} - this indicates a problem in the flow");
            }
        }

        /// <summary>
        /// Show load game panel
        /// </summary>
        public void ShowLoadGamePanel()
        {
            Debug.Log($"[SaveLoadController] ShowLoadGamePanel called");
            
            if (saveSlotPanel == null) 
            {
                Debug.LogError("[SaveLoadController] saveSlotPanel is null!");
                return;
            }

            // Determine if we're loading from main menu or gameplay
            isLoadingFromMainMenu = (SceneManager.GetActiveScene().name == mainMenuSceneName);
            Debug.Log($"[SaveLoadController] ShowLoadGamePanel - isLoadingFromMainMenu: {isLoadingFromMainMenu}, current scene: {SceneManager.GetActiveScene().name}");
            
            Debug.Log($"[SaveLoadController] Calling saveSlotPanel.ShowLoadPanel with OnLoadSlotSelected callback");
            saveSlotPanel.ShowLoadPanel(OnLoadSlotSelected, OnLoadPanelClosed);
        }

        /// <summary>
        /// Show save game panel
        /// </summary>
        public void ShowSaveGamePanel()
        {
            if (saveSlotPanel == null) return;

            isLoadingFromMainMenu = false;
            saveSlotPanel.ShowSavePanel(OnSaveSlotSelected, OnSavePanelClosed);
        }

        /// <summary>
        /// Quick save to current slot (based on GameLoadRequest.SelectedSlot)
        /// </summary>
        public void QuickSave()
        {
            if (SaveManager.Instance != null)
            {
                // Use 1-based slot directly - no conversion needed!
                int slot = GameLoadRequest.SelectedSlot;
                Debug.Log($"[SaveLoadController] QuickSave - Using slot: {slot} (1-based)");
                
                bool success = SaveManager.Instance.SaveGame(slot);
                if (success)
                {
                    Debug.Log($"[SaveLoadController] Quick save successful to slot {slot}");
                }
                else
                {
                    Debug.LogError($"[SaveLoadController] Quick save failed to slot {slot}");
                }
            }
        }

        /// <summary>
        /// Quick load from current slot (based on GameLoadRequest.SelectedSlot)
        /// </summary>
        public void QuickLoad()
        {
            if (SaveManager.Instance != null)
            {
                // Use 1-based slot directly - no conversion needed!
                int slot = GameLoadRequest.SelectedSlot;
                Debug.Log($"[SaveLoadController] QuickLoad - Using slot: {slot} (1-based)");
                
                bool success = SaveManager.Instance.LoadGame(slot);
                if (success)
                {
                    Debug.Log($"[SaveLoadController] Quick load successful from slot {slot}");
                }
                else
                {
                    Debug.LogError($"[SaveLoadController] Quick load failed from slot {slot}");
                }
            }
        }

        /// <summary>
        /// Handle slot selection in load panel
        /// slot: 1-based (1, 2, 3) from UI
        /// GameLoadRequest.SelectedSlot: 1-based (1, 2, 3)
        /// SaveManager.LoadGame: 1-based (1, 2, 3)
        /// </summary>
        private void OnLoadSlotSelected(int slot)
        {
            Debug.Log($"[SaveLoadController] OnLoadSlotSelected called with slot: {slot}");
            
            if (SaveManager.Instance == null)
            {
                Debug.LogError("[SaveLoadController] SaveManager.Instance is null");
                return;
            }

            // Use slot directly (both UI and systems are now 1-based)
            Debug.Log($"[SaveLoadController] OnLoadSlotSelected - UI slot: {slot} (1-based)");

            // CRITICAL: Update GameLoadRequest.SelectedSlot BEFORE loading to ensure proper slot context
            GameLoadRequest.SetSelectedSlot(slot); // Both are 1-based now
            Debug.Log($"[SaveLoadController] Updated GameLoadRequest.SelectedSlot to {GameLoadRequest.SelectedSlot} for slot {slot}");

            Debug.Log($"[SaveLoadController] Attempting to load game from slot {slot} (SaveManager now uses 1-based)");
            bool success = SaveManager.Instance.LoadGame(slot);
            Debug.Log($"[SaveLoadController] SaveManager.LoadGame returned: {success}");
            if (success)
            {
                Debug.Log($"[SaveLoadController] Successfully loaded game from slot {slot}");
                
                // Check current scene name to determine if we need to switch scenes
                string currentScene = SceneManager.GetActiveScene().name;
                bool needsSceneSwitch = (currentScene == mainMenuSceneName);
                Debug.Log($"[SaveLoadController] Current scene: {currentScene}, mainMenuSceneName: {mainMenuSceneName}, needsSceneSwitch: {needsSceneSwitch}");
                
                if (needsSceneSwitch)
                {
                    Debug.Log("[SaveLoadController] Loading from main menu, switching to gameplay scene");
                    
                    // Stop main menu music before transitioning
                    StopMainMenuMusic();
                    
                    Debug.Log($"[SaveLoadController] Calling LoadGameplayScene()");
                    LoadGameplayScene();
                }
                else
                {
                    Debug.Log("[SaveLoadController] Already in gameplay, performing mid-game load refresh");
                    // Already in gameplay, force comprehensive UI refresh
                    StartCoroutine(PerformMidGameLoadRefresh());
                    
                    if (saveSlotPanel != null)
                        saveSlotPanel.ClosePanel();
                }
            }
            else
            {
                Debug.LogError($"[SaveLoadController] Failed to load game from slot {slot}");
            }
        }

        private void OnSaveSlotSelected(int slot)
        {
            if (SaveManager.Instance == null) return;

            // Use slot directly (both UI and SaveManager are now 1-based)
            Debug.Log($"[SaveLoadController] OnSaveSlotSelected - UI slot: {slot} (1-based)");
            
            // CRITICAL: Disable auto-save during manual save to prevent conflicts
            SaveOnInventoryChange.SetManualSaveInProgress(true);
            
            bool success = SaveManager.Instance.SaveGame(slot);
            
            // CRITICAL: Re-enable auto-save after manual save completes
            SaveOnInventoryChange.SetManualSaveInProgress(false);
            
            if (success)
            {
                Debug.Log($"[SaveLoadController] Saved game to slot {slot}");
                
                // CRITICAL: Update GameLoadRequest.SelectedSlot to the slot we just saved to
                // This ensures that from now on, this slot is the active slot for this session
                GameLoadRequest.SetSelectedSlot(slot);
                Debug.Log($"[SaveLoadController] Updated GameLoadRequest.SelectedSlot to {slot} after successful save");
                
                saveSlotPanel.ClosePanel();
            }
            else
            {
                Debug.LogError($"[SaveLoadController] Failed to save game to slot {slot}");
            }
        }

        private void OnLoadPanelClosed()
        {
            // Handle load panel closed
        }

        private void OnSavePanelClosed()
        {
            // Handle save panel closed
        }

        /// <summary>
        /// Load game on start (called when GameLoadRequest.LoadSaveOnStart == true)
        /// GameLoadRequest.SelectedSlot: 1-based (1, 2, 3)
        /// SaveManager.LoadGame: 1-based (1, 2, 3)
        /// </summary>
        private void LoadGameOnStart()
        {
            int slot = GameLoadRequest.SelectedSlot;
            Debug.Log($"[SaveLoadController] LoadGameOnStart - GameLoadRequest.SelectedSlot: {GameLoadRequest.SelectedSlot}");
            
            // CRITICAL: Validate slot number (must be 1, 2, or 3)
            if (slot < 1 || slot > 3)
            {
                Debug.LogError($"[SaveLoadController] CRITICAL: Invalid slot {slot} in LoadGameOnStart! Must be between 1 and 3.");
                return;
            }
            
            // Load the slot data (1, 2, or 3)
            if (SaveManager.Instance != null && SaveManager.Instance.SaveExists(slot))
            {
                Debug.Log($"[SaveLoadController] Save exists for slot {slot}, attempting to load...");
                bool success = SaveManager.Instance.LoadGame(slot);
                if (success)
                {
                    Debug.Log($"[SaveLoadController] Successfully loaded game from slot {slot} on start");
                }
                else
                {
                    Debug.LogError($"[SaveLoadController] Failed to load game from slot {slot} on start");
                }
            }
            else
            {
                Debug.LogWarning($"[SaveLoadController] Save does not exist for slot {slot}");
            }
        }

        private void LoadGameplayScene()
        {
            Debug.Log($"[SaveLoadController] LoadGameplayScene called - gameplaySceneName: {gameplaySceneName}, GameLoadRequest.SelectedSlot: {GameLoadRequest.SelectedSlot}");
            
            if (!string.IsNullOrEmpty(gameplaySceneName))
            {
                Debug.Log($"[SaveLoadController] Calling LoadingTransition.LoadSceneWithLoading with slot {GameLoadRequest.SelectedSlot} and scene {gameplaySceneName}");
                // Use loading transition for smooth scene change
                LoadingTransition.LoadSceneWithLoading(GameLoadRequest.SelectedSlot, gameplaySceneName);
            }
            else
            {
                Debug.LogError("[SaveLoadController] gameplaySceneName is null or empty!");
            }
        }

        private System.Collections.IEnumerator EnsureBridgesAfterSceneLoad()
        {
            // Wait for scene to fully load
            yield return new WaitForSeconds(0.1f);
            
            // Ensure bridges exist
            if (BridgeManager.Instance != null)
            {
                Debug.Log("[SaveLoadController] Ensuring bridge components exist after scene load...");
                BridgeManager.Instance.EnsureBridgesExist();
            }
        }

        /// <summary>
        /// Stop main menu music before transitioning to gameplay
        /// </summary>
        private void StopMainMenuMusic()
        {
            // Stop and destroy MainMenuAudioManager completely
            if (MainMenuAudioManager.Instance != null)
            {
                MainMenuAudioManager.Instance.StopAndDestroy();
                Debug.Log("[SaveLoadController] Stopped and destroyed main menu audio manager");
            }
            
            // Also stop any SoundManager music as a safety measure
            if (SoundManager.Instance != null)
            {
                SoundManager.Instance.StopBackgroundMusic();
                SoundManager.Instance.StopIslandMusic();
                SoundManager.Instance.StopTimeBasedMusic();
                Debug.Log("[SaveLoadController] Stopped all SoundManager music");
            }
        }

        void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            // After switching from main menu to gameplay following a load, run a one-shot refresh
            if (scene.name == gameplaySceneName)
            {
                StartCoroutine(AfterGameplaySceneLoadedRefresh());
            }
        }

        System.Collections.IEnumerator AfterGameplaySceneLoadedRefresh()
        {
            // Let scene objects initialize
            yield return null;
            yield return null;
            yield return null; // Extra frame for UI systems to fully initialize

            // Ensure time is unpaused
            Time.timeScale = 1f;
            AudioListener.pause = false;

            // Close any panels and unpause via gameplay UI helper
            var gameplayButtons = Object.FindObjectOfType<GameplayUIButtons>();
            if (gameplayButtons != null)
            {
                try { gameplayButtons.ForceCloseAllPanels(); } catch { }
            }

            // Ensure GameManager restores controls and HUD
            var gm = GameManager.Instance;
            if (gm != null)
            {
                try { gm.ForceUnpauseGame(); } catch { }
                if (gm.gameplayUI) gm.gameplayUI.SetActive(true);
                if (gm.surveyButton) gm.surveyButton.SetActive(false);
                if (gm.dockButton) gm.dockButton.SetActive(false);
                
                // Force refresh hearts UI
                try { gm.UpdateHeartsUI(); } catch { }
            }
            
            // CRITICAL: Re-enable gameplay music controllers for MainScene
            ReEnableGameplayMusicControllers();

            // Nudge inventory bridges to rebuild overlays in the new scene
            var boatBridges = Object.FindObjectsOfType<BoatInventoryBridge>();
            foreach (var bridge in boatBridges)
            {
                if (bridge != null && bridge.enabled && bridge.gameObject.activeInHierarchy)
                    bridge.RebuildFromGlobal();
            }

            // Force refresh all UI systems
            var globalInventory = GlobalInventoryManager.I;
            if (globalInventory != null)
            {
                globalInventory.onChanged?.Invoke();
            }

            // Ensure EventSystem is working for button clicks
            var eventSystem = Object.FindObjectOfType<UnityEngine.EventSystems.EventSystem>();
            if (eventSystem != null && !eventSystem.enabled)
            {
                eventSystem.enabled = true;
            }

            // Force enable all critical UI buttons to ensure they're interactive
            ForceEnableAllCriticalButtons();

            // Ensure GameManager UI references are properly reassigned
            var gameMgr = GameManager.Instance;
            if (gameMgr != null)
            {
                gameMgr.ReassignUIReferences();
            }

            // One final frame for UI to settle
            yield return null;
        }

        /// <summary>
        /// Set the selected save slot (for GameLoadRequest compatibility)
        /// </summary>
        public void SetSelectedSlot(int slot)
        {
            GameLoadRequest.SelectedSlot = Mathf.Clamp(slot, 1, 3);
        }

        /// <summary>
        /// CRITICAL: Force clear all inventory managers directly to ensure complete cleanup
        /// </summary>
        private void ClearAllInventoryManagersDirectly()
        {
            Debug.Log("[SaveLoadController] Force clearing all inventory managers directly...");
            
            try
            {
                // Clear boat inventory (InventoryManager)
                var boatManager = InventoryManager.I;
                if (boatManager != null)
                {
                    Debug.Log("[SaveLoadController] Force clearing boat inventory manager");
                    // Use reflection to clear the internal collections
                    var itemsField = typeof(InventoryManager).GetField("items", 
                        System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    var byGridIdField = typeof(InventoryManager).GetField("byGridId",
                        System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    
                    if (itemsField != null)
                    {
                        var items = itemsField.GetValue(boatManager) as System.Collections.IList;
                        if (items != null) 
                        {
                            items.Clear();
                            Debug.Log("[SaveLoadController] Cleared boat inventory items list");
                        }
                    }
                    
                    if (byGridIdField != null)
                    {
                        var byGridId = byGridIdField.GetValue(boatManager) as System.Collections.IDictionary;
                        if (byGridId != null)
                        {
                            byGridId.Clear();
                            Debug.Log("[SaveLoadController] Cleared boat inventory byGridId dictionary");
                        }
                    }
                    
                    // Trigger change event
                    try
                    {
                        var onChangedField = typeof(InventoryManager).GetField("onChanged",
                            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                        if (onChangedField != null)
                        {
                            var onChanged = onChangedField.GetValue(boatManager) as System.Action;
                            onChanged?.Invoke();
                        }
                    }
                    catch (System.Exception ex)
                    {
                        Debug.LogWarning($"[SaveLoadController] Could not trigger boat inventory change event: {ex.Message}");
                    }
                }
                
                // Clear rig engines
                var engineManager = EngineInventoryManager.I;
                if (engineManager != null)
                {
                    Debug.Log("[SaveLoadController] Force clearing rig engine manager");
                    var itemsField = typeof(EngineInventoryManager).GetField("items", 
                        System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    var byGridIdField = typeof(EngineInventoryManager).GetField("byGridId",
                        System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    
                    if (itemsField != null)
                    {
                        var items = itemsField.GetValue(engineManager) as System.Collections.IList;
                        if (items != null) 
                        {
                            items.Clear();
                            Debug.Log("[SaveLoadController] Cleared rig engine items list");
                        }
                    }
                    
                    if (byGridIdField != null)
                    {
                        var byGridId = byGridIdField.GetValue(engineManager) as System.Collections.IDictionary;
                        if (byGridId != null)
                        {
                            byGridId.Clear();
                            Debug.Log("[SaveLoadController] Cleared rig engine byGridId dictionary");
                        }
                    }
                    
                    // Trigger change event
                    try
                    {
                        var onChangedField = typeof(EngineInventoryManager).GetField("onChanged",
                            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                        if (onChangedField != null)
                        {
                            var onChanged = onChangedField.GetValue(engineManager) as System.Action;
                            onChanged?.Invoke();
                        }
                    }
                    catch (System.Exception ex)
                    {
                        Debug.LogWarning($"[SaveLoadController] Could not trigger engine inventory change event: {ex.Message}");
                    }
                }
                
                // Clear rig gear
                var gearManager = RigGearInventoryManager.I;
                if (gearManager != null)
                {
                    Debug.Log("[SaveLoadController] Force clearing rig gear manager");
                    var itemsField = typeof(RigGearInventoryManager).GetField("items", 
                        System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    var byGridIdField = typeof(RigGearInventoryManager).GetField("byGridId",
                        System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    
                    if (itemsField != null)
                    {
                        var items = itemsField.GetValue(gearManager) as System.Collections.IList;
                        if (items != null) 
                        {
                            items.Clear();
                            Debug.Log("[SaveLoadController] Cleared rig gear items list");
                        }
                    }
                    
                    if (byGridIdField != null)
                    {
                        var byGridId = byGridIdField.GetValue(gearManager) as System.Collections.IDictionary;
                        if (byGridId != null)
                        {
                            byGridId.Clear();
                            Debug.Log("[SaveLoadController] Cleared rig gear byGridId dictionary");
                        }
                    }
                    
                    // Trigger change event
                    try
                    {
                        var onChangedField = typeof(RigGearInventoryManager).GetField("onChanged",
                            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                        if (onChangedField != null)
                        {
                            var onChanged = onChangedField.GetValue(gearManager) as System.Action;
                            onChanged?.Invoke();
                        }
                    }
                    catch (System.Exception ex)
                    {
                        Debug.LogWarning($"[SaveLoadController] Could not trigger gear inventory change event: {ex.Message}");
                    }
                }
                
                // Clear GlobalInventoryManager if it exists
                var globalInventoryManager = GlobalInventoryManager.I;
                if (globalInventoryManager != null)
                {
                    Debug.Log("[SaveLoadController] Force clearing global inventory manager");
                    // GlobalInventoryManager should delegate to the individual managers
                    // The individual managers are already cleared above
                }
                
                Debug.Log("[SaveLoadController] Successfully force cleared all inventory managers");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[SaveLoadController] Error force clearing inventory managers: {e.Message}");
            }
        }

        /// <summary>
        /// Start new game
        /// </summary>
        public void StartNewGame()
        {
            GameLoadRequest.LoadSaveOnStart = false;
            
            // Stop main menu music before transitioning
            StopMainMenuMusic();
            
            LoadGameplayScene();
        }

        /// <summary>
        /// Load the last used slot. If none in this session, fall back to the slot
        /// selected from main menu (GameLoadRequest.SelectedSlot).
        /// Wire your "Load Last Save" button to this method.
        /// </summary>
        public void LoadLastUsedSlot()
        {
            var sm = SaveManager.Instance;
            if (sm == null) return;

            int slot = sm.LastUsedSlot;
            if (slot < 1)
            {
                int fallback = Mathf.Clamp(GameLoadRequest.SelectedSlot, 1, sm.maxSaveSlots);
                slot = fallback;
            }

            if (!sm.SaveExists(slot)) return;

            // Mirror normal load behavior with the same refresh logic
            string currentScene = SceneManager.GetActiveScene().name;
            bool needsSceneSwitch = (currentScene == mainMenuSceneName);
            
            bool success = sm.LoadGame(slot);
            if (!success) return;

            if (needsSceneSwitch)
            {
                // Stop main menu music before transitioning
                StopMainMenuMusic();
                
                LoadGameplayScene();
            }
            else
            {
                StartCoroutine(PerformMidGameLoadRefresh());
            }
        }

        /// <summary>
        /// Perform comprehensive refresh after mid-game load
        /// </summary>
        private System.Collections.IEnumerator PerformMidGameLoadRefresh()
        {
            Debug.Log("[SaveLoadController] Starting mid-game load refresh...");
            
            // Wait a frame for all save data to be fully applied
            yield return null;
            
            // Force time scale to normal (in case it got stuck)
            Time.timeScale = 1f;
            
            // Close any potentially open panels that might interfere
            var gameManager = GameManager.Instance;
            if (gameManager != null)
            {
                try 
                { 
                    if (gameManager.fishingUIPanel) gameManager.fishingUIPanel.SetActive(false);
                    if (gameManager.trashUIPanel) gameManager.trashUIPanel.SetActive(false);
                    if (gameManager.oilUIPanel) gameManager.oilUIPanel.SetActive(false);
                    if (gameManager.surveyButton) gameManager.surveyButton.SetActive(false);
                    if (gameManager.dockButton) gameManager.dockButton.SetActive(false);
                    
                    gameManager.ExitFishingView();
                    gameManager.ExitTrashView();
                    gameManager.ExitOilView();
                    gameManager.ExitStoryMode();
                } 
                catch (System.Exception e) 
                { 
                    Debug.LogWarning($"[SaveLoadController] Error closing panels: {e.Message}"); 
                }
            }
            
            // Force close all gameplay panels
            var gameplayButtons = FindObjectOfType<GameplayUIButtons>();
            if (gameplayButtons != null)
            {
                try
                {
                    gameplayButtons.ForceCloseAllPanels();
                    Debug.Log("[SaveLoadController] Forced close all gameplay panels");
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning($"[SaveLoadController] Error closing gameplay panels: {e.Message}");
                }
            }
            
            // Wait another frame
            yield return null;
            
            // CRITICAL: Ensure bridge components exist after scene load
            if (BridgeManager.Instance != null)
            {
                Debug.Log("[SaveLoadController] Ensuring bridge components exist after load...");
                BridgeManager.Instance.EnsureBridgesExist();
            }
            
            // Force trigger all inventory refresh events
            var globalInventory = GlobalInventoryManager.I;
            if (globalInventory != null)
            {
                Debug.Log("[SaveLoadController] Triggering global inventory refresh");
                globalInventory.onChanged?.Invoke();
            }
            
            // Force rebuild all inventory bridges immediately
            var boatBridges = FindObjectsOfType<BoatInventoryBridge>();
            foreach (var bridge in boatBridges)
            {
                if (bridge != null && bridge.enabled && bridge.gameObject.activeInHierarchy)
                {
                    Debug.Log("[SaveLoadController] Force rebuilding BoatInventoryBridge");
                    bridge.RebuildFromGlobal();
                }
            }
            
            var rigBridges = FindObjectsOfType<RigInventoryBridge>();
            foreach (var bridge in rigBridges)
            {
                if (bridge != null && bridge.enabled && bridge.gameObject.activeInHierarchy)
                {
                    Debug.Log("[SaveLoadController] Force rebuilding RigInventoryBridge");
                    bridge.RebuildFromGlobal();
                }
            }
            
            // Trigger individual manager events as backup
            var inventoryManager = InventoryManager.I;
            if (inventoryManager != null)
            {
                inventoryManager.onChanged?.Invoke();
            }
            
            // CRITICAL: Force refresh CodexPanelController to prevent slot contamination
            var codexPanel = FindObjectOfType<CodexPanelController>();
            if (codexPanel != null)
            {
                Debug.Log($"[SaveLoadController] Force reinitializing CodexPanelController to prevent slot contamination. Current GameLoadRequest.SelectedSlot: {GameLoadRequest.SelectedSlot}");
                codexPanel.ForceReinitialize();
            }
            
            // CRITICAL: Force refresh QuestActivePanelUI to prevent slot contamination
            var questActivePanel = QuestActivePanelUI.Instance;
            if (questActivePanel != null)
            {
                Debug.Log($"[SaveLoadController] Force refreshing QuestActivePanelUI to prevent slot contamination");
                questActivePanel.RefreshFromCurrentSlot();
            }
            
            // CRITICAL: Force refresh quest-specific UI panels to prevent slot contamination
            var kylaQuestPanel = FindObjectOfType<KylaQuestPanel>();
            if (kylaQuestPanel != null)
            {
                Debug.Log("[SaveLoadController] Force refreshing KylaQuestPanel to prevent slot contamination");
                kylaQuestPanel.RefreshAll();
            }
            
            // CRITICAL: Force refresh any other quest listeners/panels
            var questListeners = FindObjectsOfType<ApoDaluyongQuestListener>();
            foreach (var listener in questListeners)
            {
                if (listener != null)
                {
                    Debug.Log("[SaveLoadController] Force refreshing ApoDaluyongQuestListener to prevent slot contamination");
                    // Quest listeners typically refresh automatically, but we can trigger them if needed
                }
            }
            
            // Wait one final frame for all UI to update
            yield return null;
            
            // Force enable all critical UI buttons to ensure they're interactive
            ForceEnableAllCriticalButtons();
            
            // Ensure GameManager UI references are properly reassigned
            var gameMgr = GameManager.Instance;
            if (gameMgr != null)
            {
                gameMgr.ReassignUIReferences();
            }
            
            // CRITICAL: Refresh all bridge components to show current data
            if (BridgeManager.Instance != null)
            {
                Debug.Log("[SaveLoadController] Refreshing all bridge components with current data...");
                BridgeManager.Instance.RefreshAllBridges();
            }
            
            Debug.Log("[SaveLoadController] Mid-game load refresh completed!");
        }

        /// <summary>
        /// Clean up gameplay state before transitioning to main menu to prevent corruption
        /// </summary>
        public void CleanupGameplayStateBeforeMainMenu()
        {
            try
            {
                Debug.Log("[SaveLoadController] Cleaning up gameplay state before main menu transition...");
                
                // Just close panels, don't mess with GameManager references or time
                var gameplayButtons = FindObjectOfType<GameplayUIButtons>();
                if (gameplayButtons != null)
                {
                    gameplayButtons.ForceCloseAllPanels();
                }
                
                Debug.Log("[SaveLoadController] Gameplay state cleanup completed");
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[SaveLoadController] Error during gameplay cleanup: {e.Message}");
            }
        }

        /// <summary>
        /// Force enable all critical UI buttons to ensure they're interactive after load
        /// </summary>
        private void ForceEnableAllCriticalButtons()
        {
            try
            {
                // Ensure GameManager buttons are properly set up
                var gm = GameManager.Instance;
                if (gm != null)
                {
                    // Force survey button to be properly configured
                    if (gm.surveyButton != null)
                    {
                        var surveyButton = gm.surveyButton.GetComponent<UnityEngine.UI.Button>();
                        if (surveyButton != null)
                        {
                            surveyButton.interactable = true;
                            surveyButton.enabled = true;
                        }
                    }

                    // Force dock button to be properly configured
                    if (gm.dockButton != null)
                    {
                        var dockButton = gm.dockButton.GetComponent<UnityEngine.UI.Button>();
                        if (dockButton != null)
                        {
                            dockButton.interactable = true;
                            dockButton.enabled = true;
                        }
                    }

                    // Ensure gameplay UI is active and interactive
                    if (gm.gameplayUI != null)
                    {
                        gm.gameplayUI.SetActive(true);
                        
                        // Force enable all buttons in gameplay UI
                        var buttons = gm.gameplayUI.GetComponentsInChildren<UnityEngine.UI.Button>(true);
                        foreach (var button in buttons)
                        {
                            if (button != null)
                            {
                                button.interactable = true;
                                button.enabled = true;
                            }
                        }
                    }
                }

                // Force enable all buttons in the scene
                var allButtons = Object.FindObjectsOfType<UnityEngine.UI.Button>(true);
                foreach (var button in allButtons)
                {
                    if (button != null && button.gameObject.activeInHierarchy)
                    {
                        button.interactable = true;
                        button.enabled = true;
                    }
                }

                Debug.Log("[SaveLoadController] Force enabled all critical UI buttons");
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[SaveLoadController] Error force enabling buttons: {e.Message}");
            }
        }

        /// <summary>
        /// Force refresh save slots (for debugging)
        /// </summary>
        [ContextMenu("Force Refresh Save Slots")]
        public void ForceRefreshSaveSlots()
        {
            if (saveSlotPanel != null)
            {
                saveSlotPanel.RefreshSlots();
                Debug.Log("[SaveLoadController] Force refreshed save slots");
            }
            else
            {
                Debug.LogWarning("[SaveLoadController] SaveSlotPanel is null, cannot refresh");
            }
        }

        /// <summary>
        /// Force refresh all inventory UI (can be called externally if needed)
        /// </summary>
        [ContextMenu("Force Refresh Inventory UI")]
        public void ForceRefreshInventoryUI()
        {
            Debug.Log("[SaveLoadController] Force refreshing inventory UI...");
            StartCoroutine(PerformMidGameLoadRefresh());
        }

        /// <summary>
        /// Test save to slot 0 (for debugging)
        /// </summary>
        [ContextMenu("Test Save to Slot 1")]
        public void TestSaveToSlot1()
        {
            if (SaveManager.Instance != null)
            {
                bool success = SaveManager.Instance.SaveGame(1);
                Debug.Log($"[SaveLoadController] Test save to slot 1: {success}");
                
                if (success)
                {
                    // Refresh the save slots to show the new save
                    ForceRefreshSaveSlots();
                }
            }
            else
            {
                Debug.LogError("[SaveLoadController] SaveManager.Instance is null!");
            }
        }

        /// <summary>
        /// CRITICAL: Re-enable gameplay music controllers when entering MainScene
        /// This ensures music controllers work properly after scene transitions
        /// </summary>
        private void ReEnableGameplayMusicControllers()
        {
            Debug.Log("[SaveLoadController] Re-enabling gameplay music controllers for MainScene...");
            
            try
            {
                // Re-enable SoundManager sound controllers
                if (SoundManager.Instance != null)
                {
                    SoundManager.Instance.EnableSoundControllers();
                    Debug.Log("[SaveLoadController] Re-enabled SoundManager sound controllers");
                }
                
                // Re-enable IslandMusicController
                var islandController = FindFirstObjectByType<IslandMusicController>();
                if (islandController != null)
                {
                    islandController.enabled = true;
                    Debug.Log("[SaveLoadController] Re-enabled IslandMusicController");
                }
                
                // Re-enable TimeBasedMusicController
                var timeBasedController = FindFirstObjectByType<TimeBasedMusicController>();
                if (timeBasedController != null)
                {
                    timeBasedController.enabled = true;
                    Debug.Log("[SaveLoadController] Re-enabled TimeBasedMusicController");
                }
                
                Debug.Log("[SaveLoadController] Successfully re-enabled all gameplay music controllers");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[SaveLoadController] Error re-enabling gameplay music controllers: {e.Message}");
            }
        }
    }
}

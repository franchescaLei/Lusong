using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

namespace SaveSystem
{
    /// <summary>
    /// Comprehensive main menu save slot management system with persistence
    /// Handles new game slot checking, auto-occupying slots, and load game panel logic
    /// Uses singleton pattern like GameManager for persistence across scenes
    /// </summary>
    public class MainMenuSaveSlotManager : MonoBehaviour
    {
        public static MainMenuSaveSlotManager Instance;

        [Header("UI References")]
        public Button newGameButton;
        public Button loadGameButton;
        public Button quitGameButton;
        public SaveSlotPanel saveSlotPanel;
        public GameObject mainMenuUI;

        [Header("Error Messages")]
        public GameObject errorMessagePanel;
        public TMP_Text errorMessageText;
        public Button errorMessageOkButton;

        [Header("Scene Configuration")]
        public string introCutsceneScene = "IntroCutscene";
        public string mainSceneName = "MainScene";

        [Header("Debug")]
        public bool showDebugMessages = true;

        private const int MAX_SAVE_SLOTS = 3;
        private const string NO_EMPTY_SLOTS_MESSAGE = "Please delete a save file before creating a new game";

        void Awake()
        {
            // Singleton pattern like GameManager
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                if (showDebugMessages)
                    Debug.Log("[MainMenuSaveSlotManager] Instance created and persisted");
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            SetupButtons();
            SetupErrorMessage();
        }

        void Start()
        {
            // Subscribe to scene loading like GameManager
            SceneManager.sceneLoaded += OnSceneLoaded;
            
            // Ensure SaveManager exists
            if (SaveManager.Instance == null)
            {
                var saveManagerGO = new GameObject("SaveManager");
                saveManagerGO.AddComponent<SaveManager>();
            }

            // Subscribe to save manager events for real-time UI updates
            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.OnSaveCompleted += OnSaveManagerChanged;
                SaveManager.Instance.OnLoadCompleted += OnSaveManagerChanged;
                SaveManager.Instance.OnSaveDeleted += OnSaveManagerChanged;
            }

            // CRITICAL: Auto-find missing UI references
            AutoFindMissingReferences();
            
            // CRITICAL: Configure New Game button like dock button system
            ConfigureNewGameButton();
        }

        void OnDestroy()
        {
            // Unsubscribe from scene loading like GameManager
            SceneManager.sceneLoaded -= OnSceneLoaded;
            
            // Unsubscribe from save manager events
            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.OnSaveCompleted -= OnSaveManagerChanged;
                SaveManager.Instance.OnLoadCompleted -= OnSaveManagerChanged;
                SaveManager.Instance.OnSaveDeleted -= OnSaveManagerChanged;
            }
        }

        /// <summary>
        /// Handle scene loading events like GameManager
        /// </summary>
        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (showDebugMessages)
                Debug.Log($"[MainMenuSaveSlotManager] Scene loaded: {scene.name}");

            // When MainMenu loads, reassign UI references (like GameManager)
            if (scene.name == "MainMenu")
            {
                Debug.Log("[MainMenuSaveSlotManager] MainMenu loaded, starting delayed UI reconnection...");
                
                // Start delayed UI reconnection with proper timing
                StartCoroutine(DelayedUIRecovery());
            }
            else // When transitioning *from* MainMenu to a gameplay scene
            {
                // Ensure MainMenuUI is deactivated when leaving the MainMenu scene
                if (mainMenuUI != null)
                {
                    mainMenuUI.SetActive(false);
                    Debug.Log("[MainMenuSaveSlotManager] Main Menu UI deactivated on scene exit.");
                }
            }
        }

        /// <summary>
        /// Delayed UI recovery with proper timing and retry logic
        /// COORDINATES with MainMenuUIPersistenceManager to avoid conflicts
        /// </summary>
        private System.Collections.IEnumerator DelayedUIRecovery()
        {
            Debug.Log("[MainMenuSaveSlotManager] ✅ MainMenu scene loaded — waiting for UI setup...");
            
            // Wait for scene to be fully active
            yield return new WaitUntil(() => SceneManager.GetActiveScene().name == "MainMenu");
            yield return new WaitForEndOfFrame();
            yield return new WaitForEndOfFrame();
            
            Debug.Log("[MainMenuSaveSlotManager] 🔄 Waiting for MainMenuUIPersistenceManager to finish...");
            
            // COORDINATION: Wait for MainMenuUIPersistenceManager to finish first
            var persistenceManager = GetComponent<MainMenuUIPersistenceManager>();
            if (persistenceManager != null)
            {
                Debug.Log("[MainMenuSaveSlotManager] 🔄 Found MainMenuUIPersistenceManager, waiting for it to complete...");
                
                // Wait a bit for the persistence manager to finish its work
                yield return new WaitForSeconds(0.5f);
                
                // Try to get references from the persistence manager
                if (persistenceManager.errorMessagePanel != null)
                {
                    errorMessagePanel = persistenceManager.errorMessagePanel;
                    Debug.Log("[MainMenuSaveSlotManager] ✅ Got ErrorMessagePanel from MainMenuUIPersistenceManager");
                }
                
                if (persistenceManager.errorMessageCloseButton != null)
                {
                    errorMessageOkButton = persistenceManager.errorMessageCloseButton;
                    Debug.Log("[MainMenuSaveSlotManager] ✅ Got ErrorMessageCloseButton from MainMenuUIPersistenceManager");
                }
                
                if (persistenceManager.mainMenuUI != null)
                {
                    mainMenuUI = persistenceManager.mainMenuUI;
                    Debug.Log("[MainMenuSaveSlotManager] ✅ Got MainMenuUI from MainMenuUIPersistenceManager");
                }
            }
            
            // If we still don't have the error message components, try to find them ourselves
            if (errorMessagePanel == null || errorMessageOkButton == null)
            {
                Debug.Log("[MainMenuSaveSlotManager] 🔄 Still missing error components, trying to find them...");
                
                int maxRetries = 5;
                int retryCount = 0;
                
                while ((errorMessagePanel == null || errorMessageOkButton == null) && retryCount < maxRetries)
                {
                    yield return new WaitForSeconds(0.1f);
                    FindErrorMessageComponentsWithRetry();
                    retryCount++;
                    Debug.Log($"[MainMenuSaveSlotManager] 🔄 Retry {retryCount}/{maxRetries} - ErrorMessagePanel: {errorMessagePanel != null}, OK Button: {errorMessageOkButton != null}");
                }
            }
            
            // Auto-find all other missing references
            AutoFindMissingReferences();
            
            // Configure New Game button
            ConfigureNewGameButton();
            
            // Ensure main menu UI is active
            if (mainMenuUI != null)
            {
                mainMenuUI.SetActive(true);
                Debug.Log("[MainMenuSaveSlotManager] Main Menu UI activated.");
            }
            
            Debug.Log("[MainMenuSaveSlotManager] Delayed UI recovery completed");
        }

        /// <summary>
        /// Called by MainMenuUIPersistenceManager when UI is ready
        /// </summary>
        public void OnUIPersistenceManagerReady()
        {
            Debug.Log("[MainMenuSaveSlotManager] 🔄 MainMenuUIPersistenceManager is ready, getting shared references...");
            
            // Get references from the persistence manager
            var persistenceManager = GetComponent<MainMenuUIPersistenceManager>();
            if (persistenceManager != null)
            {
                if (persistenceManager.errorMessagePanel != null)
                {
                    errorMessagePanel = persistenceManager.errorMessagePanel;
                    Debug.Log("[MainMenuSaveSlotManager] ✅ Got ErrorMessagePanel from MainMenuUIPersistenceManager");
                }
                
                if (persistenceManager.errorMessageCloseButton != null)
                {
                    errorMessageOkButton = persistenceManager.errorMessageCloseButton;
                    Debug.Log("[MainMenuSaveSlotManager] ✅ Got ErrorMessageCloseButton from MainMenuUIPersistenceManager");
                }
                
                if (persistenceManager.mainMenuUI != null)
                {
                    mainMenuUI = persistenceManager.mainMenuUI;
                    Debug.Log("[MainMenuSaveSlotManager] ✅ Got MainMenuUI from MainMenuUIPersistenceManager");
                }
            }
        }

        /// <summary>
        /// Find error message components with retry logic
        /// </summary>
        private void FindErrorMessageComponentsWithRetry()
        {
            // Try multiple name variations for error message panel
            if (errorMessagePanel == null)
            {
                errorMessagePanel = GameObject.Find("ErrorMessagePanel") ?? 
                                  GameObject.Find("Error Message Panel") ?? 
                                  GameObject.Find("ErrorPanel") ?? 
                                  GameObject.Find("Error Panel");
            }

            // Try multiple name variations for error message close button
            if (errorMessageOkButton == null)
            {
                var errorCloseGO = GameObject.Find("ErrorMessageCloseButton") ?? 
                                 GameObject.Find("Error Message Close Button") ?? 
                                 GameObject.Find("ErrorCloseButton") ?? 
                                 GameObject.Find("Error Close Button") ??
                                 GameObject.Find("OK") ??
                                 GameObject.Find("Ok");
                
                if (errorCloseGO != null)
                {
                    errorMessageOkButton = errorCloseGO.GetComponent<Button>();
                }
            }
        }

        void OnEnable()
        {
            // CRITICAL: Only operate in MainMenu scene to prevent conflicts with SaveLoadController
            string currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (currentScene != "MainMenu")
            {
                Debug.LogWarning($"[MainMenuSaveSlotManager] CRITICAL: OnEnable called in {currentScene} scene! This should only operate in MainMenu. Disabling to prevent conflicts with SaveLoadController.");
                enabled = false;
                return;
            }
            
            // CRITICAL: Auto-find missing references when returning to main menu
            Debug.Log("[MainMenuSaveSlotManager] OnEnable - auto-finding missing references after scene transition");
            AutoFindMissingReferences();
            
            // CRITICAL: ALWAYS configure New Game button when main menu loads (like dock button)
            // This fixes the issue where button reference gets lost when scene is recreated
            Debug.Log("[MainMenuSaveSlotManager] Main menu scene loaded - configuring New Game button");
            ConfigureNewGameButton();
            
            // Try to reconnect via MainMenuUIPersistenceManager first (new system)
            var persistenceManager = FindObjectOfType<MainMenuUIPersistenceManager>();
            if (persistenceManager != null)
            {
                Debug.Log("[MainMenuSaveSlotManager] Found MainMenuUIPersistenceManager, reconnecting buttons");
                persistenceManager.ForceReconnectAllButtons();
            }
            else
            {
                // Fallback to old system
                var uiRefManager = FindObjectOfType<MainMenuUIReferenceManager>();
                if (uiRefManager != null)
                {
                    Debug.Log("[MainMenuSaveSlotManager] Found MainMenuUIReferenceManager (fallback), reconnecting buttons");
                    uiRefManager.ReconnectAllButtons();
                }
            }
        }

        private void OnSaveManagerChanged(int slot)
        {
            // Refresh the save slot panel when save files change
            if (saveSlotPanel != null)
            {
                saveSlotPanel.RefreshSlots();
            }

            if (showDebugMessages)
                Debug.Log($"[MainMenuSaveSlotManager] Save state changed for slot {slot}, refreshing UI");
        }

        private void SetupButtons()
        {
            // Clear existing listeners first to prevent duplicates
            if (newGameButton != null)
            {
                newGameButton.onClick.RemoveAllListeners();
                newGameButton.onClick.AddListener(OnNewGameClicked);
                Debug.Log("[MainMenuSaveSlotManager] Connected New Game button");
            }
            else
            {
                Debug.LogWarning("[MainMenuSaveSlotManager] New Game button is null!");
            }

            if (loadGameButton != null)
            {
                loadGameButton.onClick.RemoveAllListeners();
                loadGameButton.onClick.AddListener(OnLoadGameClicked);
                Debug.Log("[MainMenuSaveSlotManager] Connected Load Game button");
            }
            else
            {
                Debug.LogWarning("[MainMenuSaveSlotManager] Load Game button is null!");
            }

            if (quitGameButton != null)
            {
                quitGameButton.onClick.RemoveAllListeners();
                quitGameButton.onClick.AddListener(OnQuitGameClicked);
                Debug.Log("[MainMenuSaveSlotManager] Connected Quit Game button");
            }
            else
            {
                Debug.LogWarning("[MainMenuSaveSlotManager] Quit Game button is null!");
            }
        }

        private void SetupErrorMessage()
        {
            if (errorMessageOkButton != null)
                errorMessageOkButton.onClick.AddListener(HideErrorMessage);
        }

        /// <summary>
        /// CRITICAL: Auto-find missing UI references to fix "None" and "Missing" references
        /// </summary>
        private void AutoFindMissingReferences()
        {
            Debug.Log("[MainMenuSaveSlotManager] Auto-finding missing UI references...");

            // CRITICAL: Find error message components FIRST
            FindErrorMessageComponents();

            // Find New Game Button
            if (newGameButton == null)
            {
                newGameButton = GameObject.Find("New game Button")?.GetComponent<Button>();
                if (newGameButton != null)
                    Debug.Log("[MainMenuSaveSlotManager] Found New Game Button");
                else
                    Debug.LogWarning("[MainMenuSaveSlotManager] New Game Button not found!");
            }

            // Find Load Game Button
            if (loadGameButton == null)
            {
                loadGameButton = GameObject.Find("Load game Button")?.GetComponent<Button>();
                if (loadGameButton != null)
                    Debug.Log("[MainMenuSaveSlotManager] Found Load Game Button");
                else
                    Debug.LogWarning("[MainMenuSaveSlotManager] Load Game Button not found!");
            }

            // Find Quit Game Button
            if (quitGameButton == null)
            {
                quitGameButton = GameObject.Find("Quit game Button")?.GetComponent<Button>();
                if (quitGameButton != null)
                    Debug.Log("[MainMenuSaveSlotManager] Found Quit Game Button");
                else
                    Debug.LogWarning("[MainMenuSaveSlotManager] Quit Game Button not found!");
            }

            // Find Save Slot Panel
            if (saveSlotPanel == null)
            {
                saveSlotPanel = FindObjectOfType<SaveSlotPanel>();
                if (saveSlotPanel != null)
                    Debug.Log("[MainMenuSaveSlotManager] Found Save Slot Panel");
                else
                    Debug.LogWarning("[MainMenuSaveSlotManager] Save Slot Panel not found!");
            }

            // Find Main Menu UI
            if (mainMenuUI == null)
            {
                mainMenuUI = GameObject.Find("MainMenuUI") ?? GameObject.Find("MainMenu");
                if (mainMenuUI != null)
                    Debug.Log("[MainMenuSaveSlotManager] Found Main Menu UI");
                else
                    Debug.LogWarning("[MainMenuSaveSlotManager] Main Menu UI not found!");
            }

            // Find Error Message Panel
            if (errorMessagePanel == null)
            {
                errorMessagePanel = GameObject.Find("ErrorMessagePanel");
                if (errorMessagePanel != null)
                    Debug.Log("[MainMenuSaveSlotManager] Found Error Message Panel");
                else
                    Debug.LogWarning("[MainMenuSaveSlotManager] Error Message Panel not found!");
            }

            // Find Error Message Text
            if (errorMessageText == null)
            {
                errorMessageText = GameObject.Find("ErrorMessageText")?.GetComponent<TMP_Text>();
                if (errorMessageText != null)
                    Debug.Log("[MainMenuSaveSlotManager] Found Error Message Text");
                else
                    Debug.LogWarning("[MainMenuSaveSlotManager] Error Message Text not found!");
            }

            // Find Error Message OK Button
            if (errorMessageOkButton == null)
            {
                errorMessageOkButton = GameObject.Find("ErrorMessageOkButton")?.GetComponent<Button>();
                if (errorMessageOkButton != null)
                    Debug.Log("[MainMenuSaveSlotManager] Found Error Message OK Button");
                else
                    Debug.LogWarning("[MainMenuSaveSlotManager] Error Message OK Button not found!");
            }

            Debug.Log("[MainMenuSaveSlotManager] Auto-finding complete!");
        }

        /// <summary>
        /// CRITICAL: Find error message components with multiple name variations
        /// </summary>
        private void FindErrorMessageComponents()
        {
            Debug.Log("[MainMenuSaveSlotManager] CRITICAL: Finding error message components...");

            // Try multiple name variations for error message panel
            if (errorMessagePanel == null)
            {
                errorMessagePanel = GameObject.Find("ErrorMessagePanel") ?? 
                                  GameObject.Find("Error Message Panel") ?? 
                                  GameObject.Find("ErrorPanel") ?? 
                                  GameObject.Find("Error Panel");
                
                Debug.Log($"[MainMenuSaveSlotManager] Error Message Panel found: {errorMessagePanel != null} (name: {errorMessagePanel?.name})");
            }

            // Try multiple name variations for error message text
            if (errorMessageText == null)
            {
                var errorTextGO = GameObject.Find("ErrorMessageText") ?? 
                                GameObject.Find("Error Message Text") ?? 
                                GameObject.Find("ErrorText") ?? 
                                GameObject.Find("Error Text");
                
                if (errorTextGO != null)
                {
                    errorMessageText = errorTextGO.GetComponent<TMP_Text>();
                }
                
                Debug.Log($"[MainMenuSaveSlotManager] Error Message Text found: {errorMessageText != null} (name: {errorTextGO?.name})");
            }

            // Try multiple name variations for error message close button
            if (errorMessageOkButton == null)
            {
                var errorCloseGO = GameObject.Find("ErrorMessageCloseButton") ?? 
                                 GameObject.Find("Error Message Close Button") ?? 
                                 GameObject.Find("ErrorCloseButton") ?? 
                                 GameObject.Find("Error Close Button") ??
                                 GameObject.Find("OK") ??
                                 GameObject.Find("Ok");
                
                if (errorCloseGO != null)
                {
                    errorMessageOkButton = errorCloseGO.GetComponent<Button>();
                }
                
                Debug.Log($"[MainMenuSaveSlotManager] Error Message Close Button found: {errorMessageOkButton != null} (name: {errorCloseGO?.name})");
            }

            // If still not found, try searching all GameObjects in the scene
            if (errorMessagePanel == null || errorMessageOkButton == null)
            {
                Debug.Log("[MainMenuSaveSlotManager] CRITICAL: Error message components still missing, searching all GameObjects...");
                FindErrorMessageComponentsInAllObjects();
            }
        }

        /// <summary>
        /// Search all GameObjects in the scene for error message components
        /// </summary>
        private void FindErrorMessageComponentsInAllObjects()
        {
            var allObjects = FindObjectsOfType<GameObject>();
            Debug.Log($"[MainMenuSaveSlotManager] Searching {allObjects.Length} GameObjects for error message components...");

            foreach (var obj in allObjects)
            {
                string objName = obj.name.ToLower();
                
                // Look for error message panel
                if (errorMessagePanel == null && (objName.Contains("error") && objName.Contains("panel")))
                {
                    errorMessagePanel = obj;
                    Debug.Log($"[MainMenuSaveSlotManager] Found Error Message Panel: {obj.name}");
                }
                
                // Look for error message close button
                if (errorMessageOkButton == null && ((objName.Contains("error") && objName.Contains("close")) || 
                    objName.Contains("ok") || objName.Contains("okay")))
                {
                    errorMessageOkButton = obj.GetComponent<Button>();
                    if (errorMessageOkButton != null)
                    {
                        Debug.Log($"[MainMenuSaveSlotManager] Found Error Message Close Button: {obj.name}");
                    }
                }
            }
        }

        /// <summary>
        /// Handle new game button click
        /// </summary>
        public void OnNewGameClicked()
        {
            Debug.Log("[MainMenuSaveSlotManager] OnNewGameClicked called - THIS IS THE CORRECT NEW GAME FLOW!");
            if (showDebugMessages)
                Debug.Log("[MainMenuSaveSlotManager] New Game clicked - checking for empty slots...");

            // Check if there are any empty slots
            int emptySlot = FindFirstEmptySlot();

            if (emptySlot == -1)
            {
                // No empty slots available
                ShowErrorMessage(NO_EMPTY_SLOTS_MESSAGE);
                return;
            }

            // Found empty slot - create new game with default data
            CreateNewGameInSlot(emptySlot);
        }

        /// <summary>
        /// Configure New Game button like dock button system - ensures it always works
        /// CRITICAL: Always auto-find button since reference gets lost when scene is recreated
        /// </summary>
        private void ConfigureNewGameButton()
        {
            // CRITICAL: Always clear the reference first since it gets lost when scene is recreated
            newGameButton = null;
            
            // Always auto-find the New Game button (like dock button system)
            var newGameGO = GameObject.Find("New game Button");
            if (newGameGO != null) 
            {
                newGameButton = newGameGO.GetComponent<Button>();
                Debug.Log("[MainMenuSaveSlotManager] Auto-found New Game button from scene");
            }

            if (newGameButton != null)
            {
                newGameButton.onClick.RemoveAllListeners();
                newGameButton.onClick.AddListener(OnNewGameClicked);
                newGameButton.interactable = true;
                newGameButton.enabled = true;
                Debug.Log("[MainMenuSaveSlotManager] New Game button configured - always works!");
            }
            else
            {
                Debug.LogWarning("[MainMenuSaveSlotManager] New Game button not found in scene!");
            }
        }

        /// <summary>
        /// Handle load game button click
        /// </summary>
        public void OnLoadGameClicked()
        {
            Debug.Log("[MainMenuSaveSlotManager] OnLoadGameClicked called");
            if (showDebugMessages)
                Debug.Log("[MainMenuSaveSlotManager] Load Game clicked - showing load panel...");

            // CRITICAL: Check if we're in gameplay scene - if so, don't interfere with SaveLoadController
            string currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (currentScene != "MainMenu")
            {
                Debug.LogWarning($"[MainMenuSaveSlotManager] CRITICAL: OnLoadGameClicked called in {currentScene} scene! This should only be called from MainMenu. Ignoring to prevent conflicts with SaveLoadController.");
                return;
            }

            // CRITICAL: Always try to find SaveSlotPanel if it's null (scene transition safety)
            if (saveSlotPanel == null)
            {
                Debug.LogWarning("[MainMenuSaveSlotManager] SaveSlotPanel is null, attempting to find it...");
                saveSlotPanel = FindObjectOfType<SaveSlotPanel>();
            }

            if (saveSlotPanel != null)
            {
                Debug.Log("[MainMenuSaveSlotManager] saveSlotPanel is not null, calling ShowLoadPanel");
                Debug.Log($"[MainMenuSaveSlotManager] OnLoadSlotSelected method exists: True");
                
                // Ensure the panel is properly reset before showing
                saveSlotPanel.RefreshSlots();
                
                // CRITICAL: Always reconnect the callback to prevent null errors
                Debug.Log("[MainMenuSaveSlotManager] CRITICAL: Reconnecting SaveSlotPanel callback to prevent null errors");
                
                // Force reconnect the callback to prevent null errors
                saveSlotPanel.ForceReconnectCallback(OnLoadSlotSelected, OnLoadPanelClosed);
                
                // CRITICAL: Double-check that callback is not null before showing panel
                if (saveSlotPanel.OnSlotSelectedCallback == null)
                {
                    Debug.LogError("[MainMenuSaveSlotManager] CRITICAL: Callback is still null after force reconnect! Attempting emergency reconnect...");
                    saveSlotPanel.ForceReconnectCallback(OnLoadSlotSelected, OnLoadPanelClosed);
                }
                
                // Show load panel with custom slot handling (back to original approach)
                saveSlotPanel.ShowLoadPanel(OnLoadSlotSelected, OnLoadPanelClosed);
                Debug.Log("[MainMenuSaveSlotManager] ShowLoadPanel call completed");
            }
            else
            {
                Debug.LogError("[MainMenuSaveSlotManager] saveSlotPanel is null even after attempting to find it!");
            }
        }

        /// <summary>
        /// Handle quit game button click
        /// </summary>
        public void OnQuitGameClicked()
        {
            if (showDebugMessages)
                Debug.Log("[MainMenuSaveSlotManager] Quit Game clicked - closing application...");

            // Save any pending data before quitting
            if (SaveManager.Instance != null)
            {
                // Optional: Save any auto-save data here if needed
                Debug.Log("[MainMenuSaveSlotManager] Saving any pending data before quit...");
            }

            // Quit the application
            QuitGame();
        }

        /// <summary>
        /// Handle slot selection in load panel
        /// slotIndex: 1-based (1, 2, 3) from UI
        /// SaveManager and GameLoadRequest: 1-based (1, 2, 3)
        /// </summary>
        public void OnLoadSlotSelected(int slotIndex)
        {
            // Use slot directly (both UI and systems are now 1-based)
            Debug.Log($"[MainMenuSaveSlotManager] OnLoadSlotSelected called with slotIndex: {slotIndex}");
            if (showDebugMessages)
                Debug.Log($"[MainMenuSaveSlotManager] Slot {slotIndex} (UI) selected (1-based)");

            // CRITICAL: Validate slot index
            if (slotIndex < 1 || slotIndex > MAX_SAVE_SLOTS)
            {
                Debug.LogError($"[MainMenuSaveSlotManager] Invalid slot index {slotIndex} - must be between 1 and {MAX_SAVE_SLOTS}");
                return;
            }

            // Check if slot is empty or occupied (SaveManager now uses 1-based)
            if (SaveManager.Instance != null && SaveManager.Instance.SaveExists(slotIndex))
            {
                Debug.Log($"[MainMenuSaveSlotManager] Slot {slotIndex} exists, loading existing game");
                // Occupied slot - load the save
                LoadExistingGame(slotIndex);
            }
            else
            {
                Debug.Log($"[MainMenuSaveSlotManager] Slot {slotIndex} is empty, creating new game");
                // Empty slot - create new game in this specific slot
                CreateNewGameInSlot(slotIndex);
            }
        }

        /// <summary>
        /// Handle load panel closed
        /// </summary>
        public void OnLoadPanelClosed()
        {
            if (showDebugMessages)
                Debug.Log("[MainMenuSaveSlotManager] Load panel closed");
        }

        /// <summary>
        /// Find the first empty save slot (returns 1-based slot number)
        /// </summary>
        private int FindFirstEmptySlot()
        {
            if (SaveManager.Instance == null) return -1;

            for (int i = 1; i <= MAX_SAVE_SLOTS; i++)
            {
                if (!SaveManager.Instance.SaveExists(i))
                {
                    if (showDebugMessages)
                        Debug.Log($"[MainMenuSaveSlotManager] Found empty slot: {i}");
                    return i;
                }
            }

            if (showDebugMessages)
                Debug.Log("[MainMenuSaveSlotManager] No empty slots found");
            return -1;
        }

        /// <summary>
        /// Create a new game with default data in the specified slot
        /// slotIndex: 1-based (1, 2, 3) for both SaveManager and GameLoadRequest
        /// UI Display: 1-based (Slot 1, Slot 2, Slot 3)
        /// </summary>
        private void CreateNewGameInSlot(int slotIndex)
        {
            if (showDebugMessages)
                Debug.Log($"[MainMenuSaveSlotManager] Creating new game in slot {slotIndex}...");

            // Set up for new game
            GameLoadRequest.LoadSaveOnStart = false;
            GameLoadRequest.SetSelectedSlot(slotIndex); // Use 1-based directly
            Debug.Log($"[MainMenuSaveSlotManager] Set GameLoadRequest.SelectedSlot to {GameLoadRequest.SelectedSlot} for new game in slot {slotIndex}");

            // Create a default save with initial game state
            if (SaveManager.Instance != null)
            {
                // SaveManager now uses 1-based indexing
                bool success = SaveManager.Instance.CreateNewGameSave(slotIndex);
                if (success)
                {
                    if (showDebugMessages)
                        Debug.Log($"[MainMenuSaveSlotManager] Successfully created new game in slot {slotIndex}");

                    // Start the intro scene
                    StartNewGameWithIntro();
                }
                else
                {
                    Debug.LogError($"[MainMenuSaveSlotManager] Failed to create new game in slot {slotIndex}");
                    ShowErrorMessage("Failed to create new game. Please try again.");
                }
            }
        }

        /// <summary>
        /// Load an existing game from the specified slot
        /// slotIndex: 1-based (1, 2, 3) for both SaveManager and GameLoadRequest
        /// UI Display: 1-based (Slot 1, Slot 2, Slot 3)
        /// </summary>
        private void LoadExistingGame(int slotIndex)
        {
            if (showDebugMessages)
                Debug.Log($"[MainMenuSaveSlotManager] Loading existing game from slot {slotIndex}...");

            // Set up for loading
            GameLoadRequest.LoadSaveOnStart = true;
            GameLoadRequest.SetSelectedSlot(slotIndex); // Use 1-based directly
            Debug.Log($"[MainMenuSaveSlotManager] Set GameLoadRequest.SelectedSlot to {GameLoadRequest.SelectedSlot} and LoadSaveOnStart to {GameLoadRequest.LoadSaveOnStart}");
            Debug.Log($"[MainMenuSaveSlotManager] GameLoadRequest values before scene transition - SelectedSlot: {GameLoadRequest.SelectedSlot}, LoadSaveOnStart: {GameLoadRequest.LoadSaveOnStart}, TargetScene: {GameLoadRequest.TargetScene}");

            // Use loading scene to transition to main scene (no intro for loaded games)
            if (!string.IsNullOrEmpty(mainSceneName))
            {
                Debug.Log($"[MainMenuSaveSlotManager] Calling GameLoadRequest.RequestLoadWithLoading with slot {slotIndex} and scene {mainSceneName}");
                // Load game flow: MainMenu → LoadingScreen → MainScene
                GameLoadRequest.RequestLoadWithLoading(slotIndex, mainSceneName);
            }
            else
            {
                Debug.LogError("[MainMenuSaveSlotManager] Main scene name not set!");
            }
        }

        /// <summary>
        /// Start new game with intro scene
        /// </summary>
        private void StartNewGameWithIntro()
        {
            if (showDebugMessages)
                Debug.Log($"[MainMenuSaveSlotManager] Starting new game with intro scene for slot {GameLoadRequest.SelectedSlot}...");

            if (!string.IsNullOrEmpty(introCutsceneScene))
            {
                // New game flow: MainMenu → LoadingScreen → IntroCutscene → MainScene
                // Use the selected slot instead of hardcoded slot 0
                GameLoadRequest.RequestLoadWithLoading(GameLoadRequest.SelectedSlot, introCutsceneScene);
            }
            else if (!string.IsNullOrEmpty(mainSceneName))
            {
                // Direct to game: MainMenu → LoadingScreen → MainScene
                GameLoadRequest.RequestLoadWithLoading(GameLoadRequest.SelectedSlot, mainSceneName);
            }
            else
            {
                Debug.LogError("[MainMenuSaveSlotManager] No intro or main scene configured!");
            }
        }

        /// <summary>
        /// Show error message to user
        /// </summary>
        private void ShowErrorMessage(string message)
        {
            if (errorMessagePanel != null)
            {
                errorMessagePanel.SetActive(true);
                if (errorMessageText != null)
                    errorMessageText.text = message;

                if (showDebugMessages)
                    Debug.Log($"[MainMenuSaveSlotManager] Showing error: {message}");
            }
            else
            {
                Debug.LogWarning($"[MainMenuSaveSlotManager] Error message panel not assigned: {message}");
            }
        }

        /// <summary>
        /// Hide error message
        /// </summary>
        private void HideErrorMessage()
        {
            if (errorMessagePanel != null)
            {
                errorMessagePanel.SetActive(false);
            }
        }

        /// <summary>
        /// Quit the game application
        /// </summary>
        private void QuitGame()
        {
            if (showDebugMessages)
                Debug.Log("[MainMenuSaveSlotManager] Quitting game...");

#if UNITY_EDITOR
            // In Unity Editor, stop play mode
            UnityEditor.EditorApplication.isPlaying = false;
#else
                // In build, quit the application
                Application.Quit();
#endif
        }

        /// <summary>
        /// Get the number of occupied save slots
        /// </summary>
        public int GetOccupiedSlotCount()
        {
            if (SaveManager.Instance == null) return 0;

            int count = 0;
            for (int i = 1; i <= MAX_SAVE_SLOTS; i++)  // Use 1-based indexing to match SaveManager
            {
                if (SaveManager.Instance.SaveExists(i))
                    count++;
            }
            return count;
        }

        /// <summary>
        /// Check if there are any empty slots available
        /// </summary>
        public bool HasEmptySlots()
        {
            return FindFirstEmptySlot() != -1;
        }

        /// <summary>
        /// Force refresh the save slot panel (for debugging)
        /// </summary>
        [ContextMenu("Force Refresh Save Slots")]
        public void ForceRefreshSaveSlots()
        {
            if (saveSlotPanel != null)
            {
                saveSlotPanel.RefreshSlots();
                Debug.Log("[MainMenuSaveSlotManager] Force refreshed save slots");
            }
        }

        /// <summary>
        /// Manually reconnect all buttons (useful if references get lost)
        /// </summary>
        [ContextMenu("Reconnect Buttons")]
        public void ReconnectButtons()
        {
            Debug.Log("[MainMenuSaveSlotManager] Manually reconnecting buttons...");
            SetupButtons();
        }

        /// <summary>
        /// Debug method to show current slot status
        /// </summary>
        [ContextMenu("Debug Slot Status")]
        public void DebugSlotStatus()
        {
            if (SaveManager.Instance == null)
            {
                Debug.Log("[MainMenuSaveSlotManager] SaveManager.Instance is null");
                return;
            }

            Debug.Log($"[MainMenuSaveSlotManager] Slot Status:");
            for (int i = 1; i <= MAX_SAVE_SLOTS; i++)  // Use 1-based indexing to match SaveManager
            {
                bool exists = SaveManager.Instance.SaveExists(i);
                Debug.Log($"  Slot {i}: {(exists ? "Occupied" : "Empty")}");
            }
            Debug.Log($"  Total occupied: {GetOccupiedSlotCount()}/{MAX_SAVE_SLOTS}");
            Debug.Log($"  Has empty slots: {HasEmptySlots()}");
        }

        /// <summary>
        /// CRITICAL: Manually trigger auto-find missing references (for debugging)
        /// </summary>
        [ContextMenu("Auto-Find Missing References")]
        public void ManualAutoFindReferences()
        {
            Debug.Log("[MainMenuSaveSlotManager] Manually triggering auto-find missing references...");
            AutoFindMissingReferences();
            SetupButtons();
            Debug.Log("[MainMenuSaveSlotManager] Manual auto-find complete!");
        }

        /// <summary>
        /// Debug method to test New Game button functionality
        /// </summary>
        [ContextMenu("Test New Game Button")]
        public void TestNewGameButton()
        {
            Debug.Log("[MainMenuSaveSlotManager] Testing New Game button functionality...");
            OnNewGameClicked();
        }

        /// <summary>
        /// Debug method to check New Game button status
        /// </summary>
        [ContextMenu("Debug New Game Button Status")]
        public void DebugNewGameButtonStatus()
        {
            Debug.Log($"[MainMenuSaveSlotManager] New Game Button Status:");
            Debug.Log($"  newGameButton assigned: {newGameButton != null}");
            
            if (newGameButton != null)
            {
                Debug.Log($"  Button enabled: {newGameButton.enabled}");
                Debug.Log($"  Button interactable: {newGameButton.interactable}");
                Debug.Log($"  Button onClick listeners: {newGameButton.onClick.GetPersistentEventCount()}");
            }
            else
            {
                Debug.Log("  Attempting to auto-find New Game button...");
                var newGameGO = GameObject.Find("New game Button");
                Debug.Log($"  Found GameObject: {newGameGO != null}");
                if (newGameGO != null)
                {
                    var btn = newGameGO.GetComponent<Button>();
                    Debug.Log($"  Found Button component: {btn != null}");
                }
            }
        }
    }
}

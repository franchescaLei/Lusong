using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;
using System.Collections;


namespace SaveSystem
{
    /// <summary>
    /// Main Menu UI Persistence Manager - Replicates GameManager's UI reference and persistence logic
    /// Handles UI references, persistence, and scene reload behavior for Main Menu scene isolation
    /// </summary>
    public class MainMenuUIPersistenceManager : MonoBehaviour
    {
        public static MainMenuUIPersistenceManager Instance;

        [Header("Main Menu UI References")]
        public Button newGameButton;
        public Button loadGameButton;
        public Button audioSettingsButton;
        public Button quitGameButton;

        [Header("Main Menu Panels")]
        public GameObject loadGamePanel;
        public GameObject audioSettingsPanel;
        public GameObject errorMessagePanel;
        public GameObject mainMenuUI;

        [Header("Save Slot System")]
        public SaveSlotPanel saveSlotPanel;
        public MainMenuSaveSlotManager saveSlotManager;

        [Header("Audio Settings")]
        public Slider masterVolumeSlider;
        public Slider musicVolumeSlider;
        public Slider sfxVolumeSlider;
        public Button audioSettingsCloseButton;

        [Header("Error Message")]
        public TMP_Text errorMessageText;
        public Button errorMessageCloseButton;

        [Header("Scene Configuration")]
        public string introCutsceneScene = "IntroCutscene";
        public string mainSceneName = "MainScene";

        [Header("Debug")]
        public bool showDebugMessages = true;

        // Scene isolation flag
        private bool isMainMenuScene = false;

        void Awake()
        {
            // Ensure we have a proper instance setup (like GameManager)
            if (Instance == null)
            {
                Instance = this;
                // CRITICAL: Only persist in MainMenu scene to avoid conflicts
                if (SceneManager.GetActiveScene().name == "MainMenu")
                {
                    DontDestroyOnLoad(gameObject);
                    isMainMenuScene = true;
                    Debug.Log("[MainMenuUIPersistenceManager] Instance created and persisted for MainMenu scene");
                }
                else
                {
                    Debug.LogWarning($"[MainMenuUIPersistenceManager] Created in {SceneManager.GetActiveScene().name} - will not persist to avoid conflicts");
                }
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            // Initialize all UI elements and systems (like GameManager)
            InitializeMainMenuManager();
        }

        void Start()
        {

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

            // CRITICAL: Force auto-find on Start to ensure references are found immediately
            Debug.Log("[MainMenuUIPersistenceManager] Start() - Force finding all UI references immediately...");
            StartCoroutine(DelayedStartAutoFind());
        }

        /// <summary>
        /// Delayed auto-find on Start to ensure all components are loaded
        /// </summary>
        private System.Collections.IEnumerator DelayedStartAutoFind()
        {
            // Wait a few frames to ensure all UI components are fully loaded
            yield return null;
            yield return null;
            yield return null;

            Debug.Log("[MainMenuUIPersistenceManager] Running delayed start auto-find...");

            // Use simple auto-find like UIReferenceManager
            AutoFindReferences();

            // Log results
            LogCurrentReferenceStatus();
            EnsureErrorMessageReferences();

            Debug.Log("[MainMenuUIPersistenceManager] Delayed start auto-find completed");
        }

        /// <summary>
        /// Delayed auto-find to ensure all components are loaded
        /// </summary>
        private System.Collections.IEnumerator DelayedAutoFind()
        {
            // Wait one frame to ensure all components are initialized
            yield return null;

            Debug.Log("[MainMenuUIPersistenceManager] Running delayed auto-find...");

            // Use simple auto-find like UIReferenceManager
            AutoFindReferences();

            // Force reconnect all buttons
            ForceReconnectAllButtons();

            Debug.Log("[MainMenuUIPersistenceManager] Delayed auto-find completed");
        }
        /// <summary>
        /// Delayed auto-find when returning to MainMenu scene from gameplay
        /// </summary>
        private System.Collections.IEnumerator DelayedSceneLoadAutoFind()
        {
            Debug.Log("[MainMenuUIPersistenceManager] ✅ MainMenu scene loaded — waiting for UI setup...");
            
            // Wait for scene to be fully active
            yield return new WaitUntil(() => SceneManager.GetActiveScene().name == "MainMenu");
            yield return new WaitForEndOfFrame();
            yield return new WaitForEndOfFrame();
            
            Debug.Log("[MainMenuUIPersistenceManager] 🔄 Waiting for MainMenuUI...");
            
            // Wait for MainMenuUI to be active and ready
            int maxRetries = 10;
            int retryCount = 0;
            
            while (mainMenuUI == null && retryCount < maxRetries)
            {
                yield return new WaitForSeconds(0.1f);
                mainMenuUI = GameObject.Find("MainMenuUI") ?? GameObject.Find("MainMenu");
                retryCount++;
                Debug.Log($"[MainMenuUIPersistenceManager] 🔄 Retry {retryCount}/{maxRetries} - MainMenuUI: {mainMenuUI != null}");
            }
            
            if (mainMenuUI != null)
            {
                Debug.Log("[MainMenuUIPersistenceManager] ✅ MainMenuUI found, waiting for ErrorMessagePanel...");
                
                // Wait for ErrorMessagePanel to be ready with retry logic
                retryCount = 0;
                while ((errorMessagePanel == null || errorMessageCloseButton == null) && retryCount < maxRetries)
                {
                    yield return new WaitForSeconds(0.1f);
                    
                    // CRITICAL: Find error message components with retry
                    FindErrorMessageComponentsWithRetry();
                    
                    retryCount++;
                    Debug.Log($"[MainMenuUIPersistenceManager] 🔄 Retry {retryCount}/{maxRetries} - ErrorMessagePanel: {errorMessagePanel != null}, OK Button: {errorMessageCloseButton != null}");
                }
                
                if (errorMessagePanel != null && errorMessageCloseButton != null)
                {
                    Debug.Log("[MainMenuUIPersistenceManager] ✅ ErrorMessagePanel and OK button found after wait!");
                }
                else
                {
                    Debug.LogWarning("[MainMenuUIPersistenceManager] ⚠️ ErrorMessagePanel or OK button still not found after retries!");
                }
            }
            
            // Find all other UI references
            AutoFindReferences();
            
            // Force reconnect all buttons
            ForceReconnectAllButtons();
            
            // Ensure the main menu UI is active
            if (mainMenuUI != null)
            {
                mainMenuUI.SetActive(true);
                Debug.Log("[MainMenuUIPersistenceManager] Main Menu UI activated.");
            }
            
            // COORDINATION: Notify other managers that UI is ready
            NotifyOtherManagersUIReady();
            
            // Log results
            LogCurrentReferenceStatus();
            
            Debug.Log("[MainMenuUIPersistenceManager] Delayed scene load auto-find completed");
        }

        /// <summary>
        /// Notify other managers on the same GameObject that UI is ready
        /// </summary>
        private void NotifyOtherManagersUIReady()
        {
            Debug.Log("[MainMenuUIPersistenceManager] 🔄 Notifying other managers that UI is ready...");
            
            // Notify MainMenuSaveSlotManager
            var saveSlotManager = GetComponent<MainMenuSaveSlotManager>();
            if (saveSlotManager != null)
            {
                Debug.Log("[MainMenuUIPersistenceManager] 🔄 Notifying MainMenuSaveSlotManager...");
                saveSlotManager.OnUIPersistenceManagerReady();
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
            if (errorMessageCloseButton == null)
            {
                var errorCloseGO = GameObject.Find("ErrorMessageCloseButton") ?? 
                                 GameObject.Find("Error Message Close Button") ?? 
                                 GameObject.Find("ErrorCloseButton") ?? 
                                 GameObject.Find("Error Close Button") ??
                                 GameObject.Find("OK") ??
                                 GameObject.Find("Ok");
                
                if (errorCloseGO != null)
                {
                    errorMessageCloseButton = errorCloseGO.GetComponent<Button>();
                }
            }
        }

        void InitializeMainMenuManager()
        {
            Debug.Log("[MainMenuUIPersistenceManager] Initializing MainMenuUIPersistenceManager...");

            // Initialize UI panels (like GameManager)
            if (loadGamePanel) loadGamePanel.SetActive(false);
            if (audioSettingsPanel) audioSettingsPanel.SetActive(false);
            if (errorMessagePanel) errorMessagePanel.SetActive(false);
            if (mainMenuUI) mainMenuUI.SetActive(true);

            // Configure buttons (like dock button system)
            ConfigureAllButtons();

            // Ensure time scale is normal
            Time.timeScale = 1f;

            Debug.Log("[MainMenuUIPersistenceManager] MainMenuUIPersistenceManager initialized");
        }

        /// <summary>
        /// Reassigns UI references that may have been lost during scene loading (like GameManager)
        /// PRIORITIZES ERROR MESSAGE COMPONENTS
        /// </summary>
        public void ReassignUIReferences()
        {
            Debug.Log("[MainMenuUIPersistenceManager] Reassigning UI references after scene load...");

            // CRITICAL: Find error message components FIRST
            FindErrorMessageComponents();

            // Find UI elements by name - simple approach like UIReferenceManager
            newGameButton = GameObject.Find("New game Button")?.GetComponent<Button>();
            loadGameButton = GameObject.Find("Load game Button")?.GetComponent<Button>();
            audioSettingsButton = GameObject.Find("Audio Settings Button")?.GetComponent<Button>();
            quitGameButton = GameObject.Find("Quit game Button")?.GetComponent<Button>();

            // Find panels
            loadGamePanel = GameObject.Find("LoadGamePanel");
            audioSettingsPanel = GameObject.Find("AudioSettingsPanel");
            mainMenuUI = GameObject.Find("MainMenuUI");

            // Find save slot system
            saveSlotPanel = FindObjectOfType<SaveSlotPanel>();
            saveSlotManager = FindObjectOfType<MainMenuSaveSlotManager>();

            // Find audio settings components
            masterVolumeSlider = GameObject.Find("MasterVolumeSlider")?.GetComponent<Slider>();
            musicVolumeSlider = GameObject.Find("MusicVolumeSlider")?.GetComponent<Slider>();
            sfxVolumeSlider = GameObject.Find("SFXVolumeSlider")?.GetComponent<Slider>();
            audioSettingsCloseButton = GameObject.Find("AudioSettingsCloseButton")?.GetComponent<Button>();

            // Find and reassign critical UI components that lose references on scene reload (like GameManager)
            ReassignCriticalUIComponents();

            Debug.Log($"[MainMenuUIPersistenceManager] UI references reassigned - ErrorMessagePanel: {errorMessagePanel != null}, ErrorMessageCloseButton: {errorMessageCloseButton != null}");
        }

        /// <summary>
        /// Reassigns critical UI components that lose references when scene reloads (like GameManager)
        /// </summary>
        void ReassignCriticalUIComponents()
        {
            Debug.Log("[MainMenuUIPersistenceManager] Reassigning critical UI components after scene reload...");

            // Find and reassign MainMenuSaveSlotManager
            if (saveSlotManager == null)
            {
                saveSlotManager = FindObjectOfType<MainMenuSaveSlotManager>();
                if (saveSlotManager != null)
                {
                    Debug.Log("[MainMenuUIPersistenceManager] Found and reassigned MainMenuSaveSlotManager");
                }
            }

            // Find and reassign SaveSlotPanel
            if (saveSlotPanel == null)
            {
                saveSlotPanel = FindObjectOfType<SaveSlotPanel>();
                if (saveSlotPanel != null)
                {
                    Debug.Log("[MainMenuUIPersistenceManager] Found and reassigned SaveSlotPanel");
                }
            }

            // Reassign button listeners that get lost on scene reload (like GameManager)
            ConfigureAllButtons();

            Debug.Log("[MainMenuUIPersistenceManager] Critical UI components reassignment completed");
        }

        /// <summary>
        /// Configure all buttons (like dock button system)
        /// </summary>
        void ConfigureAllButtons()
        {
            ConfigureNewGameButton();
            ConfigureLoadGameButton();
            ConfigureAudioSettingsButton();
            ConfigureQuitGameButton();
            ConfigurePanelCloseButtons();
            ConfigureAudioSettings();
        }

        /// <summary>
        /// Configure New Game button (like dock button system)
        /// </summary>
        void ConfigureNewGameButton()
        {
            if (newGameButton == null) return;

            var btn = newGameButton.GetComponent<Button>();
            if (btn == null) return;

            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(OnNewGameClicked);
            btn.interactable = true;
            btn.enabled = true;

            Debug.Log("[MainMenuUIPersistenceManager] New Game button configured");
        }

        /// <summary>
        /// Configure Load Game button
        /// </summary>
        void ConfigureLoadGameButton()
        {
            if (loadGameButton == null) return;

            var btn = loadGameButton.GetComponent<Button>();
            if (btn == null) return;

            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(OnLoadGameClicked);
            btn.interactable = true;
            btn.enabled = true;

            Debug.Log("[MainMenuUIPersistenceManager] Load Game button configured");
        }

        /// <summary>
        /// Configure Audio Settings button
        /// </summary>
        void ConfigureAudioSettingsButton()
        {
            if (audioSettingsButton == null) return;

            var btn = audioSettingsButton.GetComponent<Button>();
            if (btn == null) return;

            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(OnAudioSettingsClicked);
            btn.interactable = true;
            btn.enabled = true;

            Debug.Log("[MainMenuUIPersistenceManager] Audio Settings button configured");
        }

        /// <summary>
        /// Configure Quit Game button
        /// </summary>
        void ConfigureQuitGameButton()
        {
            if (quitGameButton == null) return;

            var btn = quitGameButton.GetComponent<Button>();
            if (btn == null) return;

            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(OnQuitGameClicked);
            btn.interactable = true;
            btn.enabled = true;

            Debug.Log("[MainMenuUIPersistenceManager] Quit Game button configured");
        }

        /// <summary>
        /// Configure panel close buttons
        /// </summary>
        void ConfigurePanelCloseButtons()
        {
            // Audio Settings Close Button
            if (audioSettingsCloseButton != null)
            {
                audioSettingsCloseButton.onClick.RemoveAllListeners();
                audioSettingsCloseButton.onClick.AddListener(() =>
                {
                    if (audioSettingsPanel != null)
                        audioSettingsPanel.SetActive(false);
                });
            }

            // Error Message Close Button
            if (errorMessageCloseButton != null)
            {
                errorMessageCloseButton.onClick.RemoveAllListeners();
                errorMessageCloseButton.onClick.AddListener(() =>
                {
                    if (errorMessagePanel != null)
                        errorMessagePanel.SetActive(false);
                });
            }

            Debug.Log("[MainMenuUIPersistenceManager] Panel close buttons configured");
        }

        /// <summary>
        /// Configure audio settings sliders
        /// </summary>
        void ConfigureAudioSettings()
        {
            // Connect volume sliders to SoundManager if it exists
            var soundManager = SoundManager.Instance;
            if (soundManager != null)
            {
                if (masterVolumeSlider != null)
                {
                    masterVolumeSlider.onValueChanged.RemoveAllListeners();
                    masterVolumeSlider.onValueChanged.AddListener(soundManager.SetMasterVolume);
                }

                if (musicVolumeSlider != null)
                {
                    musicVolumeSlider.onValueChanged.RemoveAllListeners();
                    musicVolumeSlider.onValueChanged.AddListener(soundManager.SetBackgroundMusicVolume);
                }

                if (sfxVolumeSlider != null)
                {
                    sfxVolumeSlider.onValueChanged.RemoveAllListeners();
                    sfxVolumeSlider.onValueChanged.AddListener(soundManager.SetSFXVolume);
                }

                Debug.Log("[MainMenuUIPersistenceManager] Audio settings connected to SoundManager");
            }
            else
            {
                Debug.LogWarning("[MainMenuUIPersistenceManager] SoundManager not found!");
            }
        }

        /// <summary>
        /// Transfer data from gameplay to main menu (like GameManager's TransferSoundEffectsData)
        /// </summary>
        void TransferFromGameplayToMainMenu()
        {
            Debug.Log("[MainMenuUIPersistenceManager] Transferring data from gameplay to main menu...");

            // Ensure slot context is preserved when returning to main menu
            if (GameLoadRequest.SelectedSlot <= 0)
            {
                Debug.LogWarning($"[MainMenuUIPersistenceManager] GameLoadRequest.SelectedSlot is {GameLoadRequest.SelectedSlot}, setting to fallback slot 1");
                GameLoadRequest.SetSelectedSlot(1);
            }
            else
            {
                Debug.Log($"[MainMenuUIPersistenceManager] Preserving slot context: GameLoadRequest.SelectedSlot = {GameLoadRequest.SelectedSlot}");
            }

            // Any other data transfer logic can go here
            Debug.Log("[MainMenuUIPersistenceManager] Data transfer completed");
        }

        /// <summary>
        /// CRITICAL: Preserve slot context when returning to main menu from gameplay
        /// </summary>
        private void PreserveSlotContext()
        {
            // Ensure GameLoadRequest.SelectedSlot is preserved when returning to main menu
            if (GameLoadRequest.SelectedSlot <= 0)
            {
                Debug.LogWarning($"[MainMenuUIPersistenceManager] GameLoadRequest.SelectedSlot is {GameLoadRequest.SelectedSlot}, setting to fallback slot 1");
                GameLoadRequest.SetSelectedSlot(1);
            }
            else
            {
                Debug.Log($"[MainMenuUIPersistenceManager] Preserving slot context: GameLoadRequest.SelectedSlot = {GameLoadRequest.SelectedSlot}");
            }
        }

        // Button event handlers
        public void OnNewGameClicked()
        {
            Debug.Log("[MainMenuUIPersistenceManager] New Game clicked - delegating to MainMenuSaveSlotManager");

            if (saveSlotManager != null)
            {
                saveSlotManager.OnNewGameClicked();
            }
            else
            {
                Debug.LogError("[MainMenuUIPersistenceManager] MainMenuSaveSlotManager not found!");
            }
        }

        public void OnLoadGameClicked()
        {
            Debug.Log("[MainMenuUIPersistenceManager] Load Game clicked - delegating to MainMenuSaveSlotManager");

            if (saveSlotManager != null)
            {
                saveSlotManager.OnLoadGameClicked();
            }
            else
            {
                Debug.LogError("[MainMenuUIPersistenceManager] MainMenuSaveSlotManager not found!");
            }
        }

        public void OnAudioSettingsClicked()
        {
            Debug.Log("[MainMenuUIPersistenceManager] Audio Settings clicked");

            if (audioSettingsPanel != null)
            {
                audioSettingsPanel.SetActive(true);
                if (loadGamePanel != null) loadGamePanel.SetActive(false);
                if (errorMessagePanel != null) errorMessagePanel.SetActive(false);
            }
        }

        public void OnQuitGameClicked()
        {
            Debug.Log("[MainMenuUIPersistenceManager] Quit Game clicked - delegating to MainMenuSaveSlotManager");

            if (saveSlotManager != null)
            {
                saveSlotManager.OnQuitGameClicked();
            }
            else
            {
                Debug.LogError("[MainMenuUIPersistenceManager] MainMenuSaveSlotManager not found!");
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
                Debug.Log($"[MainMenuUIPersistenceManager] Save state changed for slot {slot}, refreshing UI");
        }

        /// <summary>
        /// Public method to manually reassign UI references (like GameManager)
        /// </summary>
        [ContextMenu("Reassign UI References")]
        public void ManualReassignUIReferences()
        {
            ReassignUIReferences();
            Debug.Log("[MainMenuUIPersistenceManager] UI references manually reassigned");
        }

        /// <summary>
        /// Auto-find references by name - PRIORITIZE ERROR MESSAGE COMPONENTS
        /// </summary>
        [ContextMenu("Auto-Find References")]
        public void AutoFindReferences()
        {
            Debug.Log("[MainMenuUIPersistenceManager] Auto-finding UI references...");

            // CRITICAL: Find error message components FIRST and with multiple attempts
            FindErrorMessageComponents();

            // Find UI elements by name - same approach as UIReferenceManager
            newGameButton = GameObject.Find("New game Button")?.GetComponent<Button>();
            loadGameButton = GameObject.Find("Load game Button")?.GetComponent<Button>();
            audioSettingsButton = GameObject.Find("Audio Settings Button")?.GetComponent<Button>();
            quitGameButton = GameObject.Find("Quit game Button")?.GetComponent<Button>();

            // Find panels
            loadGamePanel = GameObject.Find("LoadGamePanel");
            audioSettingsPanel = GameObject.Find("AudioSettingsPanel");
            mainMenuUI = GameObject.Find("MainMenuUI");

            // Find save slot system
            saveSlotPanel = FindObjectOfType<SaveSlotPanel>();
            saveSlotManager = FindObjectOfType<MainMenuSaveSlotManager>();

            // Find audio settings components
            masterVolumeSlider = GameObject.Find("MasterVolumeSlider")?.GetComponent<Slider>();
            musicVolumeSlider = GameObject.Find("MusicVolumeSlider")?.GetComponent<Slider>();
            sfxVolumeSlider = GameObject.Find("SFXVolumeSlider")?.GetComponent<Slider>();
            audioSettingsCloseButton = GameObject.Find("AudioSettingsCloseButton")?.GetComponent<Button>();

            Debug.Log("[MainMenuUIPersistenceManager] Auto-find completed");
        }

        /// <summary>
        /// CRITICAL: Find error message components with multiple name variations
        /// </summary>
        private void FindErrorMessageComponents()
        {
            Debug.Log("[MainMenuUIPersistenceManager] CRITICAL: Finding error message components...");

            // Try multiple name variations for error message panel
            if (errorMessagePanel == null)
            {
                errorMessagePanel = GameObject.Find("ErrorMessagePanel") ??
                                  GameObject.Find("Error Message Panel") ??
                                  GameObject.Find("ErrorPanel") ??
                                  GameObject.Find("Error Panel");

                Debug.Log($"[MainMenuUIPersistenceManager] Error Message Panel found: {errorMessagePanel != null} (name: {errorMessagePanel?.name})");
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

                Debug.Log($"[MainMenuUIPersistenceManager] Error Message Text found: {errorMessageText != null} (name: {errorTextGO?.name})");
            }

            // Try multiple name variations for error message close button
            if (errorMessageCloseButton == null)
            {
                var errorCloseGO = GameObject.Find("ErrorMessageCloseButton") ??
                                 GameObject.Find("Error Message Close Button") ??
                                 GameObject.Find("ErrorCloseButton") ??
                                 GameObject.Find("Error Close Button") ??
                                 GameObject.Find("OK") ??
                                 GameObject.Find("Ok");

                if (errorCloseGO != null)
                {
                    errorMessageCloseButton = errorCloseGO.GetComponent<Button>();
                }

                Debug.Log($"[MainMenuUIPersistenceManager] Error Message Close Button found: {errorMessageCloseButton != null} (name: {errorCloseGO?.name})");
            }

            // If still not found, try searching all GameObjects in the scene
            if (errorMessagePanel == null || errorMessageCloseButton == null)
            {
                Debug.Log("[MainMenuUIPersistenceManager] CRITICAL: Error message components still missing, searching all GameObjects...");
                FindErrorMessageComponentsInAllObjects();
            }
        }

        /// <summary>
        /// Search all GameObjects in the scene for error message components
        /// </summary>
        private void FindErrorMessageComponentsInAllObjects()
        {
            var allObjects = FindObjectsOfType<GameObject>();
            Debug.Log($"[MainMenuUIPersistenceManager] Searching {allObjects.Length} GameObjects for error message components...");

            foreach (var obj in allObjects)
            {
                string objName = obj.name.ToLower();

                // Look for error message panel
                if (errorMessagePanel == null && (objName.Contains("error") && objName.Contains("panel")))
                {
                    errorMessagePanel = obj;
                    Debug.Log($"[MainMenuUIPersistenceManager] Found Error Message Panel: {obj.name}");
                }

                // Look for error message close button
                if (errorMessageCloseButton == null && (objName.Contains("error") && objName.Contains("close")) ||
                    objName.Contains("ok") || objName.Contains("okay"))
                {
                    errorMessageCloseButton = obj.GetComponent<Button>();
                    if (errorMessageCloseButton != null)
                    {
                        Debug.Log($"[MainMenuUIPersistenceManager] Found Error Message Close Button: {obj.name}");
                    }
                }
            }
        }

        /// <summary>
        /// CRITICAL: Find ONLY error message components - call this right now
        /// </summary>
        [ContextMenu("CRITICAL - Find Error Message Components ONLY")]
        public void FindErrorMessageComponentsOnly()
        {
            Debug.Log("[MainMenuUIPersistenceManager] CRITICAL - Finding ONLY error message components...");

            // Clear error message references first
            errorMessagePanel = null;
            errorMessageText = null;
            errorMessageCloseButton = null;

            // Find error message components with multiple attempts
            FindErrorMessageComponents();

            // Log results
            Debug.Log($"=== ERROR MESSAGE COMPONENTS STATUS ===");
            Debug.Log($"Error Message Panel: {(errorMessagePanel != null ? "FOUND" : "MISSING")} - {errorMessagePanel?.name}");
            Debug.Log($"Error Message Text: {(errorMessageText != null ? "FOUND" : "MISSING")} - {errorMessageText?.name}");
            Debug.Log($"Error Message Close Button: {(errorMessageCloseButton != null ? "FOUND" : "MISSING")} - {errorMessageCloseButton?.name}");
            Debug.Log("=====================================");

            Debug.Log("[MainMenuUIPersistenceManager] CRITICAL - Error message components search completed");
        }

        /// <summary>
        /// IMMEDIATE fix for missing references - call this right now
        /// </summary>
        [ContextMenu("IMMEDIATE FIX - Find Missing References NOW")]
        public void ImmediateFixMissingReferences()
        {
            Debug.Log("[MainMenuUIPersistenceManager] IMMEDIATE FIX - Finding all missing references right now...");

            // First, list all GameObjects in the scene to see what's available
            ListAllGameObjectsInScene();

            // Use simple auto-find like UIReferenceManager
            AutoFindReferences();

            // Log current status
            LogCurrentReferenceStatus();

            Debug.Log("[MainMenuUIPersistenceManager] IMMEDIATE FIX completed - check Inspector for results");
        }

        /// <summary>
        /// List all GameObjects in the scene to help debug naming issues
        /// </summary>
        [ContextMenu("List All GameObjects in Scene")]
        public void ListAllGameObjectsInScene()
        {
            Debug.Log("=== ALL GAMEOBJECTS IN SCENE ===");
            var allObjects = FindObjectsOfType<GameObject>();
            Debug.Log($"Total GameObjects found: {allObjects.Length}");

            foreach (var obj in allObjects)
            {
                if (obj.name.ToLower().Contains("button") ||
                    obj.name.ToLower().Contains("panel") ||
                    obj.name.ToLower().Contains("slider") ||
                    obj.name.ToLower().Contains("text") ||
                    obj.name.ToLower().Contains("menu"))
                {
                    Debug.Log($"Found UI-related GameObject: '{obj.name}' (Type: {obj.GetType().Name})");
                }
            }
            Debug.Log("=================================");
        }

        /// <summary>
        /// Log current status of all references
        /// </summary>
        private void LogCurrentReferenceStatus()
        {
            Debug.Log("=== MAIN MENU UI PERSISTENCE MANAGER STATUS ===");
            Debug.Log($"New Game Button: {(newGameButton != null ? "FOUND" : "MISSING")}");
            Debug.Log($"Load Game Button: {(loadGameButton != null ? "FOUND" : "MISSING")}");
            Debug.Log($"Audio Settings Button: {(audioSettingsButton != null ? "FOUND" : "MISSING")}");
            Debug.Log($"Quit Game Button: {(quitGameButton != null ? "FOUND" : "MISSING")}");
            Debug.Log($"Load Game Panel: {(loadGamePanel != null ? "FOUND" : "MISSING")}");
            Debug.Log($"Audio Settings Panel: {(audioSettingsPanel != null ? "FOUND" : "MISSING")}");
            Debug.Log($"Error Message Panel: {(errorMessagePanel != null ? "FOUND" : "MISSING")}");
            Debug.Log($"Main Menu UI: {(mainMenuUI != null ? "FOUND" : "MISSING")}");
            Debug.Log($"Save Slot Panel: {(saveSlotPanel != null ? "FOUND" : "MISSING")}");
            Debug.Log($"Save Slot Manager: {(saveSlotManager != null ? "FOUND" : "MISSING")}");
            Debug.Log($"Master Volume Slider: {(masterVolumeSlider != null ? "FOUND" : "MISSING")}");
            Debug.Log($"Music Volume Slider: {(musicVolumeSlider != null ? "FOUND" : "MISSING")}");
            Debug.Log($"SFX Volume Slider: {(sfxVolumeSlider != null ? "FOUND" : "MISSING")}");
            Debug.Log($"Audio Settings Close Button: {(audioSettingsCloseButton != null ? "FOUND" : "MISSING")}");
            Debug.Log($"Error Message Text: {(errorMessageText != null ? "FOUND" : "MISSING")}");
            Debug.Log($"Error Message Close Button: {(errorMessageCloseButton != null ? "FOUND" : "MISSING")}");
            Debug.Log("=============================================");
        }

        /// <summary>
        /// Find all buttons in the scene and try to match them
        /// </summary>
        private void FindAllButtonsInScene()
        {
            var allButtons = FindObjectsOfType<Button>();
            Debug.Log($"[MainMenuUIPersistenceManager] Found {allButtons.Length} buttons in scene");

            foreach (var button in allButtons)
            {
                string buttonName = button.name.ToLower();

                if (newGameButton == null && (buttonName.Contains("new") && buttonName.Contains("game")))
                {
                    newGameButton = button;
                    Debug.Log($"[MainMenuUIPersistenceManager] Found New Game Button: {button.name}");
                }
                else if (loadGameButton == null && (buttonName.Contains("load") && buttonName.Contains("game")))
                {
                    loadGameButton = button;
                    Debug.Log($"[MainMenuUIPersistenceManager] Found Load Game Button: {button.name}");
                }
                else if (audioSettingsButton == null && (buttonName.Contains("audio") && buttonName.Contains("settings")))
                {
                    audioSettingsButton = button;
                    Debug.Log($"[MainMenuUIPersistenceManager] Found Audio Settings Button: {button.name}");
                }
                else if (quitGameButton == null && (buttonName.Contains("quit") && buttonName.Contains("game")))
                {
                    quitGameButton = button;
                    Debug.Log($"[MainMenuUIPersistenceManager] Found Quit Game Button: {button.name}");
                }
                else if (audioSettingsCloseButton == null && (buttonName.Contains("audio") && buttonName.Contains("close")))
                {
                    audioSettingsCloseButton = button;
                    Debug.Log($"[MainMenuUIPersistenceManager] Found Audio Settings Close Button: {button.name}");
                }
                else if (errorMessageCloseButton == null && (buttonName.Contains("error") && buttonName.Contains("close")))
                {
                    errorMessageCloseButton = button;
                    Debug.Log($"[MainMenuUIPersistenceManager] Found Error Message Close Button: {button.name}");
                }
            }
        }

        /// <summary>
        /// Find all panels in the scene and try to match them
        /// </summary>
        private void FindAllPanelsInScene()
        {
            var allGameObjects = FindObjectsOfType<GameObject>();
            Debug.Log($"[MainMenuUIPersistenceManager] Found {allGameObjects.Length} GameObjects in scene");

            foreach (var go in allGameObjects)
            {
                string goName = go.name.ToLower();

                if (loadGamePanel == null && (goName.Contains("load") && goName.Contains("game") && goName.Contains("panel")))
                {
                    loadGamePanel = go;
                    Debug.Log($"[MainMenuUIPersistenceManager] Found Load Game Panel: {go.name}");
                }
                else if (audioSettingsPanel == null && (goName.Contains("audio") && goName.Contains("settings") && goName.Contains("panel")))
                {
                    audioSettingsPanel = go;
                    Debug.Log($"[MainMenuUIPersistenceManager] Found Audio Settings Panel: {go.name}");
                }
                else if (errorMessagePanel == null && (goName.Contains("error") && goName.Contains("message") && goName.Contains("panel")))
                {
                    errorMessagePanel = go;
                    Debug.Log($"[MainMenuUIPersistenceManager] Found Error Message Panel: {go.name}");
                }
                else if (mainMenuUI == null && (goName.Contains("main") && goName.Contains("menu") && goName.Contains("ui")))
                {
                    mainMenuUI = go;
                    Debug.Log($"[MainMenuUIPersistenceManager] Found Main Menu UI: {go.name}");
                }
            }
        }

        /// <summary>
        /// Find all sliders in the scene and try to match them
        /// </summary>
        private void FindAllSlidersInScene()
        {
            var allSliders = FindObjectsOfType<Slider>();
            Debug.Log($"[MainMenuUIPersistenceManager] Found {allSliders.Length} sliders in scene");

            foreach (var slider in allSliders)
            {
                string sliderName = slider.name.ToLower();

                if (masterVolumeSlider == null && (sliderName.Contains("master") && sliderName.Contains("volume")))
                {
                    masterVolumeSlider = slider;
                    Debug.Log($"[MainMenuUIPersistenceManager] Found Master Volume Slider: {slider.name}");
                }
                else if (musicVolumeSlider == null && (sliderName.Contains("music") && sliderName.Contains("volume")))
                {
                    musicVolumeSlider = slider;
                    Debug.Log($"[MainMenuUIPersistenceManager] Found Music Volume Slider: {slider.name}");
                }
                else if (sfxVolumeSlider == null && (sliderName.Contains("sfx") && sliderName.Contains("volume")))
                {
                    sfxVolumeSlider = slider;
                    Debug.Log($"[MainMenuUIPersistenceManager] Found SFX Volume Slider: {slider.name}");
                }
            }
        }

        /// <summary>
        /// Force reconnect all buttons (useful after scene transitions)
        /// </summary>
        [ContextMenu("Force Reconnect All Buttons")]
        public void ForceReconnectAllButtons()
        {
            Debug.Log("[MainMenuUIPersistenceManager] Force reconnecting all buttons...");
            ReassignUIReferences();
            ConfigureAllButtons();
            Debug.Log("[MainMenuUIPersistenceManager] All buttons force reconnected!");
        }

        /// <summary>
        /// Show error message
        /// </summary>
        public void ShowErrorMessage(string message)
        {
            if (errorMessagePanel != null && errorMessageText != null)
            {
                errorMessageText.text = message;
                errorMessagePanel.SetActive(true);
            }
        }

        /// <summary>
        /// Hide error message
        /// </summary>
        public void HideErrorMessage()
        {
            if (errorMessagePanel != null)
            {
                errorMessagePanel.SetActive(false);
            }
        }

        /// <summary>
        /// Final guaranteed reconnect for ErrorMessagePanel and OK button.
        /// Call this after returning to MainMenu.
        /// </summary>
        private void EnsureErrorMessageReferences()
        {
            if (errorMessagePanel == null)
                errorMessagePanel = GameObject.Find("ErrorMessagePanel");

            if (errorMessageCloseButton == null)
                errorMessageCloseButton = GameObject.Find("OK")?.GetComponent<Button>();

            if (errorMessagePanel != null && errorMessageCloseButton != null)
            {
                errorMessageCloseButton.onClick.RemoveAllListeners();
                errorMessageCloseButton.onClick.AddListener(() => errorMessagePanel.SetActive(false));
                Debug.Log("[MainMenuUIPersistenceManager] ✅ Error message references verified and listeners reconnected.");
            }
            else
            {
                Debug.LogWarning("[MainMenuUIPersistenceManager] ⚠️ ErrorMessagePanel or OK button still missing after final reconnect attempt.");
            }
        }

        /// <summary>
        /// Waits for MainMenu scene to become active and for UI objects to exist before reconnecting.
        /// </summary>
        private IEnumerator WaitForMainMenuUIReadyRobust()
        {
            // Wait until the scene is fully set active
            yield return new WaitUntil(() => SceneManager.GetActiveScene().name == "MainMenu");

            // Wait until at least one Canvas is active in the scene
            Canvas[] canvases = null;
            float timeout = 10f;
            float elapsed = 0f;

            while ((canvases == null || canvases.Length == 0) && elapsed < timeout)
            {
                canvases = FindObjectsOfType<Canvas>(true);
                yield return null;
                elapsed += Time.deltaTime;
            }

            if (canvases == null || canvases.Length == 0)
            {
                Debug.LogError("[MainMenuUIPersistenceManager] ❌ No active canvases found, cannot reconnect UI.");
                yield break;
            }

            // Wait a few frames to let Unity rebuild the layout
            yield return new WaitForSeconds(0.2f);
            Canvas.ForceUpdateCanvases();

            // Try finding ErrorMessagePanel and OK with multiple retries
            elapsed = 0f;
            while ((errorMessagePanel == null || errorMessageCloseButton == null) && elapsed < timeout)
            {
                if (errorMessagePanel == null)
                    errorMessagePanel = FindErrorPanel();
                if (errorMessageCloseButton == null)
                    errorMessageCloseButton = FindOKButton();

                yield return null;
                elapsed += Time.deltaTime;
            }

            if (errorMessagePanel != null && errorMessageCloseButton != null)
            {
                // Wire the OK button
                errorMessageCloseButton.onClick.RemoveAllListeners();
                errorMessageCloseButton.onClick.AddListener(() => errorMessagePanel.SetActive(false));

                Debug.Log("[MainMenuUIPersistenceManager] ✅ Reconnected ErrorMessagePanel and OK button after scene reload.");
            }
            else
            {
                Debug.LogError("[MainMenuUIPersistenceManager] ❌ Still missing ErrorMessagePanel or OK button after waiting.");
            }
        }
        /// <summary>
        /// Helper to find ErrorMessagePanel with multiple name variations
        /// </summary>
        private GameObject FindErrorPanel()
        {
            return GameObject.Find("ErrorMessagePanel") ??
                   GameObject.Find("Error Message Panel") ??
                   GameObject.Find("ErrorPanel") ??
                   GameObject.Find("Error Panel");
        }

        /// <summary>
        /// Helper to find OK button with multiple name variations
        /// </summary>
        private Button FindOKButton()
        {
            var go = GameObject.Find("OK") ??
                     GameObject.Find("Ok") ??
                     GameObject.Find("ErrorMessageCloseButton") ??
                     GameObject.Find("Error Message Close Button") ??
                     GameObject.Find("ErrorCloseButton") ??
                     GameObject.Find("Error Close Button");
            return go?.GetComponent<Button>();
        }
    }

    }

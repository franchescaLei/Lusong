using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace SaveSystem
{
    /// <summary>
    /// Main Menu UI Reference Manager - Automatically assigns and manages UI references for the main menu scene
    /// </summary>
    public class MainMenuUIReferenceManager : MonoBehaviour
    {
        [Header("Main Menu Buttons")]
        public Button newGameButton;
        public Button loadGameButton;
        public Button audioSettingsButton;
        public Button quitGameButton;

        [Header("Main Menu Panels")]
        public GameObject loadGamePanel;
        public GameObject audioSettingsPanel;
        public GameObject errorMessagePanel;

        [Header("Save Slot System")]
        public SaveSlotPanel saveSlotPanel;
        public MainMenuSaveSlotManager saveSlotManager;
        
        [Header("Direct References")]
        [Tooltip("Direct reference to MainMenuSaveSlotManager for reliable connection")]
        public MainMenuSaveSlotManager mainMenuSaveSlotManager;

        [Header("Audio Settings")]
        public Slider masterVolumeSlider;
        public Slider musicVolumeSlider;
        public Slider sfxVolumeSlider;
        public Button audioSettingsCloseButton;

        [Header("Error Message")]
        public TMP_Text errorMessageText;
        public Button errorMessageCloseButton;

        [Header("Auto-Assignment")]
        public bool autoFindReferences = true;
        public bool autoConnectButtons = true;
        public bool showDebugMessages = true;

        void Awake()
        {
            if (autoFindReferences)
            {
                AutoFindReferences();
            }
        }

        void Start()
        {
            if (autoConnectButtons)
            {
                ConnectAllButtons();
            }
        }

        void OnEnable()
        {
            // CRITICAL: Preserve slot context when returning to main menu
            PreserveSlotContext();
            
            // Force reconnect buttons when returning to main menu from gameplay (like dock system)
            if (autoConnectButtons)
            {
                ForceConnectAllButtons();
            }
            
            // CRITICAL: Always reconnect SaveSlotPanel callback when returning to main menu
            ReconnectSaveSlotPanelCallback();
            
            // CRITICAL: Force reconnect SaveSlotPanel immediately to prevent null errors
            StartCoroutine(DelayedReconnectSaveSlotPanel());
        }

        /// <summary>
        /// CRITICAL: Preserve slot context when returning to main menu from gameplay
        /// </summary>
        private void PreserveSlotContext()
        {
            // Ensure GameLoadRequest.SelectedSlot is preserved when returning to main menu
            if (GameLoadRequest.SelectedSlot <= 0)
            {
                Debug.LogWarning($"[MainMenuUIReferenceManager] GameLoadRequest.SelectedSlot is {GameLoadRequest.SelectedSlot}, setting to fallback slot 1");
                GameLoadRequest.SetSelectedSlot(1);
            }
            else
            {
                Debug.Log($"[MainMenuUIReferenceManager] Preserving slot context: GameLoadRequest.SelectedSlot = {GameLoadRequest.SelectedSlot}");
            }
        }

        /// <summary>
        /// CRITICAL: Delayed reconnection to ensure SaveSlotPanel callback is set
        /// </summary>
        private System.Collections.IEnumerator DelayedReconnectSaveSlotPanel()
        {
            // Wait one frame to ensure all components are initialized
            yield return null;
            
            // Force reconnect SaveSlotPanel callback
            ReconnectSaveSlotPanelCallback();
            
            if (showDebugMessages)
                Debug.Log("[MainMenuUIReferenceManager] CRITICAL: Delayed SaveSlotPanel reconnection completed");
        }

        /// <summary>
        /// Automatically find all UI references in the scene
        /// </summary>
        [ContextMenu("Auto Find References")]
        public void AutoFindReferences()
        {
            if (showDebugMessages)
                Debug.Log("[MainMenuUIReferenceManager] Auto-finding UI references...");

            // Find main menu buttons
            if (newGameButton == null)
                newGameButton = GameObject.Find("New game Button")?.GetComponent<Button>();
            
            if (loadGameButton == null)
                loadGameButton = GameObject.Find("Load game Button")?.GetComponent<Button>();
            
            if (audioSettingsButton == null)
                audioSettingsButton = GameObject.Find("Audio Settings Button")?.GetComponent<Button>();
            
            if (quitGameButton == null)
                quitGameButton = GameObject.Find("Quit game Button")?.GetComponent<Button>();

            // Find panels
            if (loadGamePanel == null)
                loadGamePanel = GameObject.Find("LoadGamePanel");
            
            if (audioSettingsPanel == null)
                audioSettingsPanel = GameObject.Find("AudioSettingsPanel");
            
            if (errorMessagePanel == null)
                errorMessagePanel = GameObject.Find("ErrorMessagePanel");

            // Find save slot system
            if (saveSlotPanel == null)
                saveSlotPanel = FindObjectOfType<SaveSlotPanel>();
            
            if (saveSlotManager == null)
                saveSlotManager = FindObjectOfType<MainMenuSaveSlotManager>();
            
            if (mainMenuSaveSlotManager == null)
                mainMenuSaveSlotManager = FindObjectOfType<MainMenuSaveSlotManager>();

            // Find audio settings components
            if (masterVolumeSlider == null)
                masterVolumeSlider = GameObject.Find("MasterVolumeSlider")?.GetComponent<Slider>();
            
            if (musicVolumeSlider == null)
                musicVolumeSlider = GameObject.Find("MusicVolumeSlider")?.GetComponent<Slider>();
            
            if (sfxVolumeSlider == null)
                sfxVolumeSlider = GameObject.Find("SFXVolumeSlider")?.GetComponent<Slider>();
            
            if (audioSettingsCloseButton == null)
                audioSettingsCloseButton = GameObject.Find("AudioSettingsCloseButton")?.GetComponent<Button>();

            // Find error message components
            if (errorMessageText == null)
                errorMessageText = GameObject.Find("ErrorMessageText")?.GetComponent<TMP_Text>();
            
            if (errorMessageCloseButton == null)
                errorMessageCloseButton = GameObject.Find("ErrorMessageCloseButton")?.GetComponent<Button>();

            if (showDebugMessages)
                Debug.Log("[MainMenuUIReferenceManager] Auto-finding complete!");
        }

        /// <summary>
        /// Connect all buttons to their respective handlers
        /// </summary>
        [ContextMenu("Connect All Buttons")]
        public void ConnectAllButtons()
        {
            if (showDebugMessages)
                Debug.Log("[MainMenuUIReferenceManager] Connecting all buttons...");

            // Auto-find references first
            AutoFindReferences();

            // Connect main menu buttons
            ConnectNewGameButton();
            ConnectLoadGameButton();
            ConnectAudioSettingsButton();
            ConnectQuitGameButton();

            // Connect panel close buttons
            ConnectPanelCloseButtons();

            // Connect audio settings
            ConnectAudioSettings();

            if (showDebugMessages)
                Debug.Log("[MainMenuUIReferenceManager] All buttons connected!");
        }

        /// <summary>
        /// Force connect all buttons without requiring OnClick assignments (like dock system)
        /// </summary>
        [ContextMenu("Force Connect All Buttons")]
        public void ForceConnectAllButtons()
        {
            if (showDebugMessages)
                Debug.Log("[MainMenuUIReferenceManager] Force connecting all buttons (no OnClick required)...");

            // Auto-find all references
            AutoFindReferences();

            // Force connect main menu buttons
            ForceConnectNewGameButton();
            ForceConnectLoadGameButton();
            ForceConnectAudioSettingsButton();
            ForceConnectQuitGameButton();

            // Connect panel close buttons
            ConnectPanelCloseButtons();

            // Connect audio settings
            ConnectAudioSettings();

            if (showDebugMessages)
                Debug.Log("[MainMenuUIReferenceManager] All buttons force connected!");
        }

        /// <summary>
        /// Connect New Game button - SIMPLE like dock button
        /// </summary>
        public void ConnectNewGameButton()
        {
            // Simple approach - MainMenuSaveSlotManager handles it directly like dock button
            // No complex fallback logic needed
            Debug.Log("[MainMenuUIReferenceManager] New Game button handled by MainMenuSaveSlotManager (dock button style)");
        }

        /// <summary>
        /// Force connect New Game button - SIMPLE like dock button
        /// </summary>
        public void ForceConnectNewGameButton()
        {
            // Simple approach - MainMenuSaveSlotManager handles it directly like dock button
            // No complex fallback logic needed
            Debug.Log("[MainMenuUIReferenceManager] New Game button handled by MainMenuSaveSlotManager (dock button style)");
        }

        /// <summary>
        /// Connect Load Game button
        /// </summary>
        public void ConnectLoadGameButton()
        {
            var manager = mainMenuSaveSlotManager ?? saveSlotManager;
            if (loadGameButton != null && manager != null)
            {
                // Clear existing listeners
                loadGameButton.onClick.RemoveAllListeners();
                
                // Add new listener
                loadGameButton.onClick.AddListener(manager.OnLoadGameClicked);
                
                if (showDebugMessages)
                    Debug.Log("[MainMenuUIReferenceManager] Load Game button connected to MainMenuSaveSlotManager");
            }
            else
            {
                Debug.LogWarning("[MainMenuUIReferenceManager] Load Game button or MainMenuSaveSlotManager not found!");
            }
        }

        /// <summary>
        /// Force connect Load Game button (no OnClick assignment required)
        /// </summary>
        public void ForceConnectLoadGameButton()
        {
            var manager = mainMenuSaveSlotManager ?? saveSlotManager;
            if (loadGameButton != null && manager != null)
            {
                // Clear existing listeners
                loadGameButton.onClick.RemoveAllListeners();
                
                // Add new listener
                loadGameButton.onClick.AddListener(manager.OnLoadGameClicked);
                
                if (showDebugMessages)
                    Debug.Log("[MainMenuUIReferenceManager] Load Game button force connected to MainMenuSaveSlotManager");
            }
            else
            {
                Debug.LogWarning("[MainMenuUIReferenceManager] Load Game button or MainMenuSaveSlotManager not found!");
            }
        }

        /// <summary>
        /// Connect Audio Settings button
        /// </summary>
        public void ConnectAudioSettingsButton()
        {
            if (audioSettingsButton != null)
            {
                // Clear existing listeners
                audioSettingsButton.onClick.RemoveAllListeners();
                
                // Add new listener to show audio settings panel
                audioSettingsButton.onClick.AddListener(() => {
                    if (audioSettingsPanel != null)
                    {
                        audioSettingsPanel.SetActive(true);
                        if (loadGamePanel != null) loadGamePanel.SetActive(false);
                        if (errorMessagePanel != null) errorMessagePanel.SetActive(false);
                    }
                });
                
                if (showDebugMessages)
                    Debug.Log("[MainMenuUIReferenceManager] Audio Settings button connected");
            }
            else
            {
                Debug.LogWarning("[MainMenuUIReferenceManager] Audio Settings button not found!");
            }
        }

        /// <summary>
        /// Force connect Audio Settings button (no OnClick assignment required)
        /// </summary>
        public void ForceConnectAudioSettingsButton()
        {
            if (audioSettingsButton != null)
            {
                // Clear existing listeners
                audioSettingsButton.onClick.RemoveAllListeners();
                
                // Add new listener to show audio settings panel
                audioSettingsButton.onClick.AddListener(() => {
                    if (audioSettingsPanel != null)
                    {
                        audioSettingsPanel.SetActive(true);
                        if (loadGamePanel != null) loadGamePanel.SetActive(false);
                        if (errorMessagePanel != null) errorMessagePanel.SetActive(false);
                    }
                });
                
                if (showDebugMessages)
                    Debug.Log("[MainMenuUIReferenceManager] Audio Settings button force connected");
            }
            else
            {
                Debug.LogWarning("[MainMenuUIReferenceManager] Audio Settings button not found!");
            }
        }

        /// <summary>
        /// Connect Quit Game button
        /// </summary>
        public void ConnectQuitGameButton()
        {
            var manager = mainMenuSaveSlotManager ?? saveSlotManager;
            if (quitGameButton != null && manager != null)
            {
                // Clear existing listeners
                quitGameButton.onClick.RemoveAllListeners();
                
                // Add new listener
                quitGameButton.onClick.AddListener(manager.OnQuitGameClicked);
                
                if (showDebugMessages)
                    Debug.Log("[MainMenuUIReferenceManager] Quit Game button connected to MainMenuSaveSlotManager");
            }
            else
            {
                Debug.LogWarning("[MainMenuUIReferenceManager] Quit Game button or MainMenuSaveSlotManager not found!");
            }
        }

        /// <summary>
        /// Force connect Quit Game button (no OnClick assignment required)
        /// </summary>
        public void ForceConnectQuitGameButton()
        {
            var manager = mainMenuSaveSlotManager ?? saveSlotManager;
            if (quitGameButton != null && manager != null)
            {
                // Clear existing listeners
                quitGameButton.onClick.RemoveAllListeners();
                
                // Add new listener
                quitGameButton.onClick.AddListener(manager.OnQuitGameClicked);
                
                if (showDebugMessages)
                    Debug.Log("[MainMenuUIReferenceManager] Quit Game button force connected to MainMenuSaveSlotManager");
            }
            else
            {
                Debug.LogWarning("[MainMenuUIReferenceManager] Quit Game button or MainMenuSaveSlotManager not found!");
            }
        }

        /// <summary>
        /// Connect panel close buttons
        /// </summary>
        public void ConnectPanelCloseButtons()
        {
            // Audio Settings Close Button
            if (audioSettingsCloseButton != null)
            {
                audioSettingsCloseButton.onClick.RemoveAllListeners();
                audioSettingsCloseButton.onClick.AddListener(() => {
                    if (audioSettingsPanel != null)
                        audioSettingsPanel.SetActive(false);
                });
            }

            // Error Message Close Button
            if (errorMessageCloseButton != null)
            {
                errorMessageCloseButton.onClick.RemoveAllListeners();
                errorMessageCloseButton.onClick.AddListener(() => {
                    if (errorMessagePanel != null)
                        errorMessagePanel.SetActive(false);
                });
            }

            if (showDebugMessages)
                Debug.Log("[MainMenuUIReferenceManager] Panel close buttons connected");
        }

        /// <summary>
        /// Connect audio settings sliders
        /// </summary>
        public void ConnectAudioSettings()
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

                if (showDebugMessages)
                    Debug.Log("[MainMenuUIReferenceManager] Audio settings connected to SoundManager");
            }
            else
            {
                Debug.LogWarning("[MainMenuUIReferenceManager] SoundManager not found!");
            }
        }

        /// <summary>
        /// Reconnect all buttons (useful after scene transitions)
        /// </summary>
        [ContextMenu("Reconnect All Buttons")]
        public void ReconnectAllButtons()
        {
            if (showDebugMessages)
                Debug.Log("[MainMenuUIReferenceManager] Reconnecting all buttons...");

            AutoFindReferences();
            ConnectAllButtons();
        }

        /// <summary>
        /// Force reconnect all buttons without requiring OnClick assignments (like dock system)
        /// </summary>
        [ContextMenu("Force Reconnect All Buttons")]
        public void ForceReconnectAllButtons()
        {
            if (showDebugMessages)
                Debug.Log("[MainMenuUIReferenceManager] Force reconnecting all buttons (no OnClick required)...");

            AutoFindReferences();
            ForceConnectAllButtons();
        }

        /// <summary>
        /// CRITICAL: Reconnect SaveSlotPanel callback to prevent null callback errors
        /// This is called every time we return to main menu from gameplay
        /// </summary>
        [ContextMenu("Reconnect SaveSlotPanel Callback")]
        public void ReconnectSaveSlotPanelCallback()
        {
            if (showDebugMessages)
                Debug.Log("[MainMenuUIReferenceManager] Reconnecting SaveSlotPanel callback...");

            // Find SaveSlotPanel if not already assigned
            if (saveSlotPanel == null)
            {
                saveSlotPanel = FindObjectOfType<SaveSlotPanel>();
            }

            // Find MainMenuSaveSlotManager if not already assigned
            var manager = mainMenuSaveSlotManager ?? saveSlotManager;
            if (manager == null)
            {
                manager = FindObjectOfType<MainMenuSaveSlotManager>();
            }

            if (saveSlotPanel != null && manager != null)
            {
                // Force reconnect the SaveSlotPanel to MainMenuSaveSlotManager
                // This ensures the callback is never null when returning from gameplay
                Debug.Log("[MainMenuUIReferenceManager] CRITICAL: Reconnecting SaveSlotPanel callback to prevent null errors");
                
                // Force reconnect the callback immediately to prevent null errors
                saveSlotPanel.ForceReconnectCallback(manager.OnLoadSlotSelected, manager.OnLoadPanelClosed);
                
                if (showDebugMessages)
                    Debug.Log("[MainMenuUIReferenceManager] SaveSlotPanel callback force reconnected - no more null errors!");
            }
            else
            {
                Debug.LogWarning("[MainMenuUIReferenceManager] SaveSlotPanel or MainMenuSaveSlotManager not found for callback reconnection!");
            }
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

    }
}

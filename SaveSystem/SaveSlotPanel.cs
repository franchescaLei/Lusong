using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace SaveSystem
{
    /// <summary>
    /// UI panel for displaying and managing save slots
    /// </summary>
    public class SaveSlotPanel : MonoBehaviour
    {
        [Header("UI References")]
        public GameObject panelRoot;
        public Transform slotContainer;
        public SaveSlotUI slotPrefab;
        public Button closeButton;
        public TMP_Text titleText;

        [Header("Configuration")]
        public string loadTitle = "Load Game";
        public string saveTitle = "Save Game";
        public bool isLoadMode = true;

        private List<SaveSlotUI> slotUIs = new List<SaveSlotUI>();
        private System.Action<int> onSlotSelected;
        private System.Action onPanelClosed;
        
        // Public accessor for callback checking
        public System.Action<int> OnSlotSelectedCallback => onSlotSelected;

        void Awake()
        {
            if (closeButton != null)
                closeButton.onClick.AddListener(ClosePanel);
        }

        void Start()
        {
            RefreshSlots();
            
            // Subscribe to save manager events for real-time updates
            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.OnSaveCompleted += OnSaveManagerChanged;
                SaveManager.Instance.OnLoadCompleted += OnSaveManagerChanged;
                SaveManager.Instance.OnSaveDeleted += OnSaveManagerChanged;
            }
        }

        void OnEnable()
        {
            // Clear any stale callbacks when panel is enabled (e.g., returning from gameplay)
            Debug.Log("[SaveSlotPanel] OnEnable - clearing stale callbacks");
            
            // CRITICAL: Only reconnect if we're in MainMenu scene AND no callback is currently set
            string currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (currentScene == "MainMenu" && onSlotSelected == null)
            {
                var manager = FindObjectOfType<MainMenuSaveSlotManager>();
                if (manager != null)
                {
                    Debug.Log("[SaveSlotPanel] CRITICAL: Auto-reconnecting LOAD callback in OnEnable (MainMenu scene)");
                    ForceReconnectCallback(manager.OnLoadSlotSelected, manager.OnLoadPanelClosed);
                }
            }
            else
            {
                Debug.Log($"[SaveSlotPanel] OnEnable - NOT reconnecting callbacks. Scene: {currentScene}, onSlotSelected: {onSlotSelected != null}");
                // Don't clear callbacks if we're not in MainMenu or if a callback is already set
                if (currentScene != "MainMenu")
                {
                    Debug.Log("[SaveSlotPanel] OnEnable - Preserving existing callbacks (not in MainMenu)");
                }
                else if (onSlotSelected != null)
                {
                    Debug.Log("[SaveSlotPanel] OnEnable - Preserving existing callbacks (callback already set)");
                }
            }
        }

        /// <summary>
        /// CRITICAL: Force reconnect callback to prevent null errors
        /// This should be called whenever returning to main menu from gameplay
        /// </summary>
        public void ForceReconnectCallback(System.Action<int> slotCallback, System.Action panelCallback)
        {
            Debug.Log("[SaveSlotPanel] CRITICAL: Force reconnecting callback to prevent null errors");
            onSlotSelected = slotCallback;
            onPanelClosed = panelCallback;
            
            if (onSlotSelected != null)
            {
                Debug.Log("[SaveSlotPanel] Callback successfully reconnected - no more null errors!");
            }
            else
            {
                Debug.LogError("[SaveSlotPanel] CRITICAL: Callback is still null after force reconnection!");
            }
        }
        
        void OnDestroy()
        {
            // Unsubscribe from save manager events
            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.OnSaveCompleted -= OnSaveManagerChanged;
                SaveManager.Instance.OnLoadCompleted -= OnSaveManagerChanged;
                SaveManager.Instance.OnSaveDeleted -= OnSaveManagerChanged;
            }
        }
        
        private void OnSaveManagerChanged(int slot)
        {
            // Refresh the UI when save files change
            RefreshSlots();
        }

        /// <summary>
        /// Show the panel in load mode
        /// </summary>
        public void ShowLoadPanel(System.Action<int> onSlotSelected, System.Action onPanelClosed = null)
        {
            Debug.Log($"[SaveSlotPanel] ShowLoadPanel called with onSlotSelected: {onSlotSelected != null} - setting isLoadMode to TRUE");
            isLoadMode = true;
            this.onSlotSelected = onSlotSelected;
            this.onPanelClosed = onPanelClosed;
            Debug.Log($"[SaveSlotPanel] Load panel setup complete - isLoadMode: {isLoadMode}, onSlotSelected: {this.onSlotSelected != null}");
            
            if (titleText != null)
                titleText.text = loadTitle;
            
            ShowPanel();
        }

        /// <summary>
        /// Show the panel in save mode
        /// </summary>
        public void ShowSavePanel(System.Action<int> onSlotSelected, System.Action onPanelClosed = null)
        {
            Debug.Log($"[SaveSlotPanel] ShowSavePanel called - setting isLoadMode to FALSE");
            Debug.Log($"[SaveSlotPanel] CRITICAL: onSlotSelected callback method: {onSlotSelected?.Method?.Name ?? "NULL"}");
            Debug.Log($"[SaveSlotPanel] CRITICAL: onSlotSelected callback target: {onSlotSelected?.Target?.GetType()?.Name ?? "NULL"}");
            
            isLoadMode = false;
            this.onSlotSelected = onSlotSelected;
            this.onPanelClosed = onPanelClosed;
            
            Debug.Log($"[SaveSlotPanel] Save panel setup complete - isLoadMode: {isLoadMode}, onSlotSelected: {onSlotSelected != null}");
            Debug.Log($"[SaveSlotPanel] CRITICAL: Stored callback method: {this.onSlotSelected?.Method?.Name ?? "NULL"}");
            Debug.Log($"[SaveSlotPanel] CRITICAL: Stored callback target: {this.onSlotSelected?.Target?.GetType()?.Name ?? "NULL"}");
            
            if (titleText != null)
                titleText.text = saveTitle;
            
            ShowPanel();
        }

        /// <summary>
        /// Show the panel
        /// </summary>
        public void ShowPanel()
        {
            if (panelRoot != null)
                panelRoot.SetActive(true);
            
            // Force refresh slots when panel is shown
            RefreshSlots();
        }

        /// <summary>
        /// Hide the panel
        /// </summary>
        public void HidePanel()
        {
            if (panelRoot != null)
                panelRoot.SetActive(false);
        }

        /// <summary>
        /// Close the panel
        /// </summary>
        public void ClosePanel()
        {
            // SFX: close save panel
            if (SoundEffectsManager.Instance != null)
                SoundEffectsManager.Instance.PlaySoundEffect("ClosePanel");
                
            HidePanel();
            onPanelClosed?.Invoke();
        }

        /// <summary>
        /// Refresh all save slots
        /// </summary>
        public void RefreshSlots()
        {
            if (SaveManager.Instance == null) 
            {
                Debug.LogWarning("[SaveSlotPanel] SaveManager.Instance is null, cannot refresh slots");
                return;
            }

            Debug.Log("[SaveSlotPanel] Refreshing save slots...");

            // Clear existing slots
            foreach (var slotUI in slotUIs)
            {
                if (slotUI != null)
                    Destroy(slotUI.gameObject);
            }
            slotUIs.Clear();

            // Get all save slots
            var slots = SaveManager.Instance.GetAllSaveSlots();
            Debug.Log($"[SaveSlotPanel] Found {slots.Count} save slots");
            
            // Create slot UIs
            foreach (var slotInfo in slots)
            {
                CreateSlotUI(slotInfo);
            }
        }

        private void CreateSlotUI(SaveSlotInfo slotInfo)
        {
            if (slotPrefab == null || slotContainer == null) return;

            Debug.Log($"[SaveSlotPanel] CreateSlotUI called for slot {slotInfo.slot} - exists: {slotInfo.exists}");
            
            // CRITICAL: Validate slot number
            if (slotInfo.slot <= 0)
            {
                Debug.LogError($"[SaveSlotPanel] CRITICAL: SaveSlotInfo.slot is {slotInfo.slot} - this should never be 0 or negative! This indicates a problem in SaveManager.GetAllSaveSlots().");
                return;
            }

            var slotUI = Instantiate(slotPrefab, slotContainer);
            slotUIs.Add(slotUI);

            // Configure slot UI
            slotUI.Setup(slotInfo, isLoadMode, OnSlotClicked);
        }

        private void OnSlotClicked(int slot)
        {
            Debug.Log($"[SaveSlotPanel] OnSlotClicked called for slot {slot} - isLoadMode: {isLoadMode}, onSlotSelected: {onSlotSelected != null}");
            Debug.Log($"[SaveSlotPanel] CRITICAL: Current callback method: {onSlotSelected?.Method?.Name ?? "NULL"}");
            Debug.Log($"[SaveSlotPanel] CRITICAL: Current callback target: {onSlotSelected?.Target?.GetType()?.Name ?? "NULL"}");
            Debug.Log($"[SaveSlotPanel] Slot {slot} clicked, invoking callback");
            Debug.Log($"[SaveSlotPanel] onSlotSelected is null: {onSlotSelected == null}");
            
            // CRITICAL: Validate slot number before invoking
            if (slot <= 0)
            {
                Debug.LogError($"[SaveSlotPanel] CRITICAL: Slot number is {slot} - this should never be 0 or negative! This indicates a UI setup problem.");
                return;
            }
            
            if (onSlotSelected != null)
            {
                Debug.Log($"[SaveSlotPanel] Calling onSlotSelected.Invoke({slot}) - this will trigger {(isLoadMode ? "LOAD" : "SAVE")} operation");
                Debug.Log($"[SaveSlotPanel] CRITICAL: About to invoke method: {onSlotSelected.Method.Name} on target: {onSlotSelected.Target.GetType().Name}");
                onSlotSelected.Invoke(slot);
                Debug.Log($"[SaveSlotPanel] onSlotSelected.Invoke({slot}) completed");
            }
            else
            {
                Debug.LogError($"[SaveSlotPanel] onSlotSelected callback is null! This means ShowLoadPanel was not called properly.");
            }
        }
    }
}

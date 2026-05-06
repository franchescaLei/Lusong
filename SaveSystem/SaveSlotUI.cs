using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace SaveSystem
{
    /// <summary>
    /// Individual save slot UI component
    /// </summary>
    public class SaveSlotUI : MonoBehaviour
    {
        [Header("UI References")]
        public TMP_Text slotNumberText;
        public TMP_Text dayTimeText;
        public TMP_Text coinsText;
        public TMP_Text pollutionText;
        public TMP_Text karmaText;
        public TMP_Text lastSavedText;
        public TMP_Text emptyText;

        [Header("Buttons")]
        public Button loadButton;
        public Button saveButton;
        public Button overwriteButton;
        public Button deleteButton;
        public Button loadHereButton; // For empty slots in load mode

        [Header("Visual States")]
        public GameObject emptyState;
        public GameObject occupiedState;
        public GameObject corruptedState;

        private SaveSlotInfo slotInfo;
        private System.Action<int> onSlotClicked;

        void Awake()
        {
            // Button listeners will be set up in Setup() method
        }

        /// <summary>
        /// Setup the slot UI with slot information
        /// </summary>
        public void Setup(SaveSlotInfo slotInfo, bool isLoadMode, System.Action<int> onSlotClicked)
        {
            Debug.Log($"[SaveSlotUI] Setup called for slot {slotInfo.slot} - isLoadMode: {isLoadMode}");
            this.slotInfo = slotInfo;
            this.onSlotClicked = onSlotClicked;

            // Set up button listeners based on mode
            SetupButtonListeners(isLoadMode);

            UpdateUI(isLoadMode);
        }

        private void SetupButtonListeners(bool isLoadMode)
        {
            Debug.Log($"[SaveSlotUI] Setting up button listeners for slot {slotInfo.slot} - isLoadMode: {isLoadMode}");
            
            // Clear ALL existing listeners first
            if (loadButton != null)
                loadButton.onClick.RemoveAllListeners();
            if (saveButton != null)
                saveButton.onClick.RemoveAllListeners();
            if (overwriteButton != null)
                overwriteButton.onClick.RemoveAllListeners();
            if (loadHereButton != null)
                loadHereButton.onClick.RemoveAllListeners();
            if (deleteButton != null)
                deleteButton.onClick.RemoveAllListeners();
            
            // Set up listeners based on mode
            if (isLoadMode)
            {
                Debug.Log($"[SaveSlotUI] LOAD MODE: Setting up load button listeners for slot {slotInfo.slot}");
                
                if (loadButton != null)
                {
                    loadButton.onClick.AddListener(() => {
                        Debug.Log($"[SaveSlotUI] Load button clicked for slot {slotInfo.slot}");
                        onSlotClicked?.Invoke(slotInfo.slot);
                    });
                }
                
                if (loadHereButton != null)
                {
                    loadHereButton.onClick.AddListener(() => {
                        Debug.Log($"[SaveSlotUI] Load Here button clicked for slot {slotInfo.slot}");
                        onSlotClicked?.Invoke(slotInfo.slot);
                    });
                }
            }
            else
            {
                Debug.Log($"[SaveSlotUI] SAVE MODE: Setting up save button listeners for slot {slotInfo.slot}");
                
                if (saveButton != null)
                {
                    saveButton.onClick.AddListener(() => {
                        Debug.Log($"[SaveSlotUI] Save button clicked for slot {slotInfo.slot}");
                        onSlotClicked?.Invoke(slotInfo.slot);
                    });
                }
                
                if (overwriteButton != null)
                {
                    overwriteButton.onClick.AddListener(() => {
                        Debug.Log($"[SaveSlotUI] Overwrite button clicked for slot {slotInfo.slot}");
                        onSlotClicked?.Invoke(slotInfo.slot);
                    });
                }
            }
            
            // Delete button is always available
            if (deleteButton != null)
            {
                deleteButton.onClick.AddListener(OnDeleteClicked);
            }
        }

        private void UpdateUI(bool isLoadMode)
        {
            Debug.Log($"[SaveSlotUI] UpdateUI called for slot {slotInfo.slot} - isLoadMode: {isLoadMode}");
            
            // Update slot number (slotInfo.slot is already 1-based)
            if (slotNumberText != null)
                slotNumberText.text = $"Slot {slotInfo.slot}";

            Debug.Log($"[SaveSlotUI] Slot {slotInfo.slot}: exists={slotInfo.exists}, metadata={slotInfo.metadata != null}");

            if (!slotInfo.exists || slotInfo.metadata == null)
            {
                Debug.Log($"[SaveSlotUI] Showing empty state for slot {slotInfo.slot} - isLoadMode: {isLoadMode}");
                ShowEmptyState(isLoadMode);
            }
            else
            {
                Debug.Log($"[SaveSlotUI] Showing occupied state for slot {slotInfo.slot} - isLoadMode: {isLoadMode}");
                ShowOccupiedState(slotInfo.metadata, isLoadMode);
            }
        }

        private void ShowEmptyState(bool isLoadMode)
        {
            Debug.Log($"[SaveSlotUI] ShowEmptyState called for slot {slotInfo.slot} - isLoadMode: {isLoadMode}");
            
            // Show empty state
            if (emptyState != null)
                emptyState.SetActive(true);
            if (occupiedState != null)
                occupiedState.SetActive(false);
            if (corruptedState != null)
                corruptedState.SetActive(false);

            // Show empty text
            if (emptyText != null)
                emptyText.text = "Empty Slot";

            // Configure buttons based on mode
            if (isLoadMode)
            {
                Debug.Log($"[SaveSlotUI] LOAD MODE: Showing Load Here button for empty slot {slotInfo.slot}");
                // In load mode, show "Load Here" button for empty slots
                if (loadButton != null)
                    loadButton.gameObject.SetActive(false);
                if (loadHereButton != null)
                    loadHereButton.gameObject.SetActive(true);
                if (saveButton != null)
                    saveButton.gameObject.SetActive(false);
                if (overwriteButton != null)
                    overwriteButton.gameObject.SetActive(false);
                if (deleteButton != null)
                    deleteButton.gameObject.SetActive(false);
            }
            else
            {
                Debug.Log($"[SaveSlotUI] SAVE MODE: Showing Save button for empty slot {slotInfo.slot}");
                // In save mode, show save button for empty slots
                if (loadButton != null)
                    loadButton.gameObject.SetActive(false);
                if (loadHereButton != null)
                    loadHereButton.gameObject.SetActive(false);
                if (saveButton != null)
                    saveButton.gameObject.SetActive(true);
                if (overwriteButton != null)
                    overwriteButton.gameObject.SetActive(false);
                if (deleteButton != null)
                    deleteButton.gameObject.SetActive(false);
            }
        }

        private void ShowOccupiedState(SaveMetadata metadata, bool isLoadMode)
        {
            Debug.Log($"[SaveSlotUI] ShowOccupiedState called for slot {slotInfo.slot} - isLoadMode: {isLoadMode}");
            
            // Show occupied state
            if (emptyState != null)
                emptyState.SetActive(false);
            if (occupiedState != null)
                occupiedState.SetActive(true);
            if (corruptedState != null)
                corruptedState.SetActive(false);

            // Update text fields
            if (dayTimeText != null)
                dayTimeText.text = $"{metadata.dayLabel} - {metadata.timeLabel}";
            
            if (coinsText != null)
                coinsText.text = $"Coins: {metadata.coins}";
            
            if (pollutionText != null)
                pollutionText.text = $"Pollution: {metadata.pollutionLevel:F1}%";
            
            if (karmaText != null)
                karmaText.text = $"Karma: {metadata.karmaLevel:F1}";
            
            if (lastSavedText != null)
                lastSavedText.text = $"Saved: {metadata.lastSavedTime}";

            // Configure buttons based on mode
            if (isLoadMode)
            {
                Debug.Log($"[SaveSlotUI] LOAD MODE: Showing Load button for occupied slot {slotInfo.slot}");
                Debug.Log($"[SaveSlotUI] Configuring buttons for load mode - slot {slotInfo.slot}");
                if (loadButton != null)
                {
                    loadButton.gameObject.SetActive(true);
                    Debug.Log($"[SaveSlotUI] Load button activated for slot {slotInfo.slot}");
                }
                if (saveButton != null)
                    saveButton.gameObject.SetActive(false);
                if (overwriteButton != null)
                    overwriteButton.gameObject.SetActive(false);
                if (deleteButton != null)
                    deleteButton.gameObject.SetActive(true);
            }
            else
            {
                Debug.Log($"[SaveSlotUI] SAVE MODE: Showing Overwrite button for occupied slot {slotInfo.slot}");
                if (loadButton != null)
                    loadButton.gameObject.SetActive(false);
                if (saveButton != null)
                    saveButton.gameObject.SetActive(false);
                if (overwriteButton != null)
                    overwriteButton.gameObject.SetActive(true);
                if (deleteButton != null)
                    deleteButton.gameObject.SetActive(true);
            }
        }

        private void OnDeleteClicked()
        {
            // Show confirmation dialog
            if (SaveManager.Instance != null)
            {
                bool success = SaveManager.Instance.DeleteSave(slotInfo.slot);
                if (success)
                {
                    // Refresh the slot
                    UpdateUI(true); // Assume load mode for refresh
                }
            }
        }
    }
}

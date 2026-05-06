using UnityEngine;
using UnityEngine.UI;

namespace SaveSystem
{
    /// <summary>
    /// Example script showing how to add save/load functionality to existing UI buttons
    /// </summary>
    public class ExampleSaveLoadButtons : MonoBehaviour
    {
        [Header("Save/Load Buttons")]
        public Button saveButton;
        public Button loadButton;
        public Button quickSaveButton;
        public Button quickLoadButton;

        [Header("Optional: Custom Save Slot Panel")]
        public SaveSlotPanel customSaveSlotPanel;

        private SaveLoadController saveLoadController;

        void Start()
        {
            // Find or create SaveLoadController
            saveLoadController = FindFirstObjectByType<SaveLoadController>();
            if (saveLoadController == null)
            {
                var controllerGO = new GameObject("SaveLoadController");
                saveLoadController = controllerGO.AddComponent<SaveLoadController>();
            }

            SetupButtons();
        }

        private void SetupButtons()
        {
            if (saveButton != null)
                saveButton.onClick.AddListener(OnSaveClicked);
            
            if (loadButton != null)
                loadButton.onClick.AddListener(OnLoadClicked);
            
            if (quickSaveButton != null)
                quickSaveButton.onClick.AddListener(OnQuickSaveClicked);
            
            if (quickLoadButton != null)
                quickLoadButton.onClick.AddListener(OnQuickLoadClicked);
        }

        private void OnSaveClicked()
        {
            if (customSaveSlotPanel != null)
            {
                // Use custom panel
                customSaveSlotPanel.ShowSavePanel(OnSaveSlotSelected, OnSavePanelClosed);
            }
            else if (saveLoadController != null)
            {
                // Use controller's panel
                saveLoadController.ShowSaveGamePanel();
            }
        }

        private void OnLoadClicked()
        {
            if (customSaveSlotPanel != null)
            {
                // Use custom panel
                customSaveSlotPanel.ShowLoadPanel(OnLoadSlotSelected, OnLoadPanelClosed);
            }
            else if (saveLoadController != null)
            {
                // Use controller's panel
                saveLoadController.ShowLoadGamePanel();
            }
        }

        private void OnQuickSaveClicked()
        {
            if (saveLoadController != null)
            {
                saveLoadController.QuickSave();
            }
        }

        private void OnQuickLoadClicked()
        {
            if (saveLoadController != null)
            {
                saveLoadController.QuickLoad();
            }
        }

        private void OnSaveSlotSelected(int slot)
        {
            if (SaveManager.Instance != null)
            {
                bool success = SaveManager.Instance.SaveGame(slot);
                if (success)
                {
                    Debug.Log($"[ExampleSaveLoadButtons] Saved to slot {slot}");
                }
                else
                {
                    Debug.LogError($"[ExampleSaveLoadButtons] Failed to save to slot {slot}");
                }
            }
        }

        private void OnLoadSlotSelected(int slot)
        {
            if (SaveManager.Instance != null)
            {
                bool success = SaveManager.Instance.LoadGame(slot);
                if (success)
                {
                    Debug.Log($"[ExampleSaveLoadButtons] Loaded from slot {slot}");
                }
                else
                {
                    Debug.LogError($"[ExampleSaveLoadButtons] Failed to load from slot {slot}");
                }
            }
        }

        private void OnSavePanelClosed()
        {
            Debug.Log("[ExampleSaveLoadButtons] Save panel closed");
        }

        private void OnLoadPanelClosed()
        {
            Debug.Log("[ExampleSaveLoadButtons] Load panel closed");
        }

        /// <summary>
        /// Example of how to check if saves exist and update UI accordingly
        /// </summary>
        public void UpdateButtonStates()
        {
            bool hasAnySave = false;
            if (SaveManager.Instance != null)
            {
                for (int i = 0; i < 3; i++)
                {
                    if (SaveManager.Instance.SaveExists(i))
                    {
                        hasAnySave = true;
                        break;
                    }
                }
            }

            // Enable/disable load button based on save existence
            if (loadButton != null)
                loadButton.interactable = hasAnySave;
            
            if (quickLoadButton != null)
                quickLoadButton.interactable = hasAnySave;
        }

        /// <summary>
        /// Example of how to get save slot information for display
        /// </summary>
        public void DisplaySaveInfo()
        {
            if (SaveManager.Instance == null) return;

            var slots = SaveManager.Instance.GetAllSaveSlots();
            foreach (var slot in slots)
            {
                if (slot.exists && slot.metadata != null)
                {
                    Debug.Log($"Slot {slot.slot}: {slot.metadata.dayLabel} - {slot.metadata.coins} coins");
                }
                else
                {
                    Debug.Log($"Slot {slot.slot}: Empty");
                }
            }
        }
    }
}

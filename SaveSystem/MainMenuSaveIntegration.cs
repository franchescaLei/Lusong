using UnityEngine;
using UnityEngine.UI;

namespace SaveSystem
{
    /// <summary>
    /// Integration component for main menu save/load buttons
    /// </summary>
    public class MainMenuSaveIntegration : MonoBehaviour
    {
        [Header("UI References")]
        public Button loadGameButton;
        // Note: newGameButton is handled by MainMenuSaveSlotManager
        // public Button newGameButton;
        public Button continueButton;

        [Header("Save System")]
        public SaveLoadController saveLoadController;

        void Start()
        {
            SetupButtons();
            UpdateButtonStates();
        }

        private void SetupButtons()
        {
            if (loadGameButton != null)
                loadGameButton.onClick.AddListener(OnLoadGameClicked);

            // Note: newGameButton is handled by MainMenuSaveSlotManager
            // if (newGameButton != null)
            //     newGameButton.onClick.AddListener(OnNewGameClicked);

            if (continueButton != null)
                continueButton.onClick.AddListener(OnContinueClicked);
        }

        private void UpdateButtonStates()
        {
            // Check if any save exists
            bool hasAnySave = false;
            if (SaveManager.Instance != null)
            {
                for (int i = 1; i <= 3; i++)  // Use 1-based indexing to match SaveManager
                {
                    if (SaveManager.Instance.SaveExists(i))
                    {
                        hasAnySave = true;
                        break;
                    }
                }
            }

            // Show/hide continue button based on save existence
            if (continueButton != null)
                continueButton.gameObject.SetActive(hasAnySave);
        }

        private void OnLoadGameClicked()
        {
            if (saveLoadController != null)
            {
                saveLoadController.ShowLoadGamePanel();
            }
        }


        private void OnContinueClicked()
        {
            // Load the most recent save (find the last used slot)
            if (SaveManager.Instance != null)
            {
                // Find the most recent save slot by checking all slots
                int mostRecentSlot = -1;
                for (int i = 1; i <= 3; i++)
                {
                    if (SaveManager.Instance.SaveExists(i))
                    {
                        mostRecentSlot = i; // Use the last found slot (highest number)
                    }
                }
                
                if (mostRecentSlot > 0)
                {
                    Debug.Log($"[MainMenuSaveIntegration] Continue clicked - loading most recent save from slot {mostRecentSlot}");
                    GameLoadRequest.LoadSaveOnStart = true;
                    GameLoadRequest.SetSelectedSlot(mostRecentSlot); // Use SetSelectedSlot for proper logging
                    
                    if (saveLoadController != null)
                    {
                        saveLoadController.StartNewGame(); // This will trigger the load
                    }
                }
                else
                {
                    Debug.LogWarning("[MainMenuSaveIntegration] No valid save found for continue - this shouldn't happen if button is shown");
                }
            }
        }
    }
}

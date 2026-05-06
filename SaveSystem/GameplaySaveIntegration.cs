using UnityEngine;
using UnityEngine.UI;

namespace SaveSystem
{
    /// <summary>
    /// Integration component for gameplay save/load buttons
    /// </summary>
    public class GameplaySaveIntegration : MonoBehaviour
    {
        [Header("UI References")]
        public Button saveButton;
        public Button loadButton;
        public Button quickSaveButton;
        public Button quickLoadButton;

        [Header("Save System")]
        public SaveLoadController saveLoadController;

        [Header("Pause Menu")]
        public GameObject pauseMenuPanel;
        public Button pauseMenuSaveButton;
        public Button pauseMenuLoadButton;

        void Start()
        {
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

            if (pauseMenuSaveButton != null)
                pauseMenuSaveButton.onClick.AddListener(OnSaveClicked);
            
            if (pauseMenuLoadButton != null)
                pauseMenuLoadButton.onClick.AddListener(OnLoadClicked);
        }

        private void OnSaveClicked()
        {
            // SFX: save button clicked
            if (SoundEffectsManager.Instance != null)
                SoundEffectsManager.Instance.PlaySoundEffect("MenuButton");

            if (saveLoadController != null)
            {
                saveLoadController.ShowSaveGamePanel();
            }
        }

        private void OnLoadClicked()
        {
            // SFX: load button clicked
            if (SoundEffectsManager.Instance != null)
                SoundEffectsManager.Instance.PlaySoundEffect("MenuButton");

            if (saveLoadController != null)
            {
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

        /// <summary>
        /// Show pause menu with save/load options
        /// </summary>
        public void ShowPauseMenu()
        {
            if (pauseMenuPanel != null)
            {
                pauseMenuPanel.SetActive(true);
                // Removed pause to prevent save/load freeze issues
                // Time.timeScale = 0f; // Pause game
            }
        }

        /// <summary>
        /// Hide pause menu
        /// </summary>
        public void HidePauseMenu()
        {
            if (pauseMenuPanel != null)
            {
                pauseMenuPanel.SetActive(false);
                // Removed pause to prevent save/load freeze issues
                // Time.timeScale = 1f; // Resume game
            }
        }

        /// <summary>
        /// Toggle pause menu
        /// </summary>
        public void TogglePauseMenu()
        {
            if (pauseMenuPanel != null)
            {
                if (pauseMenuPanel.activeInHierarchy)
                    HidePauseMenu();
                else
                    ShowPauseMenu();
            }
        }
    }
}

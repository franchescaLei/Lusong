using UnityEngine;

namespace SaveSystem
{
    /// <summary>
    /// Simple save/load system that doesn't interfere with normal game flow
    /// Use this if the main save system is causing freezing issues
    /// </summary>
    public class SimpleSaveLoad : MonoBehaviour
    {
        [Header("Simple Save/Load")]
        public KeyCode saveKey = KeyCode.F5;
        public KeyCode loadKey = KeyCode.F9;
        
        [Header("Debug")]
        public bool showDebugMessages = true;

        void Update()
        {
            if (Input.GetKeyDown(saveKey))
            {
                SaveGame();
            }
            
            if (Input.GetKeyDown(loadKey))
            {
                LoadGame();
            }
        }

        public void SaveGame()
        {
            if (SaveManager.Instance != null)
            {
                // Use the current slot instead of hardcoded slot 0
                int currentSlot = GetCurrentSlot();
                bool success = SaveManager.Instance.SaveGame(currentSlot);
                if (showDebugMessages)
                {
                    if (success)
                        Debug.Log($"[SimpleSaveLoad] Game saved successfully to slot {currentSlot}!");
                    else
                        Debug.LogError($"[SimpleSaveLoad] Save failed for slot {currentSlot}!");
                }
            }
            else
            {
                Debug.LogError("[SimpleSaveLoad] SaveManager not found!");
            }
        }

        public void LoadGame()
        {
            if (SaveManager.Instance != null)
            {
                // Use the current slot instead of hardcoded slot 0
                int currentSlot = GetCurrentSlot();
                
                // FORCE UNPAUSE before and after loading to fix settings button freeze
                Time.timeScale = 1f;
                Debug.Log($"[SimpleSaveLoad] Forcing unpause before load from slot {currentSlot}...");
                
                bool success = SaveManager.Instance.LoadGame(currentSlot);
                
                // FORCE UNPAUSE again after loading
                Time.timeScale = 1f;
                Debug.Log($"[SimpleSaveLoad] Forcing unpause after load...");
                
                // Force close any UI that might be causing freeze
                var gm = GameManager.Instance;
                if (gm != null)
                {
                    if (gm.gameplayUI) gm.gameplayUI.SetActive(true);
                    // Only hide death screen if it's not supposed to be active
                    gm.SafeHideDeathScreen();
                    if (gm.fishingUIPanel) gm.fishingUIPanel.SetActive(false);
                    if (gm.trashUIPanel) gm.trashUIPanel.SetActive(false);
                    if (gm.oilUIPanel) gm.oilUIPanel.SetActive(false);
                    if (gm.surveyButton) gm.surveyButton.SetActive(false);
                    if (gm.dockButton) gm.dockButton.SetActive(false);
                    
                    // Force exit any paused modes
                    try { gm.ExitFishingView(); } catch { }
                    try { gm.ExitTrashView(); } catch { }
                    try { gm.ExitOilView(); } catch { }
                    try { gm.ExitStoryMode(); } catch { }
                }
                
                // Force close ALL panels to prevent any phantom open states
                var gameplayButtons = FindObjectOfType<GameplayUIButtons>();
                if (gameplayButtons != null)
                {
                    gameplayButtons.ForceCloseAllPanels();
                }
                
                if (showDebugMessages)
                {
                    if (success)
                        Debug.Log($"[SimpleSaveLoad] Game loaded from slot {currentSlot} and unpaused successfully!");
                    else
                        Debug.LogError($"[SimpleSaveLoad] Load failed for slot {currentSlot}!");
                }
            }
            else
            {
                Debug.LogError("[SimpleSaveLoad] SaveManager not found!");
            }
        }

        /// <summary>
        /// Get the current slot being used (respects GameLoadRequest.SelectedSlot)
        /// </summary>
        private         int GetCurrentSlot()
        {
            // Use 1-based slot directly - no conversion needed!
            int slot = GameLoadRequest.SelectedSlot;
            return Mathf.Clamp(slot, 1, 3); // Ensure valid slot range
        }

        void OnGUI()
        {
            if (showDebugMessages)
            {
                GUI.Label(new Rect(10, 10, 200, 20), $"Press {saveKey} to Save, {loadKey} to Load");
            }
        }
    }
}

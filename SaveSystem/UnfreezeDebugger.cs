using UnityEngine;

namespace SaveSystem
{
    /// <summary>
    /// Quick debug script to unfreeze the game if it gets stuck
    /// </summary>
    public class UnfreezeDebugger : MonoBehaviour
    {
    [Header("Debug Keys")]
    public KeyCode unfreezeKey = KeyCode.U;
    public KeyCode pauseKey = KeyCode.P;
    public KeyCode unpauseKey = KeyCode.O;
    public KeyCode closeAllPanelsKey = KeyCode.C;
    public KeyCode emergencyUnfreezeKey = KeyCode.Space; // Emergency unfreeze

        void Update()
        {
            if (Input.GetKeyDown(unfreezeKey))
            {
                UnfreezeGame();
            }
            
            if (Input.GetKeyDown(pauseKey))
            {
                PauseGame();
            }
            
            if (Input.GetKeyDown(unpauseKey))
            {
                UnpauseGame();
            }
            
            if (Input.GetKeyDown(closeAllPanelsKey))
            {
                CloseAllPanels();
            }
            
            if (Input.GetKeyDown(emergencyUnfreezeKey))
            {
                EmergencyUnfreeze();
            }
        }

        public void UnfreezeGame()
        {
            Debug.Log("[UnfreezeDebugger] Attempting to unfreeze game...");
            
            // Force unpause
            Time.timeScale = 1f;
            
            // Use GameManager's force unpause method
            var gm = GameManager.Instance;
            if (gm != null)
            {
                gm.ForceUnpauseGame();
            }
            
            // Force close ALL panels to prevent any phantom open states
            var gameplayButtons = FindObjectOfType<GameplayUIButtons>();
            if (gameplayButtons != null)
            {
                gameplayButtons.ForceCloseAllPanels();
            }
            
            Debug.Log("[UnfreezeDebugger] Unfreeze attempt completed");
        }

        public void PauseGame()
        {
            Time.timeScale = 0f;
            Debug.Log("[UnfreezeDebugger] Game paused");
        }

        public void UnpauseGame()
        {
            Time.timeScale = 1f;
            Debug.Log("[UnfreezeDebugger] Game unpaused");
        }

        public void CloseAllPanels()
        {
            Debug.Log("[UnfreezeDebugger] Force closing all panels...");
            
            // Force close ALL panels to prevent any phantom open states
            var gameplayButtons = FindObjectOfType<GameplayUIButtons>();
            if (gameplayButtons != null)
            {
                gameplayButtons.ForceCloseAllPanels();
            }
            
            Debug.Log("[UnfreezeDebugger] All panels closed");
        }

        public void EmergencyUnfreeze()
        {
            Debug.Log("[UnfreezeDebugger] EMERGENCY UNFREEZE - Nuclear option!");
            
            // Nuclear option - force everything
            Time.timeScale = 1f;
            AudioListener.pause = false;
            
            // Find and close ALL possible panels
            var allPanels = FindObjectsOfType<GameObject>();
            foreach (var panel in allPanels)
            {
                if (panel.name.ToLower().Contains("panel") || 
                    panel.name.ToLower().Contains("menu") ||
                    panel.name.ToLower().Contains("ui"))
                {
                    if (panel.activeInHierarchy)
                    {
                        panel.SetActive(false);
                        Debug.Log($"[UnfreezeDebugger] Closed panel: {panel.name}");
                    }
                }
            }
            
            // Force GameManager to unpause
            var gm = GameManager.Instance;
            if (gm != null)
            {
                gm.ForceUnpauseGame();
            }
            
            // Force close all panels via GameplayUIButtons
            var gameplayButtons = FindObjectOfType<GameplayUIButtons>();
            if (gameplayButtons != null)
            {
                gameplayButtons.ForceCloseAllPanels();
            }
            
            Debug.Log("[UnfreezeDebugger] Emergency unfreeze completed!");
        }

        void OnGUI()
        {
            GUI.Label(new Rect(10, 30, 300, 20), $"Press {unfreezeKey} to Unfreeze, {pauseKey} to Pause, {unpauseKey} to Unpause");
            GUI.Label(new Rect(10, 50, 300, 20), $"Press {closeAllPanelsKey} to Close All Panels");
            GUI.Label(new Rect(10, 70, 300, 20), $"Press {emergencyUnfreezeKey} for EMERGENCY UNFREEZE");
            GUI.Label(new Rect(10, 90, 300, 20), $"Current Time Scale: {Time.timeScale}");
        }
    }
}

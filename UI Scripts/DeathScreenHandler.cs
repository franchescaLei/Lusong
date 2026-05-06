using UnityEngine;
using SaveSystem;

/// <summary>
/// Handles death screen UI interactions and ensures proper game state management
/// </summary>
public class DeathScreenHandler : MonoBehaviour
{
    [Header("Death Screen Management")]
    [SerializeField] private GameObject deathScreenUI;
    [SerializeField] private GameObject gameplayUI;
    
    private GameManager gameManager;
    private bool isDeathScreenActive = false;
    
    void Start()
    {
        // Get references
        gameManager = GameManager.Instance;
        
        // Ensure death screen starts disabled but remains in hierarchy
        if (deathScreenUI != null)
        {
            deathScreenUI.SetActive(false);
        }
        
        // Start monitoring coroutine with a small delay to ensure GameObject is active
        StartCoroutine(DelayedStartMonitoring());
        
        Debug.Log("[DeathScreenHandler] Death screen handler initialized");
    }
    
    /// <summary>
    /// Delayed start of monitoring to ensure GameObject is active
    /// </summary>
    private System.Collections.IEnumerator DelayedStartMonitoring()
    {
        // Wait a frame to ensure the GameObject is properly active
        yield return new WaitForEndOfFrame();
        
        Debug.Log("[DeathScreenHandler] Starting delayed monitoring...");
        StartCoroutine(MonitorDeathScreenState());
    }
    
    /// <summary>
    /// Continuously monitor death screen state
    /// </summary>
    private System.Collections.IEnumerator MonitorDeathScreenState()
    {
        Debug.Log("[DeathScreenHandler] Starting death screen monitoring...");
        
        while (true)
        {
            if (deathScreenUI != null && gameManager != null)
            {
                // Check if death screen should be active but isn't
                if (gameManager.IsDeathScreenActive && !deathScreenUI.activeInHierarchy)
                {
                    Debug.LogError("[DeathScreenHandler] CRITICAL: Death screen was disabled while it should be active!");
                    Debug.LogError($"[DeathScreenHandler] GameManager.IsDeathScreenActive: {gameManager.IsDeathScreenActive}");
                    Debug.LogError($"[DeathScreenHandler] deathScreenUI.activeInHierarchy: {deathScreenUI.activeInHierarchy}");
                    
                    // Force reactivate
                    deathScreenUI.SetActive(true);
                    Debug.LogError("[DeathScreenHandler] FORCED death screen back to active!");
                }
            }
            
            yield return new WaitForSeconds(0.1f); // Check every 0.1 seconds
        }
    }
    
    void Update()
    {
        // Check if death screen should be active
        if (gameManager != null && gameManager.IsDeathScreenActive && !isDeathScreenActive)
        {
            ShowDeathScreen();
        }
        else if (gameManager != null && !gameManager.IsDeathScreenActive && isDeathScreenActive)
        {
            HideDeathScreen();
        }
        
        // Monitor death screen state and warn if it gets hidden unexpectedly
        if (deathScreenUI != null && gameManager != null && gameManager.IsDeathScreenActive)
        {
            if (!deathScreenUI.activeInHierarchy)
            {
                Debug.LogWarning("[DeathScreenHandler] WARNING: Death screen should be active but is not visible in hierarchy!");
                Debug.LogWarning($"[DeathScreenHandler] IsDeathScreenActive: {gameManager.IsDeathScreenActive}, deathScreenUI.activeInHierarchy: {deathScreenUI.activeInHierarchy}");
                // Try to reactivate it
                deathScreenUI.SetActive(true);
                Debug.LogWarning("[DeathScreenHandler] Attempted to reactivate death screen");
            }
        }
        
        // Track when death screen gets disabled unexpectedly
        if (deathScreenUI != null && isDeathScreenActive && !deathScreenUI.activeInHierarchy)
        {
            Debug.LogError("[DeathScreenHandler] CRITICAL: Death screen was disabled while it should be active!");
            Debug.LogError($"[DeathScreenHandler] isDeathScreenActive: {isDeathScreenActive}, deathScreenUI.activeInHierarchy: {deathScreenUI.activeInHierarchy}");
            Debug.LogError($"[DeathScreenHandler] GameManager.IsDeathScreenActive: {gameManager?.IsDeathScreenActive}");
        }
    }
    
    /// <summary>
    /// Show death screen and pause the game
    /// </summary>
    public void ShowDeathScreen()
    {
        if (deathScreenUI != null)
        {
            Debug.Log("[DeathScreenHandler] Attempting to show death screen...");
            deathScreenUI.SetActive(true);
            isDeathScreenActive = true;
            
            // Ensure game is paused
            Time.timeScale = 0f;
            
            // Hide gameplay UI
            if (gameplayUI != null)
                gameplayUI.SetActive(false);
                
            Debug.Log($"[DeathScreenHandler] Death screen shown and game paused. DeathScreenUI active: {deathScreenUI.activeInHierarchy}");
        }
        else
        {
            Debug.LogError("[DeathScreenHandler] DeathScreenUI is null!");
        }
    }
    
    /// <summary>
    /// Hide death screen and resume the game
    /// </summary>
    public void HideDeathScreen()
    {
        if (deathScreenUI != null)
        {
            Debug.Log("[DeathScreenHandler] HideDeathScreen called - hiding death screen");
            deathScreenUI.SetActive(false);
            isDeathScreenActive = false;
            
            // Resume game time
            Time.timeScale = 1f;
            
            // Show gameplay UI
            if (gameplayUI != null)
                gameplayUI.SetActive(true);
                
            Debug.Log("[DeathScreenHandler] Death screen hidden and game resumed");
        }
    }
    
    /// <summary>
    /// Handle Load Last Save button click
    /// </summary>
    public void OnLoadLastSaveClicked()
    {
        Debug.Log("[DeathScreenHandler] Load Last Save button clicked");
        
        // First, return to normal mode
        ReturnToNormalMode();
        
        // Then load the last save from the current slot
        if (SaveManager.Instance != null)
        {
            // Use the current slot that was loaded in this session
            int currentSlot = GameLoadRequest.SelectedSlot;
            
            // Validate slot number
            if (currentSlot < 1 || currentSlot > 3)
            {
                Debug.LogWarning($"[DeathScreenHandler] Invalid slot {currentSlot}, falling back to slot 1");
                currentSlot = 1;
            }
            
            // Check if save exists for this slot
            if (!SaveManager.Instance.SaveExists(currentSlot))
            {
                Debug.LogWarning($"[DeathScreenHandler] No save exists for slot {currentSlot}");
                return;
            }
            
            // Force unpause before loading
            Time.timeScale = 1f;
            
            Debug.Log($"[DeathScreenHandler] Loading last save from slot {currentSlot}");
            bool success = SaveManager.Instance.LoadGame(currentSlot);
            
            if (success)
            {
                Debug.Log($"[DeathScreenHandler] Last save loaded successfully from slot {currentSlot}");
                
                // Re-enable music controllers after loading
                if (gameManager != null)
                {
                    if (gameManager.timeBasedMusicController != null)
                        gameManager.timeBasedMusicController.enabled = true;
                    if (gameManager.islandMusicController != null)
                        gameManager.islandMusicController.enabled = true;
                    
                    // Re-enable boat movement after loading
                    if (gameManager.player != null)
                    {
                        var boat = gameManager.player.GetComponent<BoatControllerSimple>();
                        if (boat != null)
                        {
                            boat.enabled = true;
                            Debug.Log("[DeathScreenHandler] Re-enabled boat movement after loading");
                        }
                    }
                    
                    // CRITICAL: Ensure survey and dock buttons are properly managed after loading
                    // They should only be active if the player is in the appropriate trigger zones
                    if (gameManager.surveyButton != null)
                    {
                        gameManager.surveyButton.SetActive(false);
                        Debug.Log("[DeathScreenHandler] Survey button disabled after loading - will be enabled by triggers if needed");
                    }
                    
                    if (gameManager.dockButton != null)
                    {
                        gameManager.dockButton.SetActive(false);
                        Debug.Log("[DeathScreenHandler] Dock button disabled after loading - will be enabled by triggers if needed");
                    }
                    
                    // Clear any stale survey/dock states using public methods
                    gameManager.currentSpot = null;
                    gameManager.currentTrashSpot = null;
                    gameManager.currentOilSpot = null;
                    gameManager.currentCollector = null;
                    gameManager.currentDock = null;
                    
                    // Use the public HideSurveyButton method to properly clear survey state
                    gameManager.HideSurveyButton();
                    
                    Debug.Log("[DeathScreenHandler] Cleared all survey and dock states after loading");
                }
            }
            else
            {
                Debug.LogWarning("[DeathScreenHandler] Failed to load last save");
            }
        }
        else
        {
            Debug.LogError("[DeathScreenHandler] SaveManager instance not found");
        }
    }
    
    /// <summary>
    /// Handle Main Menu button click
    /// </summary>
    public void OnMainMenuClicked()
    {
        Debug.Log("[DeathScreenHandler] Main Menu button clicked");
        
        // First, return to normal mode
        ReturnToNormalMode();
        
        // CRITICAL: Ensure death screen is completely disabled before returning to main menu
        if (deathScreenUI != null)
        {
            deathScreenUI.SetActive(false);
            Debug.Log("[DeathScreenHandler] Death screen forcefully disabled for main menu return");
        }
        
        // Then return to main menu
        if (gameManager != null)
        {
            gameManager.ReturnToMenu();
        }
        else
        {
            Debug.LogError("[DeathScreenHandler] GameManager instance not found");
        }
    }
    
    /// <summary>
    /// Handle Restart Game button click
    /// </summary>
    public void OnRestartGameClicked()
    {
        Debug.Log("[DeathScreenHandler] Restart Game button clicked");
        
        // First, return to normal mode
        ReturnToNormalMode();
        
        // Then restart the game
        if (gameManager != null)
        {
            gameManager.RestartGame();
        }
        else
        {
            Debug.LogError("[DeathScreenHandler] GameManager instance not found");
        }
    }
    
    /// <summary>
    /// Return everything to normal mode before executing other actions
    /// </summary>
    private void ReturnToNormalMode()
    {
        Debug.Log("[DeathScreenHandler] Returning to normal mode");
        
        // Clear death screen flag
        if (gameManager != null)
        {
            gameManager.SetDeathScreenActive(false);
        }
        
        // Hide death screen
        HideDeathScreen();
        
        // CRITICAL: Double-check death screen is disabled
        if (deathScreenUI != null && deathScreenUI.activeInHierarchy)
        {
            deathScreenUI.SetActive(false);
            Debug.Log("[DeathScreenHandler] Death screen was still active - forcefully disabled");
        }
        
        // Ensure time is running
        Time.timeScale = 1f;
        
        // Close all UI panels
        var gameplayButtons = FindObjectOfType<GameplayUIButtons>();
        if (gameplayButtons != null)
        {
            gameplayButtons.ForceCloseAllPanels();
        }
        
        // Re-enable boat controls
        if (gameManager != null && gameManager.player != null)
        {
            var boat = gameManager.player.GetComponent<BoatControllerSimple>();
            if (boat != null)
            {
                boat.enabled = true;
                Debug.Log("[DeathScreenHandler] Re-enabled boat controls");
            }
        }
        
        Debug.Log("[DeathScreenHandler] Returned to normal mode");
    }
    
    /// <summary>
    /// Force show death screen (for debugging and emergency situations)
    /// </summary>
    [ContextMenu("Force Show Death Screen")]
    public void ForceShowDeathScreen()
    {
        Debug.LogWarning("[DeathScreenHandler] Force showing death screen");
        
        if (deathScreenUI != null)
        {
            deathScreenUI.SetActive(true);
            isDeathScreenActive = true;
            Time.timeScale = 0f;
            
            if (gameManager != null)
            {
                gameManager.SetDeathScreenActive(true);
            }
            
            Debug.Log($"[DeathScreenHandler] Death screen force shown. Active in hierarchy: {deathScreenUI.activeInHierarchy}");
        }
    }
    
    /// <summary>
    /// Force close death screen (for debugging)
    /// </summary>
    [ContextMenu("Force Close Death Screen")]
    public void ForceCloseDeathScreen()
    {
        Debug.LogWarning("[DeathScreenHandler] Force closing death screen");
        ReturnToNormalMode();
    }
}

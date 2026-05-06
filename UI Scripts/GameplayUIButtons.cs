using UnityEngine;
using UnityEngine.UI;

public class GameplayUIButtons : MonoBehaviour
{
    [Header("Panels")]
    public GameObject settingsPanel;   // inactive by default
    public GameObject questsPanel;     // inactive by default

    [Header("Boat Panel (shared)")]
    public GameObject boatPanel;                 // ← drag the Boat root here (the one with Inventory/Rig/Close/Throw)
    public InventoryTabsController boatTabs;     // ← drag the controller on the Boat root
    public bool pauseOnBoat = false;             // Disabled to prevent save/load freeze issues

    [Header("Boat Controls inside Boat panel")]
    public GameObject boatCloseButton;           // ← Boat/Close button GameObject
    public GameObject boatThrowButton;           // ← Boat/Throw button GameObject

    [Header("Optional (to clear Throw highlight when hiding controls)")]
    public InventoryUI boatInventoryUI;          // ← Boat/Inventory (1)/InventoryUI
    public InventoryUI rigInventoryUI;           // ← Boat/Rig/InventoryUI

    [Header("Pause Options")]
    public bool pauseOnSettings = false; // Disabled to prevent save/load freeze issues
    public bool pauseOnQuests = false; // set true if you want gameplay paused while reading quests

    float _savedTimeScale = 1f;
    bool _boatWasEnabled = true;
    bool _pausedByBoat = false;        // track if WE paused time (so we don't resume when we didn't)
    BoatControllerSimple _boat;

    void Awake()
    {
        if (GameManager.Instance && GameManager.Instance.player)
            _boat = GameManager.Instance.player.GetComponent<BoatControllerSimple>();
    }

    // ===================== SETTINGS =====================
    public void OnSettingsClicked()
    {
        // SFX: open settings panel
        if (SoundEffectsManager.Instance != null)
            SoundEffectsManager.Instance.PlaySoundEffect("OpenSettings");

        if (settingsPanel) settingsPanel.SetActive(true);

        // Stop fishing minigame (it uses unscaled time)
        CancelFishingMinigameIfAny();

        if (_boat) { _boatWasEnabled = _boat.enabled; _boat.enabled = false; }

        if (pauseOnSettings) PauseWorld();
    }

    public void OnSettingsCloseClicked()
    {
        // SFX: close settings panel
        if (SoundEffectsManager.Instance != null)
            SoundEffectsManager.Instance.PlaySoundEffect("ClosePanel");

        if (settingsPanel) settingsPanel.SetActive(false);

        if (_boat) _boat.enabled = _boatWasEnabled;

        if (pauseOnSettings) ResumeWorld();
    }

    // ===================== QUESTS / CODEX =====================
    public void OnQuestsClicked()
    {
        if (questsPanel) questsPanel.SetActive(true);

        // SFX: open quests/codex panel
        if (SoundEffectsManager.Instance != null)
            SoundEffectsManager.Instance.PlaySoundEffect("OpenQuests");

        CancelFishingMinigameIfAny();

        if (_boat) { _boatWasEnabled = _boat.enabled; _boat.enabled = false; }

        if (pauseOnQuests) PauseWorld();
    }

    public void OnQuestsCloseClicked()
    {
        // SFX: close quests panel
        if (SoundEffectsManager.Instance != null)
            SoundEffectsManager.Instance.PlaySoundEffect("ClosePanel");

        if (questsPanel) questsPanel.SetActive(false);

        if (_boat) _boat.enabled = _boatWasEnabled;

        if (pauseOnQuests) ResumeWorld();
    }

    // ===================== BOAT PANEL =====================
    // Gameplay Boat button → open with controls visible, default to Inventory tab
    public void OnBoatClicked()
    {
        // SFX: open boat panel
        if (SoundEffectsManager.Instance != null)
            SoundEffectsManager.Instance.PlaySoundEffect("OpenBoat");

        InternalOpenBoat(showControls: true, cancelMinigame: true, pauseWorld: false, bringToFront: true);
        boatTabs?.ShowInventoryTab();
    }

    // Generic open-to-Inventory with controls (used by normal inventory flow)
    public void OpenBoatToInventory()
    {
        InternalOpenBoat(showControls: true, cancelMinigame: true, pauseWorld: false, bringToFront: true);
        boatTabs?.ShowInventoryTab();
    }

    // Generic open-to-Rig with controls (optional helper)
    public void OpenBoatToRig()
    {
        InternalOpenBoat(showControls: true, cancelMinigame: true, pauseWorld: false, bringToFront: true);
        boatTabs?.ShowRigTab();
    }

    // SURVEY path → open Boat but HIDE Throw/Close, do NOT cancel minigame, do NOT pause, do NOT bring Boat above Fishing
    // GameplayUIButtons.cs  — replace just this method
    public void OpenBoatToInventoryFromSurvey()
    {
        if (!boatPanel) return;

        boatPanel.SetActive(true);            // show Boat
        SetBoatControlsVisible(false);        // hide Close & Throw (survey mode)
                                              // IMPORTANT: do NOT pause, do NOT cancel minigame, do NOT bring Boat on top
        boatTabs?.ShowInventoryTab();
    }


    public void OnBoatCloseClicked()
    {
        // SFX: close boat panel
        if (SoundEffectsManager.Instance != null)
            SoundEffectsManager.Instance.PlaySoundEffect("ClosePanel");

        if (!boatPanel) return;

        boatPanel.SetActive(false);

        if (_boat) _boat.enabled = _boatWasEnabled;

        if (_pausedByBoat) ResumeWorld();
    }

    // ===================== INTERNAL HELPERS =====================
    // Unified open with explicit intent flags (so Survey can't accidentally change old behavior)
    void InternalOpenBoat(bool showControls, bool cancelMinigame, bool pauseWorld, bool bringToFront)
    {
        if (!boatPanel) return;

        boatPanel.SetActive(true);

        if (bringToFront) boatPanel.transform.SetAsLastSibling(); // gameplay path puts Boat above others

        SetBoatControlsVisible(showControls); // hides Throw/Close when false (Survey)

        if (cancelMinigame) CancelFishingMinigameIfAny();  // only gameplay open cancels it

        // Disable boat driving while Boat panel is open (idempotent; Survey already disables in GameManager)
        if (_boat) { _boatWasEnabled = _boat.enabled; _boat.enabled = false; }

        if (pauseWorld)
        {
            PauseWorld();
            _pausedByBoat = true;
        }
        else
        {
            _pausedByBoat = false;
        }
    }

    void SetBoatControlsVisible(bool visible)
    {
        if (boatThrowButton) boatThrowButton.SetActive(visible);
        if (boatCloseButton) boatCloseButton.SetActive(visible);

        // If we hide controls (Survey), also clear selection so Throw isn't expected
        if (!visible)
        {
            boatInventoryUI?.ClearSelection();
            rigInventoryUI?.ClearSelection();
        }
    }

    void PauseWorld()
    {
        _savedTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        AudioListener.pause = true;
    }

    void ResumeWorld()
    {
        Time.timeScale = _savedTimeScale;
        AudioListener.pause = false;
        _pausedByBoat = false;
    }

    void CancelFishingMinigameIfAny()
    {
        var mini = FindObjectOfType<FishingMinigameUI>(true);
        if (mini) mini.CancelMinigame(); // uses unscaled time internally
    }

    /// <summary>
    /// Force close boat panel and ensure game is unpaused - useful for save/load
    /// </summary>
    public void ForceCloseBoatPanel()
    {
        if (boatPanel) boatPanel.SetActive(false);
        if (_boat) _boat.enabled = true;
        
        // Force unpause regardless of pause state
        Time.timeScale = 1f;
        AudioListener.pause = false;
        _pausedByBoat = false;
        
        Debug.Log("[GameplayUIButtons] Boat panel force closed and game unpaused");
    }

    /// <summary>
    /// Force close ALL panels and ensure game is completely unpaused - prevents frozen load states
    /// </summary>
    public void ForceCloseAllPanels()
    {
        Debug.Log("[GameplayUIButtons] Force closing ALL panels and unpausing game...");
        
        // Close all panels
        if (settingsPanel) settingsPanel.SetActive(false);
        if (questsPanel) questsPanel.SetActive(false);
        if (boatPanel) boatPanel.SetActive(false);
        
        // Enable boat controls
        if (_boat) _boat.enabled = true;
        
        // Force unpause everything
        Time.timeScale = 1f;
        AudioListener.pause = false;
        _pausedByBoat = false;
        _pausedByBoat = false; // Reset all pause flags
        
            // Also close any GameManager panels that might be open
            var gm = GameManager.Instance;
            if (gm != null)
            {
                if (gm.gameplayUI) gm.gameplayUI.SetActive(true);
                // Only hide death screen if it's not supposed to be active
                gm.SafeHideDeathScreen();
                if (gm.fishingUIPanel) gm.fishingUIPanel.SetActive(false);
                if (gm.trashUIPanel) gm.trashUIPanel.SetActive(false);
                if (gm.oilUIPanel) gm.oilUIPanel.SetActive(false);
                if (gm.collectorUIPanel) gm.collectorUIPanel.SetActive(false);
                if (gm.surveyButton) gm.surveyButton.SetActive(false);
                if (gm.dockButton) gm.dockButton.SetActive(false);
                
                // Force exit any special modes
                try { gm.ExitFishingView(); } catch { }
                try { gm.ExitTrashView(); } catch { }
                try { gm.ExitOilView(); } catch { }
                try { gm.ExitCollectorView(); } catch { }
                try { gm.ExitStoryMode(); } catch { }
            }
        
        Debug.Log("[GameplayUIButtons] ALL panels closed and game force unpaused");
    }

    /// <summary>
    /// Context menu option to manually force close all panels
    /// </summary>
    [ContextMenu("Force Close All Panels")]
    public void ManualForceCloseAllPanels()
    {
        ForceCloseAllPanels();
    }
}

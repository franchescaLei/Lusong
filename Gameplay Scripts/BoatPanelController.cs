using UnityEngine;
using UnityEngine.UI;

// NEW INPUT SYSTEM
using UnityEngine.InputSystem;

// SaveSystem namespace for BridgeManager
using SaveSystem;

public class BoatPanelController : MonoBehaviour
{
    public static BoatPanelController I { get; private set; }

    [Header("Panel Root (this Boat GameObject)")]
    public GameObject panelRoot;                 // if left null, uses this.gameObject

    [Header("Buttons inside the panel")]
    public Button closeButton;                   // Boat/Close

    [Header("Tabs controller + UIs")]
    public InventoryTabsController tabs;         // on Boat root
    public InventoryUI boatInventoryUI;          // Boat/Inventory (1) InventoryUI
    public InventoryUI rigInventoryUI;           // Boat/Rig InventoryUI

    [Header("Optional: hide gameplay HUD while open")]
    public GameObject gameplayUI;                // assign your HUD parent here (or leave blank to auto-use GameManager.Instance.gameplayUI)

    [Header("Options")]
    public bool pauseTimeOnOpen = true;

    [Tooltip("Close when the system 'Cancel/Back' input is pressed (Android back, Esc, B).")]
    public bool closeOnBackKey = true;

    [Header("Input (New Input System)")]
    [Tooltip("Optional: drag an InputActionReference (e.g., UI/Cancel). If not set, we fallback to Keyboard/Gamepad checks.")]
    public InputActionReference backAction;      // Optional, supports UI/Cancel

    void Awake()
    {
        if (I && I != this) { Destroy(gameObject); return; }
        I = this;

        if (!panelRoot) panelRoot = gameObject;
        panelRoot.SetActive(false);

        if (closeButton) closeButton.onClick.AddListener(ClosePanel);
    }

    void OnEnable()
    {
        if (backAction) backAction.action.Enable();
    }

    void OnDisable()
    {
        if (backAction) backAction.action.Disable();
    }

    void Update()
    {
        if (!closeOnBackKey || !panelRoot.activeSelf) return;

        if (WasBackPressedThisFrame())
            ClosePanel();
    }

    // -------- Public API (call from gameplay buttons) --------
    public void OpenInventoryPanel()
    {
        OpenInternal(showRig: false);
    }

    public void OpenRigPanel()
    {
        OpenInternal(showRig: true);
    }

    public void ClosePanel()
    {
        // SFX: close panel
        if (SoundEffectsManager.Instance != null)
            SoundEffectsManager.Instance.PlaySoundEffect("ClosePanel");

        // clear any selection so Throw disables
        boatInventoryUI?.ClearSelection();
        rigInventoryUI?.ClearSelection();

        panelRoot.SetActive(false);

        // unpause & show HUD again
        if (pauseTimeOnOpen) Time.timeScale = 1f;

        var hud = gameplayUI ? gameplayUI : (GameManager.Instance ? GameManager.Instance.gameplayUI : null);
        if (hud) hud.SetActive(true);
    }

    // -------- Internals --------
    void OpenInternal(bool showRig)
    {
        // CRITICAL: Ensure persistent bridges are connected to current scene UI
        if (BridgeManager.Instance == null)
        {
            Debug.LogWarning("[BoatPanelController] BridgeManager.Instance is null, creating it now");
            var bridgeManagerGO = new GameObject("BridgeManager");
            bridgeManagerGO.AddComponent<SaveSystem.BridgeManager>();
        }
        
        if (BridgeManager.Instance != null)
        {
            Debug.Log("[BoatPanelController] Ensuring persistent bridges are connected");
            BridgeManager.Instance.EnsureBridgesExist();
        }
        else
        {
            Debug.LogError("[BoatPanelController] Failed to create BridgeManager!");
        }

        // show panel
        panelRoot.SetActive(true);

        // default tab
        if (showRig) tabs?.ShowRigTab();
        else tabs?.ShowInventoryTab();

        // reset selection states in both tabs
        boatInventoryUI?.ClearSelection();
        rigInventoryUI?.ClearSelection();

        // pause & hide HUD
        if (pauseTimeOnOpen) Time.timeScale = 0f;

        var hud = gameplayUI ? gameplayUI : (GameManager.Instance ? GameManager.Instance.gameplayUI : null);
        if (hud) hud.SetActive(false);
    }

    bool WasBackPressedThisFrame()
    {
        // 1) Preferred: your bound action (e.g., UI/Cancel)
        if (backAction && backAction.action.WasPressedThisFrame()) return true;

        // 2) Fallbacks: common device checks (New Input System)
        var kb = Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame) return true;       // Esc (Android back also maps to Esc)

        var gp = Gamepad.current;
        if (gp != null)
        {
            // buttonEast = B (Xbox), Circle (PlayStation) � commonly used as Cancel
            if (gp.buttonEast.wasPressedThisFrame) return true;
            // Some players expect Start/Options to also close
            if (gp.startButton.wasPressedThisFrame) return true;
        }

        // (If you support others: e.g., Back button on some controllers maps to select/start variants.)

        return false;
    }
}

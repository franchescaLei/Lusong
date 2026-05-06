using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Controller for the Mayor intro panel that integrates with the existing Mayor quest system
/// This ensures the Mayor intro works properly when spawned by FirstRunOnboarding
/// </summary>
public class MayorIntroPanelController : MonoBehaviour
{
    [Header("References")]
    public Button leaveButton;
    public MayorIntroQuestStarter mayorQuestStarter;
    public MayorIntroGate mayorIntroGate;
    
    [Header("Debug")]
    public bool showDebugMessages = true;

    void Awake()
    {
        // Auto-find components if not assigned
        if (mayorQuestStarter == null)
            mayorQuestStarter = GetComponent<MayorIntroQuestStarter>();
        
        if (mayorIntroGate == null)
            mayorIntroGate = GetComponent<MayorIntroGate>();

        // Find leave button if not assigned
        if (leaveButton == null)
        {
            var buttons = GetComponentsInChildren<Button>(true);
            foreach (var button in buttons)
            {
                if (button.name.ToLower().Contains("leave") || 
                    button.name.ToLower().Contains("close") ||
                    button.name.ToLower().Contains("exit"))
                {
                    leaveButton = button;
                    break;
                }
            }
        }

        // Wire up leave button to close the panel
        if (leaveButton != null)
        {
            leaveButton.onClick.RemoveAllListeners();
            leaveButton.onClick.AddListener(OnLeaveClicked);
        }
    }

    void OnEnable()
    {
        if (showDebugMessages)
            Debug.Log("[MayorIntroPanelController] Mayor intro panel opened");

        // The MayorIntroQuestStarter and MayorIntroGate will handle the dialogue
        // and quest progression automatically when this panel is enabled
    }

    private void OnLeaveClicked()
    {
        // SFX: leave button clicked
        if (SoundEffectsManager.Instance != null)
            SoundEffectsManager.Instance.PlaySoundEffect("ClosePanel");

        if (showDebugMessages)
            Debug.Log("[MayorIntroPanelController] Leave button clicked - closing panel");

        // Close the panel and return to normal gameplay
        ClosePanel();
    }

    public void ClosePanel()
    {
        // Get GameManager
        var gm = GameManager.Instance;
        if (gm != null)
        {
            // Exit story mode to restore normal gameplay
            gm.ExitStoryMode();
            
            // Exit dock view to restore camera and boat controls
            gm.ExitDockView();
        }

        // Destroy this panel
        Destroy(gameObject);
    }

    /// <summary>
    /// Called by the Mayor quest system when intro is completed
    /// </summary>
    public void OnIntroCompleted()
    {
        if (showDebugMessages)
            Debug.Log("[MayorIntroPanelController] Mayor intro completed - closing panel");

        // Close the panel after a short delay to let the dialogue finish
        Invoke(nameof(ClosePanel), 1f);
    }
}

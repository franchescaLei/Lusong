using UnityEngine;
using SaveSystem;
using UnityEngine.UI;

/// Controls first-time intro flow for the Mayor panel.
/// - On first open: hides debt/pay UI, plays DB variant "FirstMeet" on the SAME SimpleDialogueUI.
/// - When player closes the panel (Leave), it marks intro as done.
/// - On later opens: shows debt/pay UI immediately (quest can proceed).
[DisallowMultipleComponent]
public class MayorIntroGate : MonoBehaviour
{
    [Header("State")]
    [Tooltip("PlayerPrefs key used to remember the Mayor intro was already shown.")]
    public string prefsKeyIntroDone = "MayorIntroDone";

    [Header("Existing components on this prefab")]
    public SimpleDialogueUI dialogueUI;   // assign the SimpleDialogueUI on this same prefab
    public Button leaveButton;            // your Leave button (from the DialogueBox)
    public MayorLoanPanel loanPanel;      // the debt/pay logic component (can be on the same prefab)
    public GameObject debtGroupRoot;      // parent that contains DebtAmount + Pay (so we can SetActive)

    [Header("Dialogue")]
    public string npcId = "Mayor";
    public string firstMeetVariantKey = "FirstMeet"; // matches your DB screenshot

    void Reset()
    {
        if (!dialogueUI) dialogueUI = GetComponent<SimpleDialogueUI>();
        if (!leaveButton)
        {
            // Best-effort search under this hierarchy
            var buttons = GetComponentsInChildren<Button>(true);
            foreach (var b in buttons) if (b.name.ToLower().Contains("leave")) { leaveButton = b; break; }
        }
    }

    void OnEnable()
    {
        // Keep Leave wired to mark intro as done
        if (leaveButton)
        {
            leaveButton.onClick.RemoveListener(OnLeave);
            leaveButton.onClick.AddListener(OnLeave);
        }

        bool introDone = NPCDataBridge.Instance ? NPCDataBridge.Instance.HasMetNPC(prefsKeyIntroDone) : PlayerPrefs.GetInt(prefsKeyIntroDone, 0) == 1;

        if (!introDone)
        {
            // Hide debt UI during FIRST meet
            if (debtGroupRoot) debtGroupRoot.SetActive(false);
            if (loanPanel) loanPanel.enabled = false;

            // Play the FirstMeet variant on the SAME dialogue UI box
            if (DialogueRunner.I && dialogueUI)
                DialogueRunner.I.StartDialogueByKey(npcId, firstMeetVariantKey, dialogueUI);
        }
        else
        {
            // Subsequent visits: show/enable the debt UI immediately
            if (debtGroupRoot) debtGroupRoot.SetActive(true);
            if (loanPanel) loanPanel.enabled = true;
        }
    }

    void OnDisable()
    {
        if (leaveButton) leaveButton.onClick.RemoveListener(OnLeave);
    }

    void OnLeave()
    {
        // The moment player closes the panel after that first chat, consider intro finished.
        if (PlayerPrefs.GetInt(prefsKeyIntroDone, 0) != 1)
        {
            if (NPCDataBridge.Instance)
                NPCDataBridge.Instance.MarkNPCAsMet(prefsKeyIntroDone);
            else
            {
                PlayerPrefs.SetInt(prefsKeyIntroDone, 1);
                PlayerPrefs.Save();
            }
        }
    }
}

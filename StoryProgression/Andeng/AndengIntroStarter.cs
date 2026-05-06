using UnityEngine;
using SaveSystem;

/// Plays Andeng's FirstMeet once. When ALL choices have been viewed:
///  - marks intro done,
///  - does NOT play any additional line (so the final visible line is the last reply),
///  - optionally closes the panel (off by default).
/// On later visits (after intro), you can optionally play a small-talk line.
[DisallowMultipleComponent]
public class AndengIntroStarter : MonoBehaviour
{
    [Header("References")]
    public SimpleDialogueUI dialogueUI;          // SimpleDialogueUI on this prefab

    [Header("Dialogue Keys")]
    public string npcId = "Andeng";
    public string firstMeetKey = "FirstMeet_Andeng";

    [Header("Later visits (after intro)")]
    [Tooltip("Optional one-liner on later visits (must exist in DB). Leave empty to skip.")]
    public string postMeetKey = ""; // e.g., "PostMeet_Generic_01"
    public bool sayPostMeetOnLaterVisits = true;

    [Header("Behavior")]
    [Tooltip("If ON, the panel closes right after the intro finishes (all options viewed).")]
    public bool closeAfterIntro = false;

    [Header("Persistence")]
    public string prefsIntroDoneKey = "AndengIntroDone";

    void Reset()
    {
        if (!dialogueUI) dialogueUI = GetComponent<SimpleDialogueUI>();
    }

    void OnEnable()
    {
        if (dialogueUI) dialogueUI.OnAllChoicesViewed += HandleAllChoicesViewed;

        bool done = NPCDataBridge.Instance ? NPCDataBridge.Instance.HasMetNPC(prefsIntroDoneKey) : PlayerPrefs.GetInt(prefsIntroDoneKey, 0) == 1;

        if (!done)
        {
            if (DialogueRunner.I && dialogueUI)
                DialogueRunner.I.StartDialogueByKey(npcId, firstMeetKey, dialogueUI);
        }
        else
        {
            // Later visits only: optionally play a one-liner
            if (sayPostMeetOnLaterVisits && !string.IsNullOrEmpty(postMeetKey) && DialogueRunner.I && dialogueUI)
                DialogueRunner.I.StartDialogueByKey(npcId, postMeetKey, dialogueUI);
        }
    }

    void OnDisable()
    {
        if (dialogueUI) dialogueUI.OnAllChoicesViewed -= HandleAllChoicesViewed;
    }

    // Fired by SimpleDialogueUI when ALL intro choices were viewed
    void HandleAllChoicesViewed()
    {
        // Mark intro done ONLY when all dialogue choices are viewed
        if (NPCDataBridge.Instance)
            NPCDataBridge.Instance.MarkNPCAsMet(prefsIntroDoneKey);
        else
        {
            PlayerPrefs.SetInt(prefsIntroDoneKey, 1);
            PlayerPrefs.Save();
        }


        // IMPORTANT: Do NOT start any new line here.
        // This ensures the final visible line is the last reply of the last chosen option.

        if (closeAfterIntro)
        {
            var proxy = GetComponent<NpcPanelCloseProxy>();
            if (proxy) proxy.CloseSelf();
            else Destroy(gameObject);
            return;
        }

        // If not closing, just leave the panel as-is (user can press Leave).
        // No extra dialogue is triggered here by design.
    }
}

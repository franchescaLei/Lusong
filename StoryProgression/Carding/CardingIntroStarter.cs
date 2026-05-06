using UnityEngine;
using SaveSystem;

/// Plays Mang Carding's FirstMeet once. No shop auto-open.
/// After all options are viewed, marks intro done. Later visits can say a one-liner.
[DisallowMultipleComponent]
public class CardingIntroStarter : MonoBehaviour
{
    [Header("References")]
    public SimpleDialogueUI dialogueUI;          // SimpleDialogueUI on this prefab

    [Header("Dialogue Keys")]
    public string npcId = "Carding";             // use this id in your DB
    public string firstMeetKey = "FirstMeet_Carding";

    [Header("Later visits (after intro)")]
    [Tooltip("Optional one-liner on later visits (must exist in DB). Leave empty to skip.")]
    public string postMeetKey = "Carding_Generic_01";
    public bool sayPostMeetOnLaterVisits = true;

    [Header("Behavior")]
    [Tooltip("If ON, the panel closes right after the intro finishes.")]
    public bool closeAfterIntro = false;

    [Header("Persistence")]
    public string prefsIntroDoneKey = "CardingIntroDone";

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
            if (sayPostMeetOnLaterVisits && !string.IsNullOrEmpty(postMeetKey) && DialogueRunner.I && dialogueUI)
                DialogueRunner.I.StartDialogueByKey(npcId, postMeetKey, dialogueUI);
        }
    }

    void OnDisable()
    {
        if (dialogueUI) dialogueUI.OnAllChoicesViewed -= HandleAllChoicesViewed;
    }

    void HandleAllChoicesViewed()
    {
        if (NPCDataBridge.Instance)
            NPCDataBridge.Instance.MarkNPCAsMet(prefsIntroDoneKey);
        else
        {
            PlayerPrefs.SetInt(prefsIntroDoneKey, 1);
            PlayerPrefs.Save();
        }


        if (closeAfterIntro)
        {
            var proxy = GetComponent<NpcPanelCloseProxy>();
            if (proxy) proxy.CloseSelf();
            else Destroy(gameObject);
        }
        // Otherwise: leave panel open; SimpleDialogueUI already hid Next/options when exhausted.
    }
}

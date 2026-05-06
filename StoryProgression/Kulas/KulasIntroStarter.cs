using UnityEngine;
using SaveSystem;

/// Plays Kulas' FirstMeet once. When ALL options are viewed it marks the intro done.
/// It does NOT auto-close or auto-open any shop (keeps behavior consistent with Andeng).
/// On later visits, you can optionally have him say a short one-liner (postMeetKey).
[DisallowMultipleComponent]
public class KulasIntroStarter : MonoBehaviour
{
    [Header("References")]
    public SimpleDialogueUI dialogueUI;          // SimpleDialogueUI on this prefab

    [Header("Dialogue Keys")]
    public string npcId = "Kulas";               // or "MangKulas" if you prefer
    public string firstMeetKey = "FirstMeet_Kulas";

    [Header("Later visits (after intro)")]
    [Tooltip("Optional one-liner on later visits (must exist in DB). Leave empty to skip.")]
    public string postMeetKey = "Kulas_Generic_01";
    public bool sayPostMeetOnLaterVisits = true;

    [Header("Behavior")]
    [Tooltip("If ON, closes the panel right after the intro (off by default).")]
    public bool closeAfterIntro = false;

    [Header("Persistence")]
    public string prefsIntroDoneKey = "KulasIntroDone";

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
        // else: leave panel open; SimpleDialogueUI will already hide Next/options when exhausted.
    }
}

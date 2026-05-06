using UnityEngine;
using SaveSystem;

/// Gates the Apo Daluyong intro. Only shows the intro if the player hasn't met them yet.
/// After intro, the quest system takes over.
[DisallowMultipleComponent]
public class ApoDaluyongIntroGate : MonoBehaviour
{
    [Header("References")]
    public SimpleDialogueUI dialogueUI;
    public GameObject questGroupRoot; // parent of quest UI elements

    [Header("Dialogue")]
    public string npcId = "ApoDaluyong";
    public string firstMeetKey = "FirstMeet_ApoDaluyong";

    [Header("Persistence")]
    public string prefsKeyIntroDone = "ApoDaluyongIntroDone";

    void Awake()
    {
        // Hide quest UI initially
        if (questGroupRoot) questGroupRoot.SetActive(false);
    }

    void OnEnable()
    {
        bool introDone = NPCDataBridge.Instance ? 
            NPCDataBridge.Instance.HasMetNPC(prefsKeyIntroDone) : 
            PlayerPrefs.GetInt(prefsKeyIntroDone, 0) == 1;

        if (!introDone)
        {
            // Show intro dialogue
            if (DialogueRunner.I && dialogueUI)
                DialogueRunner.I.StartDialogueByKey(npcId, firstMeetKey, dialogueUI);
        }
        else
        {
            // Intro already done, show quest UI
            if (questGroupRoot) questGroupRoot.SetActive(true);
        }
    }
}

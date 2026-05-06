using UnityEngine;
using UnityEngine.UI;
using SaveSystem;

[DefaultExecutionOrder(-200)]   // << ensure this runs before panels
[DisallowMultipleComponent]
public class KylaIntroGate1 : MonoBehaviour
{
    [Header("State")]
    public string prefsKeyIntroDone = "KylaIntroDone";

    [Header("Dialogue (existing on this prefab)")]
    public SimpleDialogueUI dialogueUI;
    public Button leaveButton;

    [Header("Keys")]
    public string npcId = "Kyla";
    public string firstMeetVariantKey = "FirstMeet_Kyla";

    [Header("Quest UI toggling")]
    public GameObject questGroupRoot;

    void Reset()
    {
        if (!dialogueUI) dialogueUI = GetComponent<SimpleDialogueUI>();
        if (!leaveButton)
        {
            var buttons = GetComponentsInChildren<Button>(true);
            foreach (var b in buttons) if (b.name.ToLower().Contains("leave")) { leaveButton = b; break; }
        }
    }
    // Add this field near other serialized fields
    [Header("Always-on during Intro (optional)")]
    public GameObject[] introAlwaysOn;

    // In Awake(), after computing introDone:
    void Awake()
    {
        bool introDone = NPCDataBridge.Instance ? NPCDataBridge.Instance.HasMetNPC(prefsKeyIntroDone) : PlayerPrefs.GetInt(prefsKeyIntroDone, 0) == 1;
        if (questGroupRoot) questGroupRoot.SetActive(introDone);

        // NEW: keep specific UI (e.g., Next button/footer) alive during intro
        if (!introDone && introAlwaysOn != null)
        {
            for (int i = 0; i < introAlwaysOn.Length; i++)
                if (introAlwaysOn[i]) introAlwaysOn[i].SetActive(true);
        }
    }

    void OnEnable()
    {
        bool introDone = NPCDataBridge.Instance ? NPCDataBridge.Instance.HasMetNPC(prefsKeyIntroDone) : PlayerPrefs.GetInt(prefsKeyIntroDone, 0) == 1;

        if (!introDone)
        {
            // Quest group is already OFF from Awake(); just start intro
            if (DialogueRunner.I && dialogueUI)
                DialogueRunner.I.StartDialogueByKey(npcId, firstMeetVariantKey, dialogueUI);
        }
        // else: quest group already ON from Awake()
    }
}

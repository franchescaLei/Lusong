using UnityEngine;
using SaveSystem;

/// Starts Kyla's quest right after the intro choices were all viewed once.
/// Also marks the intro as done so it never plays again.
[DisallowMultipleComponent]
public class KylaIntroQuestStarter1 : MonoBehaviour
{
    [Header("References (same prefab)")]
    public SimpleDialogueUI dialogueUI;      // must fire OnAllChoicesViewed
    public KylaIntroGate1 gate;               // same prefab

    [Header("Quest")]
    public string questId = "ReefOfBrokenGlass";
    public int startStage = 1;

    [Header("Persistence")]
    public string prefsKeyIntroDone = "KylaIntroDone";

    void Reset()
    {
        if (!dialogueUI) dialogueUI = GetComponent<SimpleDialogueUI>();
        if (!gate) gate = GetComponent<KylaIntroGate1>();
    }

    void OnEnable()
    {
        if (dialogueUI) dialogueUI.OnAllChoicesViewed += HandleAllViewed;
    }

    void OnDisable()
    {
        if (dialogueUI) dialogueUI.OnAllChoicesViewed -= HandleAllViewed;
    }

    void HandleAllViewed()
    {
        // 1) Persist intro done
        if (NPCDataBridge.Instance)
            NPCDataBridge.Instance.MarkNPCAsMet(prefsKeyIntroDone);
        else
        {
            PlayerPrefs.SetInt(prefsKeyIntroDone, 1);
            PlayerPrefs.Save();
        }

        // 2) Start quest at stage 1
        var qm = QuestManager.Instance;
        if (qm != null && !string.IsNullOrEmpty(questId))
            qm.SetStage(questId, startStage);

        // 3) Immediately reveal Kyla's quest group (next time this panel opens)
        if (gate && gate.questGroupRoot) gate.questGroupRoot.SetActive(true);

        // 4) Optional: you can kick a "QuestEarly" line here if you want:
        // if (DialogueRunner.I && dialogueUI) DialogueRunner.I.StartDialogueByKey("Kyla", "QuestEarly", dialogueUI);
    }
}

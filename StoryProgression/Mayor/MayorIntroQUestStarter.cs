using UnityEngine;
using SaveSystem;

[DisallowMultipleComponent]
public class MayorIntroQuestStarter : MonoBehaviour
{
    [Header("References")]
    public SimpleDialogueUI dialogueUI;      // SimpleDialogueUI on this prefab
    public MayorLoanPanel loanPanel;         // Pay/Debt logic
    public GameObject debtGroupRoot;         // parent of Pay + Remaining
    public MayorPostDebtChatter postDebtChatter; // ← NEW (optional)

    [Header("Dialogue Keys")]
    public string npcId = "Mayor";
    public string firstMeetVariantKey = "FirstMeet"; // intro block (with options)
    public string greetDebtKey = "DebtEarly";        // greeting when debt > 0

    [Header("Quest Gate")]
    public string questId = "DebtsBeneathTheTide";
    public int startStage = 1; // stage that marks intro done

    [Header("Fallback Flag (if quest not present)")]
    public string prefsKeyIntroDone = "MayorIntroDone";

    [Header("Behavior")]
    public bool hideDebtUntilAllViewed = true;

    void Reset()
    {
        if (!dialogueUI) dialogueUI = GetComponent<SimpleDialogueUI>();
        if (!loanPanel) loanPanel = GetComponent<MayorLoanPanel>();
        if (!postDebtChatter) postDebtChatter = GetComponent<MayorPostDebtChatter>();
    }

    void OnEnable()
    {
        if (dialogueUI) dialogueUI.OnAllChoicesViewed += HandleAllViewed;

        bool introAlreadyDone = IntroAlreadyCompleted();

        if (!introAlreadyDone)
        {
            if (hideDebtUntilAllViewed)
            {
                if (debtGroupRoot) debtGroupRoot.SetActive(false);
                if (loanPanel) loanPanel.enabled = false;
            }
            if (DialogueRunner.I && dialogueUI)
                DialogueRunner.I.StartDialogueByKey(npcId, firstMeetVariantKey, dialogueUI);
        }
        else
        {
            if (debtGroupRoot) debtGroupRoot.SetActive(true);
            if (loanPanel) loanPanel.enabled = true;

            int remain = GetRemainingDebt();
            if (DialogueRunner.I && dialogueUI)
            {
                if (remain > 0)
                {
                    // still owes → normal debt greeting
                    DialogueRunner.I.StartDialogueByKey(npcId, greetDebtKey, dialogueUI);
                }
                else
                {
                    // DEBT CLEARED → use post-debt chatter (random)
                    if (postDebtChatter) postDebtChatter.PlayRandomOneLiner(dialogueUI);
                    else
                    {
                        // fallback: pick a fixed "DebtCleared" if you like, or do nothing
                        DialogueRunner.I.StartDialogueByKey(npcId, "DebtCleared", dialogueUI);
                    }
                }
            }
        }
    }

    void OnDisable()
    {
        if (dialogueUI) dialogueUI.OnAllChoicesViewed -= HandleAllViewed;
    }

    // Fired after the player has viewed ALL FirstMeet options
    void HandleAllViewed()
    {
        MarkIntroCompleted();

        var qm = QuestManager.Instance;
        if (qm != null && !string.IsNullOrEmpty(questId))
            qm.SetStage(questId, startStage);

        if (debtGroupRoot) debtGroupRoot.SetActive(true);
        if (loanPanel) loanPanel.enabled = true;

        if (DialogueRunner.I && dialogueUI)
        {
            int remain = GetRemainingDebt();
            if (remain > 0)
            {
                DialogueRunner.I.StartDialogueByKey(npcId, "DebtEarly", dialogueUI);
            }
            else
            {
                if (postDebtChatter) postDebtChatter.PlayRandomOneLiner(dialogueUI);
                else DialogueRunner.I.StartDialogueByKey(npcId, "DebtCleared", dialogueUI);
            }
        }
    }

    // ---------- helpers ----------
    bool IntroAlreadyCompleted()
    {
        var qm = QuestManager.Instance;
        if (qm != null && !string.IsNullOrEmpty(questId))
            return qm.GetStage(questId) >= startStage;

        return NPCDataBridge.Instance ? NPCDataBridge.Instance.HasMetNPC(prefsKeyIntroDone) : QuestProgressTracker.GetBool(prefsKeyIntroDone, false);
    }

    void MarkIntroCompleted()
    {
        var qm = QuestManager.Instance;
        if (qm == null || string.IsNullOrEmpty(questId))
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

    int GetRemainingDebt()
    {
        const string debtKey = "MayorLoanDebtRemaining";
        const int totalDebt = 3000;
        return Mathf.Max(0, PlayerPrefs.GetInt(debtKey, totalDebt));
    }
}

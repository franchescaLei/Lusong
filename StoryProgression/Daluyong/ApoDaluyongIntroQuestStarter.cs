using UnityEngine;
using SaveSystem;

/// Starts the Apo Daluyong quest after all intro choices are viewed; never restarts after clear.
/// On clear, pushes stage and switches to post-quest chatter forever.
[DisallowMultipleComponent]
public class ApoDaluyongIntroQuestStarter : MonoBehaviour
{
    [Header("References")]
    public SimpleDialogueUI dialogueUI;            // SimpleDialogueUI on this prefab
    public ApoDaluyongDonatePanel donatePanel;      // Donation logic
    public GameObject questGroupRoot;              // parent of quest UI
    public ApoDaluyongPostQuestChatter postQuestChatter; // ← NEW (optional)

    [Header("Dialogue Keys")]
    public string npcId = "ApoDaluyong";
    public string firstMeetVariantKey = "FirstMeet"; // intro block (with options)
    public string greetQuestKey = "Quest_Greet";      // greeting when quest ongoing

    [Header("Quest Gate")]
    public string questId = "SongsOfTheNight";
    public int startStage = 1; // stage that marks intro done
    public int clearedStage = 4; // stage that marks quest cleared

    [Header("Fallback Flag (if quest not present)")]
    public string prefsKeyIntroDone = "ApoDaluyongIntroDone";

    [Header("Behavior")]
    public bool hideQuestUntilAllViewed = true;

    void Reset()
    {
        if (!dialogueUI) dialogueUI = GetComponent<SimpleDialogueUI>();
        if (!donatePanel) donatePanel = GetComponent<ApoDaluyongDonatePanel>();
        if (!postQuestChatter) postQuestChatter = GetComponent<ApoDaluyongPostQuestChatter>();
    }

    void OnEnable()
    {
        if (dialogueUI) dialogueUI.OnAllChoicesViewed += HandleAllViewed;

        bool introAlreadyDone = IntroAlreadyCompleted();

        if (!introAlreadyDone)
        {
            if (hideQuestUntilAllViewed)
            {
                if (questGroupRoot) questGroupRoot.SetActive(false);
                if (donatePanel) donatePanel.enabled = false;
            }
            if (DialogueRunner.I && dialogueUI)
                DialogueRunner.I.StartDialogueByKey(npcId, firstMeetVariantKey, dialogueUI);
        }
        else
        {
            if (questGroupRoot) questGroupRoot.SetActive(true);
            if (donatePanel) donatePanel.enabled = true;

            bool cleared = IsCleared();
            if (DialogueRunner.I && dialogueUI)
            {
                if (!cleared)
                {
                    // quest ongoing → normal quest greeting
                    DialogueRunner.I.StartDialogueByKey(npcId, greetQuestKey, dialogueUI);
                }
                else
                {
                    // QUEST CLEARED → use post-quest chatter (random)
                    if (postQuestChatter) postQuestChatter.PlayRandomOneLiner(dialogueUI);
                    else
                    {
                        // fallback: pick a fixed "PostQuest_Generic_01" if you like, or do nothing
                        DialogueRunner.I.StartDialogueByKey(npcId, "PostQuest_Generic_01", dialogueUI);
                    }
                }
            }
        }
    }

    void OnDisable()
    {
        if (dialogueUI) dialogueUI.OnAllChoicesViewed -= HandleAllViewed;
    }

    bool IntroAlreadyCompleted()
    {
        var qm = QuestManager.Instance;
        if (qm != null && !string.IsNullOrEmpty(questId))
            return qm.GetStage(questId) >= startStage;

        return NPCDataBridge.Instance ? NPCDataBridge.Instance.HasMetNPC(prefsKeyIntroDone) : PlayerPrefs.GetInt(prefsKeyIntroDone, 0) == 1;
    }

    bool IsCleared()
    {
        if (donatePanel && donatePanel.IsCleared()) return true;

        var qm = QuestManager.Instance;
        if (qm != null && !string.IsNullOrEmpty(questId))
            return qm.GetStage(questId) >= clearedStage;

        return false;
    }

    // Fired after the player has viewed ALL FirstMeet options
    void HandleAllViewed()
    {
        MarkIntroCompleted();

        var qm = QuestManager.Instance;
        if (qm != null && !string.IsNullOrEmpty(questId))
            qm.SetStage(questId, startStage);

        if (questGroupRoot) questGroupRoot.SetActive(true);
        if (donatePanel) donatePanel.enabled = true;

        if (DialogueRunner.I && dialogueUI)
        {
            bool cleared = IsCleared();
            if (!cleared)
            {
                DialogueRunner.I.StartDialogueByKey(npcId, "Quest_Greet", dialogueUI);
            }
            else
            {
                if (postQuestChatter) postQuestChatter.PlayRandomOneLiner(dialogueUI);
                else DialogueRunner.I.StartDialogueByKey(npcId, "PostQuest_Generic_01", dialogueUI);
            }
        }
    }

    // Called by DonatePanel when finished
    public void OnQuestCleared()
    {
        Debug.Log("[ApoDaluyongIntroQuestStarter] Quest cleared! Showing reward panel...");
        
        var qm = QuestManager.Instance;
        if (qm != null && !string.IsNullOrEmpty(questId))
        {
            Debug.Log($"[ApoDaluyongIntroQuestStarter] Setting quest {questId} to stage {clearedStage}");
            qm.SetStage(questId, clearedStage);
        }

        // Show reward panel first, then post-quest chatter will happen after reward is accepted
        var questReward = GetComponent<ApoDaluyongQuestReward>();
        if (questReward)
        {
            Debug.Log("[ApoDaluyongIntroQuestStarter] Found ApoDaluyongQuestReward, calling ShowReward()");
            questReward.ShowReward();
        }
        else
        {
            Debug.LogWarning("[ApoDaluyongIntroQuestStarter] No ApoDaluyongQuestReward component found!");
            // Fallback: show post-quest chatter immediately if no reward system
            if (postQuestChatter) postQuestChatter.PlayRandomOneLiner(dialogueUI);
            else DialogueRunner.I.StartDialogueByKey(npcId, "PostQuest_Generic_01", dialogueUI);
        }
    }

    // ---------- helpers ----------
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
}

using UnityEngine;
using UnityEngine.UI;
using SaveSystem;

/// <summary>
/// Main controller for Kyla's intro and quest flow.
/// Manages the complete flow: Intro → Quest → Shop
/// </summary>
[DisallowMultipleComponent]
public class KylaIntroQuestController : MonoBehaviour
{
    [Header("State Keys")]
    public string prefsKeyIntroDone = "KylaIntroDone";
    public string prefsKeyQuestCompleted = "KylaQuestCompleted";
    
    [Header("Quest System")]
    public string questId = "ReefOfBrokenGlass";
    public int questStartStage = 1;
    public int questCompletedStage = 4;
    
    [Header("UI References")]
    public SimpleDialogueUI dialogueUI;
    public GameObject questGroupRoot;
    
    [Header("Dialogue Keys")]
    public string npcId = "Kyla";
    public string firstMeetKey = "FirstMeet_Kyla";
    public string questGreetKey = "QuestEarly";
    public string questCompletedKey = "QuestCompleted";
    
    [Header("Debug")]
    public bool showDebugMessages = true;

    private bool introDone;
    private bool questCompleted;

    void Awake()
    {
        // Auto-find references if not assigned
        if (!dialogueUI) dialogueUI = GetComponent<SimpleDialogueUI>();
    }

    void OnEnable()
    {
        // Wire up events
        if (dialogueUI) dialogueUI.OnAllChoicesViewed += HandleAllChoicesViewed;
        
        // Check current state
        CheckCurrentState();
        
        // Set up UI based on state
        SetupUI();
    }

    void OnDisable()
    {
        // Unwire events
        if (dialogueUI) dialogueUI.OnAllChoicesViewed -= HandleAllChoicesViewed;
    }

    void CheckCurrentState()
    {
        // Check if intro is done
        introDone = NPCDataBridge.Instance ? 
            NPCDataBridge.Instance.HasMetNPC(prefsKeyIntroDone) : 
            QuestProgressTracker.GetBool(prefsKeyIntroDone, false);
        
        // Check if quest is completed
        questCompleted = QuestProgressTracker.GetBool(prefsKeyQuestCompleted, false);
        
        // Also check quest stage for completion
        if (!questCompleted && QuestManager.Instance != null)
        {
            int questStage = QuestManager.Instance.GetStage(questId);
            questCompleted = questStage >= questCompletedStage;
        }

        if (showDebugMessages)
        {
            Debug.Log($"[KylaIntroQuestController] State - Intro Done: {introDone}, Quest Completed: {questCompleted}");
        }
    }

    void SetupUI()
    {
        if (questGroupRoot)
        {
            // Show quest group only if intro is done
            questGroupRoot.SetActive(introDone);
        }

        if (!introDone)
        {
            // First time meeting - play intro dialogue
            if (DialogueRunner.I && dialogueUI)
            {
                DialogueRunner.I.StartDialogueByKey(npcId, firstMeetKey, dialogueUI);
            }
        }
        else if (questCompleted)
        {
            // Quest completed - play completion dialogue
            if (DialogueRunner.I && dialogueUI)
            {
                DialogueRunner.I.StartDialogueByKey(npcId, questCompletedKey, dialogueUI);
            }
        }
        else
        {
            // Intro done but quest not completed - play quest greeting
            if (DialogueRunner.I && dialogueUI)
            {
                DialogueRunner.I.StartDialogueByKey(npcId, questGreetKey, dialogueUI);
            }
        }
    }

    void HandleAllChoicesViewed()
    {
        if (showDebugMessages)
        {
            Debug.Log("[KylaIntroQuestController] OnAllChoicesViewed event fired!");
            Debug.Log($"[KylaIntroQuestController] Current introDone state: {introDone}");
            Debug.Log($"[KylaIntroQuestController] DialogueUI AllChoicesSeen(): {dialogueUI?.AllChoicesSeen()}");
        }

        // Only mark intro as done if we haven't already done so AND choices were actually presented
        if (!introDone && dialogueUI && dialogueUI.AllChoicesSeen())
        {
            if (showDebugMessages)
                Debug.Log("[KylaIntroQuestController] Marking intro as completed - all choices were actually viewed");

            // Mark intro as done
            MarkIntroCompleted();
            
            // Start the quest
            StartQuest();
            
            // Show quest group
            if (questGroupRoot) questGroupRoot.SetActive(true);
            
            // Play quest greeting
            if (DialogueRunner.I && dialogueUI)
            {
                DialogueRunner.I.StartDialogueByKey(npcId, questGreetKey, dialogueUI);
            }
        }
        else if (!introDone)
        {
            if (showDebugMessages)
                Debug.Log("[KylaIntroQuestController] NOT marking intro as completed - no choices were actually presented/viewed");
        }
    }

    void MarkIntroCompleted()
    {
        if (NPCDataBridge.Instance)
        {
            NPCDataBridge.Instance.MarkNPCAsMet(prefsKeyIntroDone);
        }
        else
        {
            QuestProgressTracker.SetBool(prefsKeyIntroDone, true);
        }
        
        introDone = true;
        
        if (showDebugMessages)
            Debug.Log("[KylaIntroQuestController] Intro marked as completed");
    }

    void StartQuest()
    {
        if (QuestManager.Instance != null && !string.IsNullOrEmpty(questId))
        {
            QuestManager.Instance.SetStage(questId, questStartStage);
            
            if (showDebugMessages)
                Debug.Log($"[KylaIntroQuestController] Started quest {questId} at stage {questStartStage}");
        }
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
    /// Called by quest system when quest is completed
    /// </summary>
    public void OnQuestCompleted()
    {
        if (showDebugMessages)
            Debug.Log("[KylaIntroQuestController] Quest completed!");

        // Mark quest as completed
        if (NPCDataBridge.Instance)
        {
            NPCDataBridge.Instance.MarkNPCAsMet(prefsKeyQuestCompleted);
        }
        else
        {
            QuestProgressTracker.SetBool(prefsKeyQuestCompleted, true);
        }
        
        questCompleted = true;
        
        // Set quest stage to completed
        if (QuestManager.Instance != null && !string.IsNullOrEmpty(questId))
        {
            QuestManager.Instance.SetStage(questId, questCompletedStage);
        }
    }

    /// <summary>
    /// Check if the quest is completed
    /// </summary>
    public bool IsQuestCompleted()
    {
        return questCompleted;
    }

    /// <summary>
    /// Check if intro is done
    /// </summary>
    public bool IsIntroDone()
    {
        return introDone;
    }
}

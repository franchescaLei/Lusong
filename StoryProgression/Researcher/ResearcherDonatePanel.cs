using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// Handles the "Donate 10 Mutant Fish" flow for the Researcher.
/// Persists remaining & cleared flags; prevents re-arming after completion.
[DisallowMultipleComponent]
public class ResearcherDonatePanel : MonoBehaviour
{
    [Header("Goal")]
    public int totalNeeded = 10;
    public string prefsKeyRemaining = "ResearcherMutantsRemaining";
    public string prefsKeyCleared = "ResearcherQuestCleared"; // 1 when fully donated

    [Header("UI")]
    public TMP_Text remainingLabel;     // shows Remaining
    public Button giveButton;           // "Give"
    public GameObject questGroupRoot;   // group to hide/show (NEVER the prefab root)

    [Header("Dialogue / One-liners")]
    public SimpleDialogueUI dialogueUI; // optional
    public ShopOneLinerUI oneLinerUI;   // preferred for short lines
    public string npcId = "Researcher";

    [Header("Notify Starter On Clear")]
    public ResearcherIntroQuestStarter starter;

    // ===== Helpers =====
    public bool IsCleared() => QuestProgressTracker.GetBool(prefsKeyCleared, false);

    public int Remaining()
    {
        if (IsCleared()) return 0;
        return Mathf.Max(0, QuestProgressTracker.GetInt(prefsKeyRemaining, totalNeeded));
    }

    void SetRemaining(int v)
    {
        v = Mathf.Max(0, v);
        QuestProgressTracker.SetInt(prefsKeyRemaining, v);
        if (v == 0)
        {
            QuestProgressTracker.SetBool(prefsKeyCleared, true);
        }
    }

    void EnsureRemainingInitialized()
    {
        if (IsCleared()) return; // never recreate once cleared
        if (QuestProgressTracker.GetInt(prefsKeyRemaining, -1) == -1)
            QuestProgressTracker.SetInt(prefsKeyRemaining, totalNeeded);
    }

    void Reset()
    {
        if (!dialogueUI) dialogueUI = GetComponent<SimpleDialogueUI>();
        if (!oneLinerUI) oneLinerUI = GetComponent<ShopOneLinerUI>();
        if (!starter) starter = GetComponent<ResearcherIntroQuestStarter>();
    }

    void OnEnable()
    {
        // Safety: do not let questGroupRoot point to the prefab root
        if (questGroupRoot == gameObject)
        {
            Debug.LogError("[ResearcherDonatePanel] questGroupRoot points to prefab root. Assign the QuestGroup child.");
            questGroupRoot = null;
        }

        if (IsCleared())
        {
            // Quest is cleared - just return, don't disable anything
            return;
        }

        EnsureRemainingInitialized();
        RefreshAll();

        if (giveButton)
        {
            giveButton.onClick.RemoveAllListeners();
            giveButton.onClick.AddListener(OnGive);
        }

        // Optional greet while ongoing
        if (DialogueRunner.I && dialogueUI && Remaining() > 0)
            DialogueRunner.I.StartDialogueByKey(npcId, "Quest_Greet", dialogueUI);
    }

    void OnDisable()
    {
        if (giveButton) giveButton.onClick.RemoveAllListeners();
    }

    public void RefreshAll()
    {
        var r = Remaining();
        if (remainingLabel) remainingLabel.text = r.ToString();
        if (giveButton) giveButton.interactable = r > 0;
    }

    void OnGive()
    {
        if (IsCleared())
        {
            oneLinerUI?.ShowKey("Quest_AlreadyComplete");
            return;
        }

        int remain = Remaining();
        if (remain <= 0)
        {
            oneLinerUI?.ShowKey("Quest_AlreadyComplete");
            return;
        }

        // Scan inventory for mutant fish
        var inv = InventoryManager.I;
        if (inv == null || inv.items == null)
        {
            oneLinerUI?.ShowKey("Quest_NoInventory");
            return;
        }

        var snapshot = new List<InventoryItem>(inv.items);
        var toRemove = new List<int>();
        int available = 0;

        foreach (var it in snapshot)
        {
            if (it?.data is FishData fd && fd.isMutant)
            {
                available++;
                toRemove.Add(it.gridId);
            }
        }

        if (available <= 0)
        {
            if (oneLinerUI) oneLinerUI.ShowKey("Quest_None");
            else if (DialogueRunner.I && dialogueUI) DialogueRunner.I.StartDialogueByKey(npcId, "Quest_None", dialogueUI);
            return;
        }

        int donateCount = Mathf.Min(remain, available);
        for (int i = 0; i < donateCount && i < toRemove.Count; i++)
            inv.RemoveByGridId(toRemove[i]);

        remain -= donateCount;
        SetRemaining(remain);
        RefreshAll();

        if (remain <= 0)
        {
            // Completed - show reward panel instead of dialogue
            Debug.Log("[ResearcherDonatePanel] Quest completed! Calling starter.OnQuestCleared()");
            if (starter) 
            {
                starter.OnQuestCleared();
            }
            else
            {
                Debug.LogError("[ResearcherDonatePanel] starter is not assigned!");
            }
        }
        else
        {
            if (donateCount > 0)
            {
                if (oneLinerUI) oneLinerUI.ShowKey("Quest_Partial");
                else if (DialogueRunner.I && dialogueUI) DialogueRunner.I.StartDialogueByKey(npcId, "Quest_Partial", dialogueUI);
            }
            else
            {
                if (oneLinerUI) oneLinerUI.ShowKey("Quest_None");
                else if (DialogueRunner.I && dialogueUI) DialogueRunner.I.StartDialogueByKey(npcId, "Quest_None", dialogueUI);
            }
        }
    }
}

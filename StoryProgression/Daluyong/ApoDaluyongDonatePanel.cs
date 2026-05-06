using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// Handles the "Donate 5 Night Fish" flow for Apo Daluyong.
/// Persists remaining & cleared flags; prevents re-arming after completion.
[DisallowMultipleComponent]
public class ApoDaluyongDonatePanel : MonoBehaviour
{
    [Header("Goal")]
    public int totalNeeded = 5;
    public string prefsKeyRemaining = "ApoDaluyongNightFishRemaining";
    public string prefsKeyCleared = "ApoDaluyongQuestCleared"; // 1 when fully donated

    [Header("UI")]
    public TMP_Text remainingLabel;     // shows Remaining
    public Button giveButton;           // "Give"
    public GameObject questGroupRoot;   // group to hide/show (NEVER the prefab root)

    [Header("Dialogue / One-liners")]
    public SimpleDialogueUI dialogueUI; // optional
    public ShopOneLinerUI oneLinerUI;   // preferred for short lines
    public string npcId = "ApoDaluyong";

    [Header("Notify Starter On Clear")]
    public ApoDaluyongIntroQuestStarter starter;

    [Header("Database References")]
    public TrashDatabase trashDatabase; // drag your TrashDatabase asset here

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
        if (!starter) starter = GetComponent<ApoDaluyongIntroQuestStarter>();
    }

    void OnEnable()
    {
        EnsureRemainingInitialized();
        RefreshAll();

        if (giveButton) giveButton.onClick.AddListener(OnGiveClicked);
    }

    void OnDisable()
    {
        if (giveButton) giveButton.onClick.RemoveListener(OnGiveClicked);
    }

    void RefreshAll()
    {
        int remain = Remaining();
        if (remainingLabel) remainingLabel.text = $"{remain}";
        if (giveButton) giveButton.interactable = remain > 0;
    }

    void OnGiveClicked()
    {
        int remain = Remaining();
        if (remain <= 0) return;

        var inv = InventoryManager.I;
        if (inv == null)
        {
            Debug.LogError("[ApoDaluyongDonatePanel] InventoryManager.I is null!");
            return;
        }

        var snapshot = new List<InventoryItem>(inv.items);
        var toRemove = new List<int>();
        int available = 0;

        foreach (var it in snapshot)
        {
            if (it?.data is FishData fd && IsNightFish(fd))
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
            Debug.Log("[ApoDaluyongDonatePanel] Quest completed! Calling starter.OnQuestCleared()");
            if (starter) 
            {
                starter.OnQuestCleared();
            }
            else
            {
                Debug.LogError("[ApoDaluyongDonatePanel] starter is not assigned!");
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

    bool IsNightFish(FishData fish)
    {
        if (!fish) return false;
        
        // Check if it's actually a fish (not trash) and available at night
        // Must have a fishName, be available at night, and NOT be in trash database
        bool hasName = !string.IsNullOrEmpty(fish.fishName);
        bool isNightAvailable = fish.availableNight;
        bool isNotTrash = trashDatabase == null || !trashDatabase.Contains(fish);
        
        return hasName && isNightAvailable && isNotTrash;
    }
}

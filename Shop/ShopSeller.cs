using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

[System.Serializable] public class IntEvent : UnityEvent<int> { }
[System.Serializable] public class StringEvent : UnityEvent<string> { }

public class ShopSeller : MonoBehaviour
{
    [Header("Config")]
    public ShopType shopType = ShopType.GoodFishmonger;

    [Header("Databases")]
    public FishDatabase fishDatabase;   // optional
    public TrashDatabase trashDatabase; // REQUIRED to recognize trash

    [Header("UI (wire in Inspector)")]
    public InventoryUI inventoryUI;
    public Button sellSelectedButton;
    public Button sellAllButton;

    [Header("Dialogue DB hookup")]
    public bool useDialogueDB = true;
    public string shopNpcId = "GoodFishmonger"; // set per prefab: GoodFishmonger / BadFishmonger / NGO

    [Header("Feedback hooks (optional)")]
    public StringEvent onToast;
    public IntEvent onKarmaDelta;
    public IntEvent onPollutionDelta;
    public IntEvent onCoinsDelta;
    public IntEvent onCoinsTotal;

    [Header("Optional view refresher")]
    public NGOShopInventoryHydrator rehydrator;
    [Header("Local one-liner (optional)")]
    public ShopOneLinerUI oneLinerUI; // drag the component from this prefab

    PlayerCoinsManager Coins => PlayerCoinsManager.Instance;

    void Awake()
    {
        if (sellSelectedButton) sellSelectedButton.onClick.AddListener(SellSelected);
        if (sellAllButton) sellAllButton.onClick.AddListener(SellAllEligible);
    }

    // -------- SELL ONE --------
    public void SellSelected()
    {
        if (!inventoryUI) { onToast?.Invoke("No InventoryUI wired."); return; }

        int selectedId = GetSelectedGridId(inventoryUI);
        if (selectedId < 0) { onToast?.Invoke("Select an item first."); return; }

        var it = InventoryManager.I != null ? InventoryManager.I.FindByGridId(selectedId) : null;
        if (it == null || it.data == null) { onToast?.Invoke("Item not found."); return; }

        var eval = ShopSellService.Evaluate(it.data, it.juvenile, shopType, trashDatabase);

        // Always trigger dialogue (allowed or not)
        PlayDialogue(eval.dialogueKey);

        if (!eval.allowed)
        {
            if (eval.karmaDelta != 0) onKarmaDelta?.Invoke(eval.karmaDelta);
            if (!string.IsNullOrEmpty(eval.reason)) onToast?.Invoke(eval.reason);
            return;
        }

        // Show warning notification for selling juvenile or endangered fish BEFORE karma effects
        if (eval.allowed && (it.juvenile || (it.data != null && it.data.isEndangered)) && shopType == ShopType.BadFishmonger)
        {
            if (NotificationManager.Instance != null)
            {
                NotificationManager.Instance.ShowNotification(NotificationManager.NotificationType.Warning_SellIllegalFish, 
                                                             "warning_sellillegalfish_first");
                Debug.Log("[ShopSeller] Showing sell illegal fish warning notification");
            }
        }

        int before = GetCoinsTotal();
        if (eval.unitPrice > 0) Coins?.AddCoins(eval.unitPrice);
        if (eval.karmaDelta != 0) onKarmaDelta?.Invoke(eval.karmaDelta);
        if (eval.pollutionDelta != 0) onPollutionDelta?.Invoke(eval.pollutionDelta);

        inventoryUI.SendMessage("ThrowSelected"); // Bridge will sync backend

        int delta = GetCoinsTotal() - before;
        if (delta != 0) onCoinsDelta?.Invoke(delta);
        onCoinsTotal?.Invoke(GetCoinsTotal());
        Coins?.RefreshUI();

        // Track achievement for selling
        if (AchievementIntegration.Instance != null)
        {
            // Track coins earned from selling
            if (delta > 0)
            {
                AchievementIntegration.Instance.OnCoinsEarnedFromSelling(delta);
            }

            // Track fish sold (for 50 fish achievement)
            if (eval.allowed && !ShopSellService.IsTrash(it.data, trashDatabase) && !ShopSellService.IsOil(it.data))
            {
                AchievementIntegration.Instance.OnFishSold(1);
            }

            // Track trash/oil sold to NGO
            if (shopType == ShopType.NGO && eval.allowed)
            {
                bool isTrash = ShopSellService.IsTrash(it.data, trashDatabase);
                bool isOil = ShopSellService.IsOil(it.data);
                
                if (isTrash)
                {
                    AchievementIntegration.Instance.OnTrashSold(1);
                }
                else if (isOil)
                {
                    AchievementIntegration.Instance.OnOilSold(1);
                }
            }
        }

        // Complete mutant fish quest if mutant fish was sold
        if (eval.allowed && it.data != null && it.data.isMutant)
        {
            var qm = QuestManager.Instance;
            if (qm != null)
            {
                string mutantQuestId = "FishThatShouldntBe";
                int currentStage = qm.GetStage(mutantQuestId);
                int completedStage = 2; // Quest completes when mutant fish is sold
                
                if (currentStage >= 1 && currentStage < completedStage)
                {
                    qm.SetStage(mutantQuestId, completedStage);
                    Debug.Log($"[ShopSeller] Mutant fish sold! Completed quest {mutantQuestId} (stage {completedStage})");
                }
            }
        }

        if (rehydrator) rehydrator.SendMessage("OnEnable");
    }

    // -------- SELL ALL --------
    public void SellAllEligible()
    {
        if (InventoryManager.I == null) { onToast?.Invoke("Inventory missing."); return; }

        var snapshot = new List<InventoryItem>(InventoryManager.I.items);
        var toRemoveIds = new List<int>();
        int totalCoins = 0, karmaSum = 0, pollutionSum = 0;

        foreach (var it in snapshot)
        {
            if (it == null || it.data == null) continue;
            var eval = ShopSellService.Evaluate(it.data, it.juvenile, shopType, trashDatabase);
            if (!eval.allowed) continue;

            toRemoveIds.Add(it.gridId);
            totalCoins += Mathf.Max(0, eval.unitPrice);
            karmaSum += eval.karmaDelta;
            pollutionSum += eval.pollutionDelta;
        }

        if (toRemoveIds.Count == 0) { onToast?.Invoke("Nothing to sell."); return; }

        // Play sell sound effect
        if (SoundEffectsManager.Instance)
            SoundEffectsManager.Instance.PlaySoundEffect("SellAll");

        int before = GetCoinsTotal();
        if (totalCoins > 0) Coins?.AddCoins(totalCoins);
        if (karmaSum != 0) onKarmaDelta?.Invoke(karmaSum);
        if (pollutionSum != 0) onPollutionDelta?.Invoke(pollutionSum);

        foreach (int id in toRemoveIds) InventoryManager.I.RemoveByGridId(id);

        // Bulk dialogue (NPC-specific variant)
        PlayDialogue("Sold_Bulk");

        onToast?.Invoke($"Sold {toRemoveIds.Count} item(s) for {totalCoins}.");

        int delta = GetCoinsTotal() - before;
        if (delta != 0) onCoinsDelta?.Invoke(delta);
        onCoinsTotal?.Invoke(GetCoinsTotal());
        Coins?.RefreshUI();

        // Track achievement for bulk selling
        if (AchievementIntegration.Instance != null)
        {
            // Track coins earned from selling
            if (delta > 0)
            {
                AchievementIntegration.Instance.OnCoinsEarnedFromSelling(delta);
            }

            // Track fish sold (for 50 fish achievement) - count all sold fish
            int fishCount = 0;
            int trashCount = 0;
            int oilCount = 0;
            
            foreach (var it in snapshot)
            {
                if (it == null || it.data == null) continue;
                var eval = ShopSellService.Evaluate(it.data, it.juvenile, shopType, trashDatabase);
                if (!eval.allowed) continue;
                
                bool isTrash = ShopSellService.IsTrash(it.data, trashDatabase);
                bool isOil = ShopSellService.IsOil(it.data);
                
                if (isTrash) trashCount++;
                else if (isOil) oilCount++;
                else fishCount++; // It's a fish (not trash or oil)
            }
            
            if (fishCount > 0)
            {
                AchievementIntegration.Instance.OnFishSold(fishCount);
            }
            
            // Track trash/oil sold to NGO
            if (shopType == ShopType.NGO)
            {
                if (trashCount > 0)
                {
                    AchievementIntegration.Instance.OnTrashSold(trashCount);
                }
                if (oilCount > 0)
                {
                    AchievementIntegration.Instance.OnOilSold(oilCount);
                }
            }
        }

        // Complete mutant fish quest if any mutant fish were sold in bulk
        bool mutantFishSold = false;
        foreach (var it in snapshot)
        {
            if (it == null || it.data == null) continue;
            var eval = ShopSellService.Evaluate(it.data, it.juvenile, shopType, trashDatabase);
            if (eval.allowed && it.data.isMutant)
            {
                mutantFishSold = true;
                break;
            }
        }

        if (mutantFishSold)
        {
            var qm = QuestManager.Instance;
            if (qm != null)
            {
                string mutantQuestId = "FishThatShouldntBe";
                int currentStage = qm.GetStage(mutantQuestId);
                int completedStage = 2; // Quest completes when mutant fish is sold
                
                if (currentStage >= 1 && currentStage < completedStage)
                {
                    qm.SetStage(mutantQuestId, completedStage);
                    Debug.Log($"[ShopSeller] Mutant fish sold in bulk! Completed quest {mutantQuestId} (stage {completedStage})");
                }
            }
        }

        if (rehydrator) rehydrator.SendMessage("OnEnable");
    }

    // ---- helpers ----
    void PlayDialogue(string variantKey)
    {
        if (string.IsNullOrEmpty(variantKey)) return;

        // Prefer the local one-liner on this prefab
        if (oneLinerUI)
        {
            oneLinerUI.ShowKey(variantKey);
            return;
        }

        // Fallback to DialogueRunner (for first-meet or if you still want it)
        if (useDialogueDB && DialogueRunner.I != null)
            DialogueRunner.I.StartDialogueByKey(shopNpcId, variantKey);
    }


    int GetSelectedGridId(InventoryUI ui)
    {
        var p = typeof(InventoryUI).GetProperty("SelectedId",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public);
        if (p != null) return (int)p.GetValue(ui);

        var f = typeof(InventoryUI).GetField("selectedId",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        if (f != null) return (int)f.GetValue(ui);

        return -1;
    }

    int GetCoinsTotal()
    {
        if (Coins == null) return 0;
        return Coins.Coins; // your PlayerCoinsManager exposes public int Coins
    }
}

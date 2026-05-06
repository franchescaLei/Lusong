using System;
using System.Collections.Generic;
using UnityEngine;

/// After the loan is fully paid, pick a random "small talk" line each time
/// the player opens the Mayor panel. Avoid repeats until all have been used,
/// then reshuffle.
/// 
/// Usage: add to the SAME prefab that has SimpleDialogueUI + MayorLoanPanel.
/// Call PlayRandomOneLiner(dialogueUI) when debt==0.
[DisallowMultipleComponent]
public class MayorPostDebtChatter : MonoBehaviour
{
    [Header("NPC + Variants")]
    public string npcId = "Mayor";

    [Tooltip("Variant keys to pick from AFTER the debt is cleared.")]
    public List<string> variantKeys = new()
    {
        "PostDebt_Generic_01",
        "PostDebt_Generic_02",
        "PostDebt_Generic_03",
        "PostDebt_Generic_04",
        "PostDebt_Law_01",
        "PostDebt_Law_02",
        "PostDebt_Law_03",
        "PostDebt_Law_04",
        "PostDebt_Law_05",
        "PostDebt_Kulas_01",
        "PostDebt_Kulas_02",
        "PostDebt_Kulas_03",
        "PostDebt_Carding_01",
        "PostDebt_Carding_02",
        "PostDebt_Carding_03",
        "PostDebt_Pollution_Low",
        "PostDebt_Pollution_High"
    };

    [Header("Randomization")]
    [Tooltip("Avoid repeating a line until all others have been used.")]
    public bool noRepeatUntilAllUsed = true;

    [Tooltip("PlayerPrefs key to persist last cycle across sessions.")]
    public string prefsOrderKey = "MayorPostDebtShuffleOrder";
    public string prefsIndexKey = "MayorPostDebtShuffleIndex";

    /// Call this after you detect debt==0 (from MayorIntroQuestStarter or elsewhere).
    public void PlayRandomOneLiner(SimpleDialogueUI dialogueUI)
    {
        if (!DialogueRunner.I || dialogueUI == null || variantKeys == null || variantKeys.Count == 0)
            return;

        string key = PickKey();
        if (string.IsNullOrEmpty(key))
            return;

        DialogueRunner.I.StartDialogueByKey(npcId, key, dialogueUI);
    }

    // --------- Shuffle / cycle helpers ---------

    string PickKey()
    {
        if (!noRepeatUntilAllUsed || variantKeys.Count == 1)
        {
            // simple random (can repeat)
            int r = UnityEngine.Random.Range(0, variantKeys.Count);
            return variantKeys[r];
        }

        // load or create an order
        var order = LoadOrder();
        if (order.Count != variantKeys.Count)
        {
            order = BuildNewOrder();
            SaveOrder(order, 0);
        }

        // read current index
        int idx = PlayerPrefs.GetInt(prefsIndexKey, 0);
        idx = Mathf.Clamp(idx, 0, order.Count - 1);

        // pick
        int real = order[idx];
        string key = SafeGet(real);

        // advance
        idx++;
        if (idx >= order.Count)
        {
            // new cycle: reshuffle and reset index
            order = BuildNewOrder();
            idx = 0;
        }
        SaveOrder(order, idx);

        return key;
    }

    string SafeGet(int i) => (i >= 0 && i < variantKeys.Count) ? variantKeys[i] : null;

    List<int> BuildNewOrder()
    {
        var list = new List<int>(variantKeys.Count);
        for (int i = 0; i < variantKeys.Count; i++) list.Add(i);

        // Fisher–Yates
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
        return list;
    }

    void SaveOrder(List<int> order, int index)
    {
        if (order == null) return;
        string s = string.Join(",", order);
        PlayerPrefs.SetString(prefsOrderKey, s);
        PlayerPrefs.SetInt(prefsIndexKey, index);
        PlayerPrefs.Save();
    }

    List<int> LoadOrder()
    {
        var res = new List<int>();
        string s = PlayerPrefs.GetString(prefsOrderKey, string.Empty);
        if (string.IsNullOrEmpty(s)) return res;

        var parts = s.Split(',');
        foreach (var p in parts)
            if (int.TryParse(p, out int v)) res.Add(v);
        return res;
    }
}

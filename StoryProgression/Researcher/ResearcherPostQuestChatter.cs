using System.Collections.Generic;
using UnityEngine;

/// After quest completion, picks a random "science fact" line.
/// Avoids repeats until the pool is exhausted, then reshuffles.
[DisallowMultipleComponent]
public class ResearcherPostQuestChatter : MonoBehaviour
{
    [Header("NPC + Variants")]
    public string npcId = "Researcher";
    public List<string> variantKeys = new()
    {
        "PostQuest_Generic_01",
        "PostQuest_Generic_02",
        "PostQuest_Generic_03",
        "Fact_Mutation_01",
        "Fact_Mutation_02",
        "Fact_Ecology_01",
        "Fact_Ecology_02",
        "Fact_Ocean_01",
        "Fact_Ocean_02",
    };

    [Header("Randomization")]
    public bool noRepeatUntilAllUsed = true;
    public string prefsOrderKey = "ResearcherPostQuestShuffleOrder";
    public string prefsIndexKey = "ResearcherPostQuestShuffleIndex";

    public void PlayRandomOneLiner(SimpleDialogueUI dialogueUI)
    {
        if (!DialogueRunner.I || dialogueUI == null || variantKeys == null || variantKeys.Count == 0)
            return;

        var key = PickKey();
        if (!string.IsNullOrEmpty(key))
            DialogueRunner.I.StartDialogueByKey(npcId, key, dialogueUI);
    }

    string PickKey()
    {
        if (!noRepeatUntilAllUsed || variantKeys.Count == 1)
        {
            int r = Random.Range(0, variantKeys.Count);
            return variantKeys[r];
        }

        var order = LoadOrder();
        if (order.Count != variantKeys.Count)
        {
            order = BuildNewOrder();
            SaveOrder(order, 0);
        }

        int idx = PlayerPrefs.GetInt(prefsIndexKey, 0);
        idx = Mathf.Clamp(idx, 0, order.Count - 1);

        int real = order[idx];
        string key = (real >= 0 && real < variantKeys.Count) ? variantKeys[real] : null;

        // Advance; reshuffle when end is reached
        idx++;
        if (idx >= order.Count)
        {
            order = BuildNewOrder();
            idx = 0;
        }
        SaveOrder(order, idx);

        return key;
    }

    List<int> BuildNewOrder()
    {
        var list = new List<int>(variantKeys.Count);
        for (int i = 0; i < variantKeys.Count; i++) list.Add(i);
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
        return list;
    }

    void SaveOrder(List<int> order, int index)
    {
        if (order == null) return;
        PlayerPrefs.SetString(prefsOrderKey, string.Join(",", order));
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

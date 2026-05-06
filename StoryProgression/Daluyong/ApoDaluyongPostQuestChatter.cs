using System.Collections.Generic;
using UnityEngine;

/// After quest completion, picks a random "wisdom" or "night" themed line.
/// Avoids repeats until the pool is exhausted, then reshuffles.
[DisallowMultipleComponent]
public class ApoDaluyongPostQuestChatter : MonoBehaviour
{
    [Header("NPC + Variants")]
    public string npcId = "ApoDaluyong";
    public List<string> variantKeys = new()
    {
        "PostQuest_Generic_01",
        "PostQuest_Generic_02",
        "PostQuest_Generic_03",
        "Wisdom_Night_01",
        "Wisdom_Night_02",
        "Wisdom_Karma_01",
        "Wisdom_Karma_02",
        "Wisdom_Stars_01",
        "Wisdom_Stars_02",
        "Wisdom_Time_01",
        "Wisdom_Time_02",
    };

    [Header("Randomization")]
    public bool noRepeatUntilAllUsed = true;
    public string prefsOrderKey = "ApoDaluyongPostQuestShuffleOrder";
    public string prefsIndexKey = "ApoDaluyongPostQuestShuffleIndex";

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

        int idx = QuestProgressTracker.GetInt(prefsIndexKey, 0);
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
        QuestProgressTracker.SetString(prefsOrderKey, string.Join(",", order));
        QuestProgressTracker.SetInt(prefsIndexKey, index);
    }

    List<int> LoadOrder()
    {
        var res = new List<int>();
        string s = QuestProgressTracker.GetString(prefsOrderKey, string.Empty);
        if (string.IsNullOrEmpty(s)) return res;

        var parts = s.Split(',');
        foreach (var p in parts)
            if (int.TryParse(p, out int v)) res.Add(v);
        return res;
    }
}

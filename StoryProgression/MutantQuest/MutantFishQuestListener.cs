using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

/// Auto-starts a quest when a "mutant fish" is detected in the global
/// boat inventory. Designed to be resilient to different inventory
/// implementations (uses reflection). Starts only once.
///
/// How to use:
/// - Add to any always-present GameObject (QuestManager/StoryQuestManager/GameManager).
/// - Set questId to "FishThatShouldntBe".
/// - EITHER provide the specific FishData assets in 'mutantFishList',
///   OR set 'mutantTag' (matches FishData.tag/category),
///   OR rely on a bool field/property named 'isMutant' on FishData.
/// - (Optional) drag an active CodexPanelController so it can refresh instantly.
public class MutantFishQuestListener : MonoBehaviour
{
    [Header("Quest")]
    public string questId = "FishThatShouldntBe";
    public int startStage = 1;
    public int completedStage = 2;  // Quest completes when fish is sold/removed

    [Header("Detection")]
    [Tooltip("Specific FishData entries that count as mutants.")]
    public List<FishData> mutantFishList = new List<FishData>();
    [Tooltip("If set, detects when FishData.tag or FishData.category equals this (case-insensitive).")]
    public string mutantTag = "Mutant";
    [Tooltip("If FishData has a bool field/property named 'isMutant', use it as well.")]
    public bool useIsMutantFlag = true;

    [Header("UI (optional)")]
    public CodexPanelController codexPanel; // Only to ForceRefresh() if panel is open

    bool subscribed;

    void OnEnable()
    {
        TrySubscribe();
        CheckAndStart(); // immediate check in case item already stored
    }

    void OnDisable()
    {
        Unsubscribe();
    }

    // -------- subscription to inventory updates (reflection-friendly) --------
    void TrySubscribe()
    {
        if (subscribed) return;

        // Typical names for your boat inventory singleton
        object inv = GetSingleton("InventoryManager") ?? GetSingleton("BoatInventoryManager");
        if (inv == null)
        {
            // Inventory may spawn later in scene load � retry next frame
            StartCoroutine(RetrySubscribe());
            return;
        }

        // Try an event named "onChanged" or "OnChanged"
        var evt = inv.GetType().GetEvent("onChanged") ?? inv.GetType().GetEvent("OnChanged");
        if (evt != null)
        {
            var del = Delegate.CreateDelegate(evt.EventHandlerType, this, nameof(OnInventoryChanged));
            evt.AddEventHandler(inv, del);
            subscribed = true;
        }
        else
        {
            // Fallback: poll occasionally
            InvokeRepeating(nameof(CheckAndStart), 0.5f, 0.5f);
            subscribed = true;
        }
    }

    IEnumerator RetrySubscribe()
    {
        yield return null;
        TrySubscribe();
    }

    void Unsubscribe()
    {
        CancelInvoke(nameof(CheckAndStart));
        object inv = GetSingleton("InventoryManager") ?? GetSingleton("BoatInventoryManager");
        if (inv == null) return;

        var evt = inv.GetType().GetEvent("onChanged") ?? inv.GetType().GetEvent("OnChanged");
        if (evt != null)
        {
            try
            {
                var del = Delegate.CreateDelegate(evt.EventHandlerType, this, nameof(OnInventoryChanged));
                evt.RemoveEventHandler(inv, del);
            }
            catch { /* best-effort */ }
        }
        subscribed = false;
    }

    void OnInventoryChanged() => CheckAndStart();

    // -------- core check --------
    void CheckAndStart()
    {
        // Already started?
        var qm = QuestManager.Instance;
        if (qm != null && !string.IsNullOrEmpty(questId) && qm.GetStage(questId) >= startStage)
            return;

        if (!HasMutantFish()) return;

        // Start quest = set stage >= 1
        if (qm != null && !string.IsNullOrEmpty(questId))
            qm.SetStage(questId, startStage);

        // If the Codex is open, unlock poster immediately
        if (codexPanel && codexPanel.isActiveAndEnabled)
            codexPanel.ForceRefresh();

        // Done � no need to keep listening
        Unsubscribe();
        enabled = false;
    }

    bool HasMutantFish()
    {
        object inv = GetSingleton("InventoryManager") ?? GetSingleton("BoatInventoryManager");
        if (inv == null) return false;

        // Look for a collection named All/Items/allItems/items
        IEnumerable<object> items = GetEnumerable(inv, "All") ?? GetEnumerable(inv, "Items") ??
                                    GetEnumerable(inv, "allItems") ?? GetEnumerable(inv, "items");
        if (items == null) return false;

        foreach (var it in items)
        {
            // Common item payload fields: data/fish/fishData
            object data = GetMemberValue(it, "data") ?? GetMemberValue(it, "fish") ?? GetMemberValue(it, "fishData");
            if (data is not FishData fd) continue;

            if (IsMutant(fd)) return true;
        }
        return false;
    }

    bool IsMutant(FishData f)
    {
        if (!f) return false;

        // 1) Exact assets list
        if (mutantFishList != null && mutantFishList.Count > 0)
            foreach (var m in mutantFishList) if (m == f) return true;

        // 2) Tag string on FishData: tag/category
        if (!string.IsNullOrEmpty(mutantTag))
        {
            string tag = (GetMemberValue(f, "tag") as string) ?? (GetMemberValue(f, "category") as string);
            if (!string.IsNullOrEmpty(tag) && string.Equals(tag, mutantTag, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        // 3) bool isMutant
        if (useIsMutantFlag)
        {
            var b = GetMemberValue(f, "isMutant");
            if (b is bool bb && bb) return true;
        }

        // 4) Fallback: asset name contains "mutant"
        return f.name.IndexOf("mutant", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    // -------- reflection helpers --------
    object GetSingleton(string typeName)
    {
        var t = Type.GetType(typeName) ?? FindTypeInAssemblies(typeName);
        if (t == null) return null;

        // Try static Instance/I property
        var p = t.GetProperty("Instance") ?? t.GetProperty("I");
        if (p?.GetGetMethod() != null)
        {
            var inst = p.GetValue(null);
            if (inst != null) return inst;
        }

        // Fallback: find any mono in scene
#if UNITY_2023_1_OR_NEWER
        return FindFirstObjectByType(t, FindObjectsInactive.Include);
#else
        return FindObjectOfType(t, true);
#endif
    }

    static Type FindTypeInAssemblies(string name)
    {
        foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
        {
            var t = a.GetType(name);
            if (t != null) return t;
        }
        return null;
    }

    IEnumerable<object> GetEnumerable(object obj, string member)
    {
        var v = GetMemberValue(obj, member);
        if (v is System.Collections.IEnumerable en && v is not string)
        {
            var list = new List<object>();
            foreach (var e in en) list.Add(e);
            return list;
        }
        return null;
    }

    object GetMemberValue(object obj, string member)
    {
        if (obj == null) return null;
        var t = obj.GetType();
        var p = t.GetProperty(member, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (p != null && p.CanRead) return p.GetValue(obj);
        var f = t.GetField(member, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (f != null) return f.GetValue(obj);
        return null;
    }
}

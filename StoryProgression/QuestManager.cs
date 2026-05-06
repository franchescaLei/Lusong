using System;
using System.Collections.Generic;
using UnityEngine;

public partial class QuestManager : MonoBehaviour

{
    public static QuestManager Instance { get; private set; }

    [Header("Definitions (optional, for UI/journal only)")]
    public List<QuestDefinition> questDefinitions = new List<QuestDefinition>();

    // Fast lookups at runtime
    readonly Dictionary<string, QuestDefinition> defById = new Dictionary<string, QuestDefinition>();
    readonly Dictionary<string, int> cachedStages = new Dictionary<string, int>();

    // Events
    /// <summary>
    /// (questId, oldStage, newStage)
    /// </summary>
    public event Action<string, int, int> OnQuestStageChanged;
    public event Action OnAnyQuestChanged;
    
    // Events for notification system
    public event Action<string> OnQuestUnlocked;
    public event Action<string> OnQuestCompleted;

    // -------- Unity lifecycle --------
    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject); // keep across scenes if you like

        // Build definition map
        defById.Clear();
        foreach (var def in questDefinitions)
        {
            if (def == null || string.IsNullOrEmpty(def.id)) continue;
            if (!defById.ContainsKey(def.id))
                defById.Add(def.id, def);
        }
    }

    void Start()
    {
        // Preload cached stages so first reads don't hit disk each time
        foreach (var def in questDefinitions)
        {
            if (def == null || string.IsNullOrEmpty(def.id)) continue;
            cachedStages[def.id] = LoadStage(def.id);
        }
    }

    // -------- Public API --------

    /// <summary>
    /// Returns the current stage of a quest. If not present, returns 0.
    /// </summary>
    public int GetStage(string questId)
    {
        if (string.IsNullOrEmpty(questId)) return 0;
        if (cachedStages.TryGetValue(questId, out int s)) return s;

        s = LoadStage(questId);
        cachedStages[questId] = s;
        return s;
    }

    /// <summary>
    /// Sets the quest stage. Clamps to [0..max] if a definition exists.
    /// Triggers events only if the stage actually changed.
    /// </summary>
    public void SetStage(string questId, int stage, bool silent = false)
    {
        if (string.IsNullOrEmpty(questId)) return;

        int old = GetStage(questId);
        int next = stage;

        // Clamp if we know max stage
        if (defById.TryGetValue(questId, out var def))
        {
            int max = Mathf.Max(0, def.maxStage);
            next = Mathf.Clamp(next, 0, max);
        }
        else
        {
            // no def → just clamp to sane range
            next = Mathf.Max(0, next);
        }

        if (old == next) return;

        cachedStages[questId] = next;
        SaveStage(questId, next);

        if (!silent)
        {
            OnQuestStageChanged?.Invoke(questId, old, next);
            OnAnyQuestChanged?.Invoke();
            
            // Trigger quest unlock/completion events for notifications
            if (old == 0 && next > 0)
            {
                // Quest unlocked (moved from stage 0 to any stage > 0)
                OnQuestUnlocked?.Invoke(questId);
            }
            
            // Check if quest is completed (reached max stage)
            if (defById.TryGetValue(questId, out var questDef) && next >= questDef.maxStage)
            {
                OnQuestCompleted?.Invoke(questId);
            }
        }
    }

    /// <summary>
    /// Adds delta (default +1). Fires events if changed.
    /// </summary>
    public void Advance(string questId, int delta = 1, bool silent = false)
    {
        if (string.IsNullOrEmpty(questId) || delta == 0) return;
        int cur = GetStage(questId);
        SetStage(questId, cur + delta, silent);
    }

    /// <summary>
    /// True if stage >= required.
    /// </summary>
    public bool IsAtLeast(string questId, int requiredStage)
    {
        return GetStage(questId) >= requiredStage;
    }

    /// <summary>
    /// Resets to 0 and fires events (unless silent).
    /// </summary>
    public void ResetQuest(string questId, bool silent = false)
    {
        SetStage(questId, 0, silent);
    }

    /// <summary>
    /// Clears all known quests (cached + saved). Careful!
    /// </summary>
    public void ResetAll(bool silent = false)
    {
        // Clear only those we know (definitions) + anything cached at runtime
        HashSet<string> all = new HashSet<string>(cachedStages.Keys);
        foreach (var def in questDefinitions)
            if (def != null && !string.IsNullOrEmpty(def.id))
                all.Add(def.id);

        foreach (var id in all)
        {
            cachedStages[id] = 0;
            SaveStage(id, 0);
        }

        if (!silent)
        {
            OnQuestStageChanged?.Invoke("*", -1, -1); // wildcard signal
            OnAnyQuestChanged?.Invoke();
        }
    }

    // -------- Persistence (swap to your SaveSystem here if desired) --------

    static string SlotPrefix
    {
        get
        {
            int slot = 1;
            try { slot = Mathf.Clamp(GameLoadRequest.SelectedSlot, 1, 3); }
            catch { slot = 1; }
            return $"S{slot}_";
        }
    }

    static string Key(string questId) => $"{SlotPrefix}Quest_{questId}_Stage";

    int LoadStage(string questId)
    {
        // If you prefer SaveSystem, replace with: return SaveSystem.GetInt(Key(questId), 0);
        return PlayerPrefs.GetInt(Key(questId), 0);
    }

    void SaveStage(string questId, int stage)
    {
        // If you prefer SaveSystem, replace with: SaveSystem.SetInt(Key(questId), stage); SaveSystem.Save();
        PlayerPrefs.SetInt(Key(questId), stage);
        PlayerPrefs.Save();
    }

    // -------- Convenience for other systems (optional) --------

    /// <summary>
    /// Tries to get a pretty name for UI/Journals. Falls back to questId.
    /// </summary>
    public string GetDisplayName(string questId)
    {
        if (defById.TryGetValue(questId, out var def) && !string.IsNullOrEmpty(def.displayName))
            return def.displayName;
        return questId;
    }

    /// <summary>
    /// If you provided per-stage labels, return a friendly string. Else "Stage N".
    /// </summary>
    public string GetStageLabel(string questId, int stage)
    {
        if (defById.TryGetValue(questId, out var def) &&
            def.stageLabels != null &&
            def.stageLabels.Length > 0)
        {
            int idx = Mathf.Clamp(stage, 0, def.stageLabels.Length - 1);
            return def.stageLabels[idx];
        }
        return $"Stage {Mathf.Max(0, stage)}";
    }
}
using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Centralized system for tracking quest-specific progress data with proper slot isolation.
/// This ensures all quest progress is properly saved/loaded per slot and cleaned up on deletion.
/// </summary>
public static class QuestProgressTracker
{
    /// <summary>
    /// Gets the slot-specific prefix for quest progress keys
    /// </summary>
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

    static string GetKey(string progressKey) => $"{SlotPrefix}QuestProgress_{progressKey}";

    // ===== INTEGER PROGRESS =====
    
    /// <summary>Set integer quest progress (slot-specific)</summary>
    public static void SetInt(string key, int value)
    {
        if (string.IsNullOrEmpty(key)) return;
        PlayerPrefs.SetInt(GetKey(key), value);
        PlayerPrefs.Save();
        Debug.Log($"[QuestProgressTracker] Set {key} = {value} (slot {GameLoadRequest.SelectedSlot})");
    }

    /// <summary>Get integer quest progress (slot-specific)</summary>
    public static int GetInt(string key, int defaultValue = 0)
    {
        if (string.IsNullOrEmpty(key)) return defaultValue;
        return PlayerPrefs.GetInt(GetKey(key), defaultValue);
    }

    // ===== BOOLEAN PROGRESS =====
    
    /// <summary>Set boolean quest progress (slot-specific)</summary>
    public static void SetBool(string key, bool value)
    {
        if (string.IsNullOrEmpty(key)) return;
        PlayerPrefs.SetInt(GetKey(key), value ? 1 : 0);
        PlayerPrefs.Save();
        Debug.Log($"[QuestProgressTracker] Set {key} = {value} (slot {GameLoadRequest.SelectedSlot})");
    }

    /// <summary>Get boolean quest progress (slot-specific)</summary>
    public static bool GetBool(string key, bool defaultValue = false)
    {
        if (string.IsNullOrEmpty(key)) return defaultValue;
        return PlayerPrefs.GetInt(GetKey(key), defaultValue ? 1 : 0) == 1;
    }

    // ===== STRING PROGRESS =====
    
    /// <summary>Set string quest progress (slot-specific)</summary>
    public static void SetString(string key, string value)
    {
        if (string.IsNullOrEmpty(key)) return;
        PlayerPrefs.SetString(GetKey(key), value ?? "");
        PlayerPrefs.Save();
        Debug.Log($"[QuestProgressTracker] Set {key} = '{value}' (slot {GameLoadRequest.SelectedSlot})");
    }

    /// <summary>Get string quest progress (slot-specific)</summary>
    public static string GetString(string key, string defaultValue = "")
    {
        if (string.IsNullOrEmpty(key)) return defaultValue;
        return PlayerPrefs.GetString(GetKey(key), defaultValue);
    }

    // ===== COLLECTION METHODS FOR SAVE SYSTEM =====
    
    /// <summary>Collect all quest progress data for saving</summary>
    public static (Dictionary<string, int> ints, Dictionary<string, bool> bools, Dictionary<string, string> strings) CollectAllProgress()
    {
        var ints = new Dictionary<string, int>();
        var bools = new Dictionary<string, bool>();
        var strings = new Dictionary<string, string>();

        // Known quest progress keys
        var knownIntKeys = new[]
        {
            "ApoDaluyongNightFishRemaining",
            "KylaQuestTrashGiven", 
            "KylaQuestOilGiven",
            "ResearcherMutantsRemaining",
            "MayorLoanDebtRemaining",
            "ApoDaluyongPostQuestShuffleIndex"
        };

        var knownBoolKeys = new[]
        {
            "ApoDaluyongQuestCleared",
            "KylaQuestCompleted",
            "ResearcherQuestCleared",
            "MayorLoanCleared",
            "KarmaMeterUnlocked",
            "PollutionMeterUnlocked",
            "BakunawaSeen70",
            "BakunawaSeen90", 
            "BakunawaSeen100",
            "PollutionAchievementVideoSeen" // NEW: ensure achievement video plays once per slot
        };

        var knownStringKeys = new[]
        {
            "Codex_SongsOfTheNight_Progress",
            "Codex_SongsOfTheNight_Title",
            "ApoDaluyongPostQuestShuffleOrder",
            "ActiveQuestId"
        };

        // Collect integer values
        foreach (var key in knownIntKeys)
        {
            string fullKey = GetKey(key);
            if (PlayerPrefs.HasKey(fullKey))
            {
                ints[key] = PlayerPrefs.GetInt(fullKey, 0);
            }
        }

        // Collect boolean values
        foreach (var key in knownBoolKeys)
        {
            string fullKey = GetKey(key);
            if (PlayerPrefs.HasKey(fullKey))
            {
                bools[key] = PlayerPrefs.GetInt(fullKey, 0) == 1;
            }
        }

        // Collect string values
        foreach (var key in knownStringKeys)
        {
            string fullKey = GetKey(key);
            if (PlayerPrefs.HasKey(fullKey))
            {
                strings[key] = PlayerPrefs.GetString(fullKey, "");
            }
        }

        Debug.Log($"[QuestProgressTracker] Collected {ints.Count} ints, {bools.Count} bools, {strings.Count} strings");
        return (ints, bools, strings);
    }

    /// <summary>Restore all quest progress data from save</summary>
    public static void RestoreAllProgress(Dictionary<string, int> ints, Dictionary<string, bool> bools, Dictionary<string, string> strings)
    {
        // Clear existing progress first
        ClearAllProgress();

        // Restore integer values
        if (ints != null)
        {
            foreach (var kvp in ints)
            {
                PlayerPrefs.SetInt(GetKey(kvp.Key), kvp.Value);
            }
        }

        // Restore boolean values
        if (bools != null)
        {
            foreach (var kvp in bools)
            {
                PlayerPrefs.SetInt(GetKey(kvp.Key), kvp.Value ? 1 : 0);
            }
        }

        // Restore string values
        if (strings != null)
        {
            foreach (var kvp in strings)
            {
                PlayerPrefs.SetString(GetKey(kvp.Key), kvp.Value ?? "");
            }
        }

        PlayerPrefs.Save();
        Debug.Log($"[QuestProgressTracker] Restored {ints?.Count ?? 0} ints, {bools?.Count ?? 0} bools, {strings?.Count ?? 0} strings");
    }

    /// <summary>Clear all quest progress data for current slot</summary>
    public static void ClearAllProgress()
    {
        var knownKeys = new[]
        {
            "ApoDaluyongNightFishRemaining",
            "ApoDaluyongQuestCleared",
            "KylaQuestTrashGiven",
            "KylaQuestOilGiven", 
            "KylaQuestCompleted",
            "ResearcherMutantsRemaining",
            "ResearcherQuestCleared",
            "MayorLoanDebtRemaining",
            "MayorLoanCleared",
            "KarmaMeterUnlocked",
            "PollutionMeterUnlocked",
            "BakunawaSeen70",
            "BakunawaSeen90",
            "BakunawaSeen100",
            "Codex_SongsOfTheNight_Progress",
            "Codex_SongsOfTheNight_Title",
            "ApoDaluyongPostQuestShuffleOrder",
            "ApoDaluyongPostQuestShuffleIndex",
            "ActiveQuestId",
            "PollutionAchievementVideoSeen"
        };

        foreach (var key in knownKeys)
        {
            PlayerPrefs.DeleteKey(GetKey(key));
        }

        PlayerPrefs.Save();
        Debug.Log($"[QuestProgressTracker] Cleared all quest progress for slot {GameLoadRequest.SelectedSlot}");
    }
}

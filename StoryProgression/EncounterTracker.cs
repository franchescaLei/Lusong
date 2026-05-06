using UnityEngine;
using System.Collections.Generic;
using System.Reflection;

/// <summary>
/// Tracks mythic night sightings (Shokoy, Sirena, Berberoka, Bakunawa).
/// Per-save-slot via GameLoadRequest.SelectedSlot.
/// </summary>
public static class EncounterTracker
{
    static string SlotPrefix
    {
        get
        {
            int slot = GameLoadRequest.SelectedSlot;
            if (slot <= 0)
            {
                Debug.LogWarning($"[EncounterTracker] GameLoadRequest.SelectedSlot is {slot}, returning empty prefix to prevent slot contamination");
                return ""; // Return empty prefix to prevent slot contamination
            }
            return $"S{Mathf.Clamp(slot, 1, 3)}_";
        }
    }

    static string Key(string id) => $"{SlotPrefix}Encounter_{id}";

    /// <summary>Mark an encounter as seen/unlocked.</summary>
    public static void Mark(string id)
    {
        if (string.IsNullOrEmpty(id)) return;
        PlayerPrefs.SetInt(Key(id), 1);
        PlayerPrefs.Save();
    }

    /// <summary>Has the player seen/unlocked this encounter?</summary>
    public static bool Has(string id)
    {
        if (string.IsNullOrEmpty(id)) return false;
        var key = Key(id);
        if (string.IsNullOrEmpty(key)) 
        {
            Debug.Log($"[EncounterTracker] Has({id}) - no valid key, returning false (GameLoadRequest.SelectedSlot: {GameLoadRequest.SelectedSlot})");
            return false;
        }
        return PlayerPrefs.GetInt(key, 0) == 1;
    }

    /// <summary>Clear a single encounter flag (debug).</summary>
    public static void Clear(string id)
    {
        if (string.IsNullOrEmpty(id)) return;
        PlayerPrefs.DeleteKey(Key(id));
    }

    /// <summary>Clear many encounters (debug).</summary>
    public static void ResetAll(IEnumerable<string> ids)
    {
        if (ids == null) return;
        foreach (var id in ids) Clear(id);
        PlayerPrefs.Save();
    }

    /// <summary>Get all unlocked IDs from a provided list.</summary>
    public static List<string> GetUnlocked(IEnumerable<string> ids)
    {
        var list = new List<string>();
        if (ids == null) return list;
        foreach (var id in ids) if (Has(id)) list.Add(id);
        return list;
    }

    /// <summary>
    /// Optional convenience: open your codex directly to a specific encounter page.
    /// Will call CodexPanelController.OpenToEncounter(string) if it exists;
    /// otherwise just activates the panel.
    /// </summary>
    public static void OpenCodexTo(string id)
    {
        if (string.IsNullOrEmpty(id)) return;

        // Find the codex/panel in both 2023+ and older Unity
#if UNITY_2023_1_OR_NEWER
        var codex = Object.FindFirstObjectByType<CodexPanelController>(FindObjectsInactive.Include);
#else
        var codex = Object.FindObjectOfType<CodexPanelController>(true);
#endif
        if (!codex)
        {
            // If the panel is disabled, try to find any matching by name (fallback)
            return;
        }

        // Try to call OpenToEncounter(string) if the script has it
        MethodInfo m = codex.GetType().GetMethod("OpenToEncounter", new[] { typeof(string) });
        if (m != null)
        {
            try { m.Invoke(codex, new object[] { id }); return; }
            catch { /* ignore and fallback */ }
        }

        // Fallback: just show the panel
        codex.gameObject.SetActive(true);
    }
}

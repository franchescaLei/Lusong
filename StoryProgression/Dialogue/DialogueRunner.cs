using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

/// <summary>
/// Central runner for DB-driven dialogues. This version is intentionally
/// decoupled from your exact DialogueDatabase types:
/// - It uses reflection to read common fields: npcId, variants, key, lines, choices.
/// - It DOES NOT depend on PickVariant/FindVariant/DialogueActions methods.
/// - It can spawn a new UI instance OR reuse an existing IDialogueUI already on screen.
/// </summary>
public class DialogueRunner : MonoBehaviour
{
    public static DialogueRunner I;

    [Header("Data & UI")]
    public DialogueDatabase database;          // assign DialogueDatabase.asset
    public GameObject dialogueUIPrefab;        // prefab with SimpleDialogueUI (implements IDialogueUI)

    [Header("Spawn Parent (optional)")]
    public Transform uiParentOverride;         // leave empty to auto-pick the first Canvas

    void Awake()
    {
        if (I == null) { I = this; DontDestroyOnLoad(gameObject); }
        else { Destroy(gameObject); }
    }

    // ---------------------------- Public API ----------------------------

    /// <summary>
    /// Start dialogue for an NPC using a default/fallback variant (first match).
    /// Spawns a NEW dialogue UI instance.
    /// </summary>
    public void StartDialogue(string npcId)
    {
        var npc = GetNpc(npcId);
        if (npc == null) { Debug.LogWarning($"[DialogueRunner] NPC '{npcId}' not found in database."); return; }

        var v = PickDefaultVariant(npc);
        if (v == null)
        {
            Debug.LogWarning($"[DialogueRunner] NPC '{npcId}' has no variants to play.");
            return;
        }

        var ui = SpawnUI();
        if (ui == null) return;

        PlayVariant(v, ui);
    }

    /// <summary>
    /// Start a SPECIFIC variant key for an NPC. Spawns a NEW UI.
    /// </summary>
    public void StartDialogueByKey(string npcId, string variantKey)
    {
        var npc = GetNpc(npcId);
        if (npc == null) { Debug.LogWarning($"[DialogueRunner] NPC '{npcId}' not found."); return; }

        var v = FindVariant(npc, variantKey);
        if (v == null)
        {
            Debug.LogWarning($"[DialogueRunner] Variant '{variantKey}' for '{npcId}' not found. Using default.");
            v = PickDefaultVariant(npc);
            if (v == null) return;
        }

        var ui = SpawnUI();
        if (ui == null) return;

        PlayVariant(v, ui);
    }

    /// <summary>
    /// Start a SPECIFIC variant key for an NPC, reusing an EXISTING UI on screen.
    /// </summary>
    public void StartDialogueByKey(string npcId, string variantKey, IDialogueUI uiInstance)
    {
        var npc = GetNpc(npcId);
        if (npc == null) { Debug.LogWarning($"[DialogueRunner] NPC '{npcId}' not found."); return; }

        var v = FindVariant(npc, variantKey) ?? PickDefaultVariant(npc);
        if (v == null) { Debug.LogWarning($"[DialogueRunner] '{npcId}' has no playable variants."); return; }

        if (uiInstance == null) uiInstance = SpawnUI();
        if (uiInstance == null) return;

        PlayVariant(v, uiInstance);
    }

    // ---------------------------- Internals ----------------------------

    IDialogueUI SpawnUI()
    {
        if (!dialogueUIPrefab)
        {
            Debug.LogError("[DialogueRunner] dialogueUIPrefab is not assigned.");
            return null;
        }
        var parent = PickParentTransform();
        var go = Instantiate(dialogueUIPrefab, parent);
        var ui = go.GetComponent<IDialogueUI>();
        if (ui == null)
            Debug.LogError("[DialogueRunner] Spawned prefab does not implement IDialogueUI.");
        return ui;
    }

    Transform PickParentTransform()
    {
        if (uiParentOverride) return uiParentOverride;

#if UNITY_2023_1_OR_NEWER
        var canvas = FindFirstObjectByType<Canvas>(FindObjectsInactive.Include);
#else
        var canvas = FindObjectOfType<Canvas>(true);
#endif
        return canvas ? canvas.transform : null;
    }

    object GetNpc(string npcId)
    {
        if (database == null) return null;

        try
        {
            // database.npcs : List<NPCDialogue>
            var list = database.npcs;
            if (list == null) return null;
            foreach (var npc in list)
            {
                if (npc == null) continue;
                var id = GetFieldOrProperty<string>(npc, "npcId");
                if (id == npcId) return npc;
            }
        }
        catch (Exception e)
        {
            Debug.LogException(e);
        }
        return null;
    }

    object PickDefaultVariant(object npc)
    {
        // Heuristics:
        // 1) If npc has "firstMeetKey" and a variant with that key exists, use it.
        // 2) Else return the first element of "variants" list.
        var firstMeetKey = GetFieldOrProperty<string>(npc, "firstMeetKey");

        var variants = GetVariantsList(npc);
        if (variants == null || variants.Count == 0) return null;

        if (!string.IsNullOrEmpty(firstMeetKey))
        {
            foreach (var v in variants)
            {
                var k = GetFieldOrProperty<string>(v, "key");
                if (k == firstMeetKey) return v;
            }
        }
        return variants[0];
    }

    object FindVariant(object npc, string key)
    {
        if (string.IsNullOrEmpty(key)) return null;
        var variants = GetVariantsList(npc);
        if (variants == null) return null;
        foreach (var v in variants)
        {
            var k = GetFieldOrProperty<string>(v, "key");
            if (k == key) return v;
        }
        return null;
    }

    List<object> GetVariantsList(object npc)
    {
        // npc.variants : List<DialogueVariant>
        var listObj = GetFieldOrProperty<object>(npc, "variants");
        if (listObj == null) return null;

        // Handle both List<DialogueVariant> and DialogueVariant[]
        if (listObj is System.Collections.IEnumerable enumerable && !(listObj is string))
        {
            var result = new List<object>();
            foreach (var e in enumerable) result.Add(e);
            return result;
        }
        return null;
    }

    void PlayVariant(object variant, IDialogueUI ui)
    {
        if (variant == null || ui == null) return;

        // variant.lines : string[]
        var lines = GetFieldOrProperty<string[]>(variant, "lines") ?? Array.Empty<string>();

        // variant.choices : List<DialogueChoice>
        // We�ll try to get it strongly typed; if not, we�ll convert to List<DialogueChoice> when possible.
        var rawChoices = GetFieldOrProperty<object>(variant, "choices");
        List<DialogueChoice> choices = null;

        if (rawChoices is List<DialogueChoice> typedList)
        {
            choices = typedList;
        }
        else if (rawChoices is System.Collections.IEnumerable enumerable && !(rawChoices is string))
        {
            choices = new List<DialogueChoice>();
            foreach (var e in enumerable)
            {
                if (e is DialogueChoice dc) choices.Add(dc);
                else
                {
                    // Try to reflect convert: { text, reply, onChoose }
                    var text = GetFieldOrProperty<string>(e, "text");
                    var reply = GetFieldOrProperty<string[]>(e, "reply");
                    // onChoose ignored (we avoid unknown types here)
                    choices.Add(new DialogueChoice { text = text, reply = reply });
                }
            }
        }

        // If the UI is SimpleDialogueUI, subscribe to its OnAllChoicesViewed to propagate via message
        var simple = (ui as SimpleDialogueUI);
        if (simple != null)
        {
            // We’ll broadcast a message so interested listeners (like Kyla gate) can react
            System.Action handler = null;
            handler = () =>
            {
                try { BroadcastMessage("OnDialogueAllChoicesViewed", simple.NpcId, SendMessageOptions.DontRequireReceiver); }
                catch { }
                // one-shot
                simple.OnAllChoicesViewed -= handler;
            };
            simple.OnAllChoicesViewed += handler;
        }

        ui.Open(
            lines,
            choices,
            onChoice: (c) => { /* Intentionally no DialogueActions here */ },
            onDone: () => { /* Intentionally no DialogueActions here */ }
        );
    }

    // ---------------------------- Reflection helpers ----------------------------

    static T GetFieldOrProperty<T>(object obj, string name)
    {
        if (obj == null) return default;
        var t = obj.GetType();

        // property
        var p = t.GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (p != null && p.CanRead)
        {
            var v = p.GetValue(obj);
            if (v is T tv) return tv;
            try { return (T)Convert.ChangeType(v, typeof(T)); } catch { }
        }

        // field
        var f = t.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (f != null)
        {
            var v = f.GetValue(obj);
            if (v is T tv) return tv;
            try { return (T)Convert.ChangeType(v, typeof(T)); } catch { }
        }
        return default;
    }
}

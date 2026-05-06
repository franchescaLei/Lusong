using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// Kyla's NGO quest panel: donate Trash (10) and Oil (5).
/// Persists progress, updates UI, barks via the same SimpleDialogueUI, and bumps QuestManager stages.
[DisallowMultipleComponent]
public class KylaQuestPanel1 : MonoBehaviour
{
    [Header("Quest Requirements")]
    public int requiredTrash = 10;
    public int requiredOil = 5;

    [Header("PlayerPrefs Keys")]
    public string prefsKeyTrashGiven = "KylaQuestTrashGiven";
    public string prefsKeyOilGiven = "KylaQuestOilGiven";
    public string prefsKeyCompleted = "KylaQuestCompleted"; // 1 when both met

    [Header("Quest System")]
    public string questId = "ReefOfBrokenGlass";
    [Tooltip("Stage when 'some progress' has been made.")]
    public int halfwayThreshold = 5;     // any combination
    [Tooltip("Stage when 'almost done'")]
    public int almostThreshold = 8;     // any combination
    [Tooltip("Final stage when complete")]
    public int completedStage = 4;

    [Header("UI Elements")]
    public TextMeshProUGUI trashRemainingLabel;
    public TextMeshProUGUI oilRemainingLabel;
    public TextMeshProUGUI giveButtonLabel;   // optional label
    public Button giveItemsButton;
    public GameObject questCompletePanel;     // shown when finished
    public GameObject questActivePanel;       // hidden when finished

    [Header("Dialogue keys (DB)")]
    public string greetKey = "QuestEarly";
    public string partialKey = "QuestMid";
    public string almostKey = "QuestLate";
    public string completedKey = "QuestCompleted";
    public string noItemsKey = "NoItems";

    [Header("Hook to existing UI on this prefab")]
    public SimpleDialogueUI dialogueUI;

    [Header("Inventory Bridge (optional, non-breaking)")]
    [Tooltip("Assign a component that exposes either GetCount(string) and Remove(string,int), or GetItemCount(string)/RemoveItems(string,int). If left empty, falls back to PlayerPrefs item counters.")]
    public Object inventory; // any MonoBehaviour/ScriptableObject with suitable methods
    public string trashItemId = "Trash";
    public string oilItemId = "Oil";
    [Tooltip("Optional PlayerPrefs counters if no inventory object is provided.")]
    public string prefsKeyTrashCount = "PLAYER_TRASH_COUNT";
    public string prefsKeyOilCount = "PLAYER_OIL_COUNT";

    int _givenTrash, _givenOil;

    void Awake()
    {
        if (giveItemsButton)
        {
            giveItemsButton.onClick.RemoveAllListeners();
            giveItemsButton.onClick.AddListener(GiveItemsNow);
        }
    }

    // add near the top of the class (same as your other keys)
    [SerializeField] string introDoneKey = "KylaIntroDone";

    void OnEnable()
    {
        _givenTrash = PlayerPrefs.GetInt(prefsKeyTrashGiven, 0);
        _givenOil = PlayerPrefs.GetInt(prefsKeyOilGiven, 0);

        bool done = IsCompleted();
        if (questCompletePanel) questCompletePanel.SetActive(done);
        if (questActivePanel) questActivePanel.SetActive(!done);

        RefreshLabels();

        // ---- NEW: stay quiet if intro isn't finished yet ----
        bool introDone = PlayerPrefs.GetInt(introDoneKey, 0) == 1;
        if (!introDone) return;

        // Also make sure the quest group is visible before greeting
        if (questActivePanel && questActivePanel.activeInHierarchy && !done)
            Bark(greetKey);

        BumpStageIfNeeded();
    }


    void OnDisable()
    {
        if (giveItemsButton)
            giveItemsButton.onClick.RemoveListener(GiveItemsNow);
    }

    // ---------- Public ----------
    public void GiveItemsNow()
    {
        if (IsCompleted())
            return;

        // How many still needed?
        int needTrash = Mathf.Max(0, requiredTrash - _givenTrash);
        int needOil = Mathf.Max(0, requiredOil - _givenOil);

        // Available from inventory
        (int haveTrash, int haveOil) = GetAvailableCounts();

        // Max we can give this click
        int giveTrash = Mathf.Clamp(haveTrash, 0, needTrash);
        int giveOil = Mathf.Clamp(haveOil, 0, needOil);

        if (giveTrash <= 0 && giveOil <= 0)
        {
            Bark(noItemsKey);
            return;
        }

        // Remove from inventory first
        if (giveTrash > 0) RemoveFromInventory(trashItemId, giveTrash, prefsKeyTrashCount);
        if (giveOil > 0) RemoveFromInventory(oilItemId, giveOil, prefsKeyOilCount);

        // Persist progress
        _givenTrash += giveTrash;
        _givenOil += giveOil;
        PlayerPrefs.SetInt(prefsKeyTrashGiven, _givenTrash);
        PlayerPrefs.SetInt(prefsKeyOilGiven, _givenOil);

        bool nowDone = IsCompleted();
        if (nowDone) PlayerPrefs.SetInt(prefsKeyCompleted, 1);
        PlayerPrefs.Save();

        // UI + barks
        RefreshLabels();
        if (nowDone) Bark(completedKey);
        else
        {
            int prog = CurrentProgress();
            if (prog >= almostThreshold) Bark(almostKey);
            else Bark(partialKey);
        }

        // Stage bumps
        BumpStageIfNeeded();

        // Toggle complete/active panels if finished this click
        if (nowDone)
        {
            if (questCompletePanel) questCompletePanel.SetActive(true);
            if (questActivePanel) questActivePanel.SetActive(false);
        }
    }

    public void ForceRefreshUI() => RefreshLabels();

    // ---------- Internals ----------
    void RefreshLabels()
    {
        int leftTrash = Mathf.Max(0, requiredTrash - _givenTrash);
        int leftOil = Mathf.Max(0, requiredOil - _givenOil);

        if (trashRemainingLabel) trashRemainingLabel.text = $"Trash Required: {leftTrash}";
        if (oilRemainingLabel) oilRemainingLabel.text = $"Oil Required: {leftOil}";

        if (giveButtonLabel)
        {
            if (IsCompleted()) giveButtonLabel.text = "Completed";
            else giveButtonLabel.text = "Give Items";
        }
    }

    bool IsCompleted()
    {
        return _givenTrash >= requiredTrash && _givenOil >= requiredOil;
    }

    int CurrentProgress()
    {
        // Combined progress across both resources, clamped to their caps
        int t = Mathf.Clamp(_givenTrash, 0, requiredTrash);
        int o = Mathf.Clamp(_givenOil, 0, requiredOil);
        return t + o;
    }

    (int haveTrash, int haveOil) GetAvailableCounts()
    {
        int trash = 0, oil = 0;

        if (inventory != null)
        {
            var t = TryInvokeCount(inventory, trashItemId);
            var o = TryInvokeCount(inventory, oilItemId);
            if (t >= 0) trash = t;
            if (o >= 0) oil = o;
        }
        else
        {
            trash = PlayerPrefs.GetInt(prefsKeyTrashCount, 0);
            oil = PlayerPrefs.GetInt(prefsKeyOilCount, 0);
        }

        return (trash, oil);
    }

    void RemoveFromInventory(string itemId, int amount, string prefsFallbackKey)
    {
        if (amount <= 0) return;

        bool removed = false;

        if (inventory != null)
        {
            // Try common method names via reflection (non-breaking)
            removed = TryInvokeRemove(inventory, itemId, amount);
        }

        if (!removed)
        {
            // Fallback to PlayerPrefs counters
            int cur = PlayerPrefs.GetInt(prefsFallbackKey, 0);
            cur = Mathf.Max(0, cur - amount);
            PlayerPrefs.SetInt(prefsFallbackKey, cur);
        }
    }

    void BumpStageIfNeeded()
    {
        var qm = QuestManager.Instance;
        if (qm == null || string.IsNullOrEmpty(questId)) return;

        int stage = qm.GetStage(questId);
        int prog = CurrentProgress();

        int targetStage = stage; // never downgrade

        if (IsCompleted()) targetStage = Mathf.Max(targetStage, completedStage);
        else if (prog >= almostThreshold) targetStage = Mathf.Max(targetStage, 3);
        else if (prog >= halfwayThreshold) targetStage = Mathf.Max(targetStage, 2);
        else if (prog > 0) targetStage = Mathf.Max(targetStage, 1);

        if (targetStage != stage)
            qm.SetStage(questId, targetStage);
    }

    void Bark(string key)
    {
        if (string.IsNullOrEmpty(key) || dialogueUI == null) return;
        if (DialogueRunner.I) DialogueRunner.I.StartDialogueByKey("Kyla", key, dialogueUI);
    }

    // ---------- Reflection helpers (safe, no hard dependency on your inventory class) ----------
    static int TryInvokeCount(Object inv, string id)
    {
        var t = inv.GetType();

        // Try GetCount(string)
        var m = t.GetMethod("GetCount", new[] { typeof(string) });
        if (m != null && m.ReturnType == typeof(int))
            return (int)m.Invoke(inv, new object[] { id });

        // Try GetItemCount(string)
        m = t.GetMethod("GetItemCount", new[] { typeof(string) });
        if (m != null && m.ReturnType == typeof(int))
            return (int)m.Invoke(inv, new object[] { id });

        // Try Count(string)
        m = t.GetMethod("Count", new[] { typeof(string) });
        if (m != null && m.ReturnType == typeof(int))
            return (int)m.Invoke(inv, new object[] { id });

        return -1; // unknown
    }

    static bool TryInvokeRemove(Object inv, string id, int amt)
    {
        var t = inv.GetType();

        // Try Remove(string,int) -> bool
        var m = t.GetMethod("Remove", new[] { typeof(string), typeof(int) });
        if (m != null)
        {
            if (m.ReturnType == typeof(bool))
                return (bool)m.Invoke(inv, new object[] { id, amt });
            m.Invoke(inv, new object[] { id, amt });
            return true;
        }

        // Try RemoveItems(string,int) -> bool
        m = t.GetMethod("RemoveItems", new[] { typeof(string), typeof(int) });
        if (m != null)
        {
            if (m.ReturnType == typeof(bool))
                return (bool)m.Invoke(inv, new object[] { id, amt });
            m.Invoke(inv, new object[] { id, amt });
            return true;
        }

        // Try Decrease(string,int) -> void
        m = t.GetMethod("Decrease", new[] { typeof(string), typeof(int) });
        if (m != null)
        {
            m.Invoke(inv, new object[] { id, amt });
            return true;
        }

        return false;
    }
}

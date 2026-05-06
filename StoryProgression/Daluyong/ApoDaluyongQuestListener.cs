using UnityEngine;

/// Listens to the Apo Daluyong quest and exposes state for the Codex/Quest panel.
/// Put this on a persistent object (e.g., the same GameObject that has QuestManager).
///
/// How it works:
/// - Shows the quest in the Codex as soon as stage >= showInCodexAtStage.
/// - Updates PlayerPrefs keys that your Codex can read:
///     Codex_<questId>_Visible   : 0/1
///     Codex_<questId>_Stage     : int (current stage)
///     Codex_<questId>_Progress  : string ("Night fish donated: X/5")
///     Codex_<questId>_Complete  : 0/1
///
/// - Optionally calls a lightweight UI bridge (if you have one): see "Optional UI Bridge" region.
[DisallowMultipleComponent]
public class ApoDaluyongQuestListener : MonoBehaviour
{
    [Header("Quest")]
    [Tooltip("Quest Id exactly as in QuestManager.Definitions (see your screenshot).")]
    public string questId = "SongsOfTheNight";
    [Tooltip("Human-readable title for display in Codex.")]
    public string displayName = "Songs of the Night";
    [Tooltip("Quest becomes visible in Codex when stage >= this.")]
    public int showInCodexAtStage = 1;
    [Tooltip("Quest is considered complete when stage >= this.")]
    public int completionStage = 4;
    [Tooltip("Max stage (for UI / journal only).")]
    public int maxStage = 4;

    [Header("Progress (night fish donation)")]
    public int totalNeeded = 5;
    [Tooltip("Must match ApoDaluyongDonatePanel.prefsKeyRemaining")]
    public string prefsKeyRemaining = "ApoDaluyongNightFishRemaining";

    [Header("Refresh")]
    [Tooltip("If you don't have quest change events, poll periodically.")]
    public bool poll = true;
    [Tooltip("Seconds between polls.")]
    public float pollInterval = 1.0f;

    // ===== Computed PlayerPrefs keys for Codex consumers =====
    string KeyVisible => $"Codex_{questId}_Visible";
    string KeyStage => $"Codex_{questId}_Stage";
    string KeyProgress => $"Codex_{questId}_Progress";
    string KeyComplete => $"Codex_{questId}_Complete";
    string KeyTitle => $"Codex_{questId}_Title";
    string KeyMaxStage => $"Codex_{questId}_MaxStage";

    void OnEnable()
    {
        Apply(); // do an initial push

        // If you have quest events, subscribe here:
        // QuestManager.OnStageChanged += OnQuestStageChanged;

        if (poll) InvokeRepeating(nameof(Apply), pollInterval, pollInterval);
    }

    void OnDisable()
    {
        // if (QuestManager.Instance != null)
        //     QuestManager.OnStageChanged -= OnQuestStageChanged;

        if (poll) CancelInvoke(nameof(Apply));
    }

    // Example event hook if your QuestManager emits events.
    // private void OnQuestStageChanged(string changedQuestId, int newStage)
    // {
    //     if (changedQuestId != questId) return;
    //     Apply();
    // }

    void Apply()
    {
        var qm = QuestManager.Instance;
        if (qm == null) return;

        int stage = Mathf.Max(0, qm.GetStage(questId));
        bool visible = stage >= showInCodexAtStage;
        bool complete = stage >= completionStage;

        // Progress: convert remaining -> donated and format "X/Total"
        int remaining = QuestProgressTracker.GetInt(prefsKeyRemaining, totalNeeded);
        remaining = Mathf.Clamp(remaining, 0, totalNeeded);
        int donated = totalNeeded - remaining;
        string progress = $"Night fish donated: {donated}/{totalNeeded}";

        // Persist for any Codex UI that reads from PlayerPrefs
        PlayerPrefs.SetInt(KeyVisible, visible ? 1 : 0);
        PlayerPrefs.SetInt(KeyStage, stage);
        PlayerPrefs.SetString(KeyProgress, progress);
        PlayerPrefs.SetInt(KeyComplete, complete ? 1 : 0);
        PlayerPrefs.SetString(KeyTitle, displayName);
        PlayerPrefs.SetInt(KeyMaxStage, Mathf.Max(1, maxStage));
        PlayerPrefs.Save();

        // Optional: push to a live UI bridge (if you have one)
        TryNotifyBridge(visible, stage, progress, complete);
    }

    #region Optional UI Bridge (safe to leave unassigned)
    [Header("Optional UI Bridge")]
    [Tooltip("If you already have a Codex UI script, drop it here (it should implement IQuestCodexUI-like methods).")]
    public MonoBehaviour codexUIBehaviour;

    void TryNotifyBridge(bool visible, int stage, string progress, bool complete)
    {
        if (!codexUIBehaviour) return;

        // We call by reflection to avoid hard dependency on your UI script.
        // Expected optional methods:
        //   void ShowQuest(string questId, string displayName, int stage, int maxStage, string progressLine, bool complete)
        //   void HideQuest(string questId)
        var t = codexUIBehaviour.GetType();

        if (!visible)
        {
            var hide = t.GetMethod("HideQuest");
            if (hide != null) hide.Invoke(codexUIBehaviour, new object[] { questId });
            return;
        }

        var show = t.GetMethod("ShowQuest");
        if (show != null)
            show.Invoke(codexUIBehaviour, new object[] {
                questId, displayName, stage, maxStage, progress, complete
            });
    }
    #endregion
}

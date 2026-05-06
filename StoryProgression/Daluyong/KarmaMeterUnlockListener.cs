using UnityEngine;

[DisallowMultipleComponent]
public class KarmaMeterUnlockListener : MonoBehaviour
{
    [Header("Quest")]
    public string questId = "SongsOfTheNight";
    public int completionStage = 4; // your QuestManager screenshot

    [Header("Unlock Flag")]
    public string prefsKeyUnlocked = "KarmaMeterUnlocked";

    [Header("UI to toggle")]
    public GameObject karmaMeterUI; // hidden by default

    [Header("Polling (turn off if you wire Quest events)")]
    public bool poll = true;
    public float pollInterval = 1.0f;

    void OnEnable()
    {
        Apply();
        // If you emit quest events, subscribe here:
        // QuestManager.OnStageChanged += OnQuestStageChanged;

        if (poll) InvokeRepeating(nameof(Apply), pollInterval, pollInterval);
    }
    void OnDisable()
    {
        // QuestManager.OnStageChanged -= OnQuestStageChanged;
        if (poll) CancelInvoke(nameof(Apply));
    }

    // Example event hook
    // void OnQuestStageChanged(string id, int stage){ if(id==questId) Apply(); }

    void Apply()
    {
        bool unlocked = QuestProgressTracker.GetBool(prefsKeyUnlocked, false);

        var qm = QuestManager.Instance;
        if (qm != null)
        {
            int stage = qm.GetStage(questId);
            if (stage >= completionStage)
            {
                // Quest is completed - ensure it's unlocked
                if (!unlocked)
                {
                    unlocked = true;
                    QuestProgressTracker.SetBool(prefsKeyUnlocked, true);
                    Debug.Log("[KarmaMeterUnlockListener] Unlocked due to quest completion.");
                }
            }
            else
            {
                // Quest is not completed - ensure it's locked
                if (unlocked)
                {
                    unlocked = false;
                    QuestProgressTracker.SetBool(prefsKeyUnlocked, false);
                    Debug.Log("[KarmaMeterUnlockListener] Locked due to quest not completed.");
                }
            }
        }

        if (karmaMeterUI) karmaMeterUI.SetActive(unlocked);
    }
}

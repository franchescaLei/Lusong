using TMPro;
using UnityEngine;
using UnityEngine.UI;
using SaveSystem;

/// Handles Kyla's NGO quest donations (10 trash, 5 oil).
/// Quiet during intro; barks + stage bumps only after intro is done.
[DisallowMultipleComponent]
public class KylaQuestPanel : MonoBehaviour
{
    [Header("Quest Requirements")]
    public int requiredTrash = 10;
    public int requiredOil = 5;

    [Header("PlayerPrefs Keys")]
    public string prefsKeyTrashGiven = "KylaQuestTrashGiven";
    public string prefsKeyOilGiven = "KylaQuestOilGiven";
    public string prefsKeyCompleted = "KylaQuestCompleted";
    [SerializeField] string introDoneKey = "KylaIntroDone";   // <— gate

    [Header("Quest System")]
    public string questId = "ReefOfBrokenGlass";              // use your real ID
    [Tooltip("Total donated (trash+oil) at which we consider 'some progress'")]
    public int halfwayThreshold = 5;
    [Tooltip("Total donated (trash+oil) at which we consider 'almost done'")]
    public int almostThreshold = 8;
    [Tooltip("Final stage when complete")]
    public int completedStage = 4;

    [Header("UI Elements")]
    public TMP_Text trashRemainingLabel;
    public TMP_Text oilRemainingLabel;
    public Button giveItemsButton;
    public TMP_Text giveButtonLabel;
    public GameObject questCompletePanel;   // shown when finished
    public GameObject questActivePanel;     // shown while active

    [Header("Dialogue keys (DB)")]
    public string greetKey = "QuestEarly";
    public string partialKey = "QuestMid";
    public string almostKey = "QuestLate";
    public string completedKey = "QuestCompleted";
    public string noItemsKey = "NoItems";

    [Header("Hook to existing UI on this prefab")]
    public SimpleDialogueUI dialogueUI;     // SAME dialogue box already visible

    [Header("Controller Reference")]
    public KylaIntroQuestController controller;

    void Awake()
    {
        // Auto-find controller if not assigned
        if (!controller) controller = GetComponent<KylaIntroQuestController>();
        
        if (giveItemsButton)
        {
            giveItemsButton.onClick.RemoveAllListeners();
            giveItemsButton.onClick.AddListener(OnGiveItems);
        }
    }

    void OnEnable()
    {
        // Always keep UI numbers accurate (even while intro plays)
        RefreshAll();

        // 🚫 Do not bark / stage-bump until intro really finished
        if (!IntroDone()) return;

        // Greet only if the quest is active and panel is visible
        if (!IsQuestCompleted() && questActivePanel && questActivePanel.activeInHierarchy)
            Bark(greetKey);

        BumpStageIfNeeded();

        // keep button label in sync (inventory changes)
        CancelInvoke(nameof(RefreshButtonOnly));
        InvokeRepeating(nameof(RefreshButtonOnly), 0.25f, 0.25f);
    }

    void OnDisable()
    {
        CancelInvoke(nameof(RefreshButtonOnly));
        if (giveItemsButton)
            giveItemsButton.onClick.RemoveListener(OnGiveItems);
    }

    // ---------- Model ----------
    bool IntroDone() => NPCDataBridge.Instance ? NPCDataBridge.Instance.HasMetNPC(introDoneKey) : PlayerPrefs.GetInt(introDoneKey, 0) == 1;

    int TrashGiven() => QuestProgressTracker.GetInt(prefsKeyTrashGiven, 0);
    int OilGiven() => QuestProgressTracker.GetInt(prefsKeyOilGiven, 0);

    void SetTrashGiven(int v) { QuestProgressTracker.SetInt(prefsKeyTrashGiven, Mathf.Max(0, v)); }
    void SetOilGiven(int v) { QuestProgressTracker.SetInt(prefsKeyOilGiven, Mathf.Max(0, v)); }

    bool IsQuestCompleted() => TrashGiven() >= requiredTrash && OilGiven() >= requiredOil;

    int TotalProgress()   // combined donation progress, clamped to caps
    {
        int t = Mathf.Clamp(TrashGiven(), 0, requiredTrash);
        int o = Mathf.Clamp(OilGiven(), 0, requiredOil);
        return t + o;
    }

    // ---------- UI ----------
    public void RefreshAll()
    {
        bool completed = IsQuestCompleted();

        if (questCompletePanel) questCompletePanel.SetActive(completed);
        if (questActivePanel) questActivePanel.SetActive(!completed);

        int trashRemaining = Mathf.Max(0, requiredTrash - TrashGiven());
        int oilRemaining = Mathf.Max(0, requiredOil - OilGiven());

        if (trashRemainingLabel) trashRemainingLabel.text = $"{trashRemaining}";
        if (oilRemainingLabel) oilRemainingLabel.text = $"{oilRemaining}";

        RefreshButtonOnly();
    }

    void RefreshButtonOnly()
    {
        if (!giveItemsButton) return;

        if (IsQuestCompleted())
        {
            if (giveButtonLabel) giveButtonLabel.text = "Quest Completed!";
            giveItemsButton.interactable = false;
            return;
        }

        int trashAvailable = GetAvailableTrashCount();
        int oilAvailable = GetAvailableOilCount();

        if (trashAvailable == 0 && oilAvailable == 0)
        {
            if (giveButtonLabel) giveButtonLabel.text = "No Items to Give";
            giveItemsButton.interactable = false;
        }
        else
        {
            if (giveButtonLabel) giveButtonLabel.text = $"Give Items ({trashAvailable} trash, {oilAvailable} oil)";
            giveItemsButton.interactable = true;
        }
    }

    // ---------- Inventory bridge (uses your GlobalInventoryManager + GameManager lists) ----------
    int GetAvailableTrashCount()
    {
        var inv = GlobalInventoryManager.I;
        var gm = GameManager.Instance;
        if (inv == null || gm == null || gm.possibleTrash == null) return 0;

        int total = 0;
        foreach (var trash in gm.possibleTrash)
            if (trash) total += inv.GetItemCount(trash);
        return total;
    }

    int GetAvailableOilCount()
    {
        var inv = GlobalInventoryManager.I;
        var gm = GameManager.Instance;
        if (inv == null || gm == null || gm.possibleOil == null) return 0;

        int total = 0;
        foreach (var oil in gm.possibleOil)
            if (oil) total += inv.GetItemCount(oil);
        return total;
    }

    // ---------- Actions ----------
    public void OnGiveItems()
    {
        if (IsQuestCompleted()) return;

        var inv = GlobalInventoryManager.I;
        var gm = GameManager.Instance;
        if (inv == null || gm == null) return;

        int trashNeed = Mathf.Max(0, requiredTrash - TrashGiven());
        int oilNeed = Mathf.Max(0, requiredOil - OilGiven());

        int trashGivenNow = 0;
        int oilGivenNow = 0;

        // give trash
        if (trashNeed > 0 && gm.possibleTrash != null)
        {
            foreach (var trash in gm.possibleTrash)
            {
                if (!trash) continue;
                int avail = inv.GetItemCount(trash);
                int take = Mathf.Min(avail, trashNeed - trashGivenNow);
                if (take > 0)
                {
                    inv.RemoveItem(trash, take);
                    trashGivenNow += take;
                    if (trashGivenNow >= trashNeed) break;
                }
            }
        }

        // give oil
        if (oilNeed > 0 && gm.possibleOil != null)
        {
            foreach (var oil in gm.possibleOil)
            {
                if (!oil) continue;
                int avail = inv.GetItemCount(oil);
                int take = Mathf.Min(avail, oilNeed - oilGivenNow);
                if (take > 0)
                {
                    inv.RemoveItem(oil, take);
                    oilGivenNow += take;
                    if (oilGivenNow >= oilNeed) break;
                }
            }
        }

        if (trashGivenNow == 0 && oilGivenNow == 0)
        {
            Bark(noItemsKey);
            return;
        }

        // persist totals
        SetTrashGiven(TrashGiven() + trashGivenNow);
        SetOilGiven(OilGiven() + oilGivenNow);

        // stage & ui
        bool nowCompleted = IsQuestCompleted();
        RefreshAll();
        BumpStageIfNeeded();  // uses combined progress / completion

        // one-liner (choose AFTER computing nowCompleted)
        if (IntroDone() && dialogueUI && DialogueRunner.I)
        {
            if (nowCompleted) Bark(completedKey);
            else
            {
                int prog = TotalProgress();
                if (prog >= almostThreshold) Bark(almostKey);
                else if (prog >= halfwayThreshold) Bark(partialKey);
                else Bark(partialKey);
            }
        }

        if (nowCompleted)
        {
            QuestProgressTracker.SetBool(prefsKeyCompleted, true);
            
            // Notify controller that quest is completed
            if (controller) controller.OnQuestCompleted();
        }
    }

    void BumpStageIfNeeded()
    {
        var qm = QuestManager.Instance;
        if (qm == null || string.IsNullOrEmpty(questId)) return;

        int stage = qm.GetStage(questId);
        int target = stage;

        if (IsQuestCompleted()) target = Mathf.Max(target, completedStage);
        else
        {
            int prog = TotalProgress();
            if (prog >= almostThreshold) target = Mathf.Max(target, 3);
            else if (prog >= halfwayThreshold) target = Mathf.Max(target, 2);
            else if (prog > 0) target = Mathf.Max(target, 1);
        }

        if (target != stage) qm.SetStage(questId, target);
    }

    void Bark(string key)
    {
        if (string.IsNullOrEmpty(key) || dialogueUI == null) return;
        if (DialogueRunner.I) DialogueRunner.I.StartDialogueByKey("Kyla", key, dialogueUI);
    }
}

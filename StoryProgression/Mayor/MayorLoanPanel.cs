using TMPro;
using UnityEngine;
using UnityEngine.UI;
using SaveSystem;

/// <summary>
/// Handles the Mayor's ₱3000 boat loan.
/// - Stores remaining debt in PlayerPrefs (persisted).
/// - "Pay" always pays max: min(playerCoins, remainingDebt).
/// - Updates an on-screen "Remaining" label and the Pay button text.
/// - Plays the correct Mayor dialogue variant via DialogueRunner using
///   the SAME SimpleDialogueUI already on screen.
/// - Optionally updates quest stage thresholds.
/// </summary>
public class MayorLoanPanel : MonoBehaviour
{
    [Header("Debt")]
    public int totalDebt = 3000;
    public string prefsKeyDebt = "MayorLoanDebtRemaining";
    public string prefsKeyCleared = "MayorLoanCleared"; // 1 when fully paid

    [Header("Quest (optional)")]
    public string questId = "DebtsBeneathTheTide";  // match your QuestManager id
    public int halfwayThreshold = 1500;
    public int almostThreshold = 500;

    [Header("UI")]
    public TMP_Text remainingLabel;   // TMP label that shows the number only (e.g., "3000")
    public Button payButton;
    public TMP_Text payButtonLabel;

    [Header("Dialogue keys (from your DB)")]
    public string greetKey = "DebtEarly";      // opening when there is still debt
    public string partialKey = "DebtMid";        // after a partial payment
    public string almostKey = "DebtLate";       // near completion
    public string clearedKey = "DebtCleared";    // after final payment
    public string noMoneyKey = "PostDebt_Generic_01"; // when 0 coins

    [Header("Hook to existing UI on this prefab")]
    public SimpleDialogueUI dialogueUI;   // drag the SimpleDialogueUI on this same prefab

    PlayerCoinsManager Coins => PlayerCoinsManager.Instance;

    void OnEnable()
    {
        if (QuestProgressTracker.GetInt(prefsKeyDebt, -1) == -1)
            QuestProgressTracker.SetInt(prefsKeyDebt, totalDebt);

        RefreshAll();

        // Opening bark: use the SAME UI already displayed
        if (DialogueRunner.I && dialogueUI)
        {
            if (Remaining() > 0) DialogueRunner.I.StartDialogueByKey("Mayor", greetKey, dialogueUI);
            else DialogueRunner.I.StartDialogueByKey("Mayor", clearedKey, dialogueUI);
        }

        if (payButton)
        {
            payButton.onClick.RemoveAllListeners();
            payButton.onClick.AddListener(OnPay);
        }

        // Keep pay label synced with external coin changes
        InvokeRepeating(nameof(RefreshPayLabelOnly), 0.25f, 0.25f);
    }

    void OnDisable()
    {
        if (payButton) payButton.onClick.RemoveAllListeners();
        CancelInvoke(nameof(RefreshPayLabelOnly));
    }

    int Remaining() => Mathf.Max(0, QuestProgressTracker.GetInt(prefsKeyDebt, totalDebt));

    void SetRemaining(int v)
    {
        v = Mathf.Max(0, v);
        QuestProgressTracker.SetInt(prefsKeyDebt, v);
        if (v == 0) QuestProgressTracker.SetBool(prefsKeyCleared, true);
    }

    public void RefreshAll()
    {
        if (remainingLabel) remainingLabel.text = Remaining().ToString();
        RefreshPayLabelOnly();
        if (payButton) payButton.interactable = (Remaining() > 0) && (GetCoins() > 0);
    }

    void RefreshPayLabelOnly()
    {
        int toPay = Mathf.Min(Remaining(), GetCoins());
        if (payButtonLabel) payButtonLabel.text = (Remaining() > 0) ? $"Pay PHP {toPay}" : "Paid";
        if (payButton) payButton.interactable = (Remaining() > 0) && toPay > 0;
    }

    public void OnPay()
    {
        int remain = Remaining();
        int coins = GetCoins();
        int pay = Mathf.Min(remain, coins);

        if (pay <= 0)
        {
            if (DialogueRunner.I && dialogueUI)
                DialogueRunner.I.StartDialogueByKey("Mayor", noMoneyKey, dialogueUI);
            return;
        }

        // 1) Deduct coins
        AddCoins(-pay);

        // 2) Reduce debt
        remain -= pay;
        SetRemaining(remain);

        // 3) Refresh visuals + coins UI
        RefreshAll();
        RefreshCoinsUI();

        // 4) Optional quest staging
        TryUpdateQuestStage(remain);

        // 5) Mayor reacts (reusing the SAME UI)
        if (DialogueRunner.I && dialogueUI)
        {
            if (remain <= 0) DialogueRunner.I.StartDialogueByKey("Mayor", clearedKey, dialogueUI);
            else if (remain <= almostThreshold) DialogueRunner.I.StartDialogueByKey("Mayor", almostKey, dialogueUI);
            else DialogueRunner.I.StartDialogueByKey("Mayor", partialKey, dialogueUI);
        }
    }

    void TryUpdateQuestStage(int remain)
    {
        var qm = QuestManager.Instance;
        if (qm == null || string.IsNullOrEmpty(questId)) return;

        // Example mapping to your inspector:
        // 1 Started, 2 Halfway, 3 Almost done, 4 Cleared
        int stage =
            (remain <= 0) ? 4 :
            (remain <= almostThreshold) ? 3 :
            (remain <= halfwayThreshold) ? 2 : 1;

        qm.SetStage(questId, stage);
    }


    // ---------------- Coins helpers (safe even if API varies) ----------------

    int GetCoins()
    {
        var pcm = Coins;
        if (pcm == null) return 0;
        var t = pcm.GetType();
        var prop = t.GetProperty("Coins");
        if (prop != null)
        {
            var v = prop.GetValue(pcm);
            if (v is int i) return i;
        }
        var m = t.GetMethod("GetCoins");
        if (m != null)
        {
            var v = m.Invoke(pcm, null);
            if (v is int i) return i;
        }
        return 0;
    }

    void AddCoins(int delta)
    {
        var pcm = Coins; if (pcm == null) return;
        var t = pcm.GetType();
        var m = t.GetMethod("AddCoins");
        if (m != null) m.Invoke(pcm, new object[] { delta });
    }

    void RefreshCoinsUI()
    {
        var pcm = Coins; if (pcm == null) return;
        var t = pcm.GetType();
        var m = t.GetMethod("RefreshUI");
        if (m != null) m.Invoke(pcm, null);
    }
}

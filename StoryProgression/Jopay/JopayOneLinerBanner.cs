using System.Collections.Generic;
using UnityEngine;
using TMPro;

[DisallowMultipleComponent]
public class JopayOneLinerBanner : MonoBehaviour
{
    [Header("Target")]
    public TMP_Text label;                 // drag the bottom TMP here

    [Header("Behavior")]
    public bool autoOnEnable = true;
    public bool avoidImmediateRepeat = true;

    [Header("Weights")]
    [Range(0f, 1f)] public float pushRepairWhenPolluted = 0.55f; // more repair lines if bay is dirty
    [Range(0f, 1f)] public float jabAtCardingChance = 0.25f;     // sometimes call out Mang Carding

    [Header("Optional overrides (leave empty to use defaults)")]
    [TextArea] public string[] sustainLowPollution; // praise
    [TextArea] public string[] sustainHighPollution; // urge repair/eco
    [TextArea] public string[] karmaPos;  // applaud kindness/patience
    [TextArea] public string[] karmaNeg;  // nudge back to ethics
    [TextArea] public string[] repair;    // talk about maintenance/engines
    [TextArea] public string[] jabCarding;
    [TextArea] public string[] generic;

    int _lastHash;

    void OnEnable()
    {
        if (autoOnEnable) RefreshNow();
    }

    public void RefreshNow()
    {
        if (!label) return;

        var LP = sustainLowPollution?.Length > 0 ? sustainLowPollution : DefLowPoll;
        var HP = sustainHighPollution?.Length > 0 ? sustainHighPollution : DefHighPoll;
        var KP = karmaPos?.Length > 0 ? karmaPos : DefKarmaPos;
        var KN = karmaNeg?.Length > 0 ? karmaNeg : DefKarmaNeg;
        var RP = repair?.Length > 0 ? repair : DefRepair;
        var JC = jabCarding?.Length > 0 ? jabCarding : DefJabCarding;
        var GE = generic?.Length > 0 ? generic : DefGeneric;

        var gm = GameManager.Instance;
        float p = gm ? gm.pollutionLevel : 0f;   // 0..100
        float k = gm ? gm.karmaLevel : 0f;   // -100..100

        var pools = new List<string[]>();
        // Pollution: praise when low; encourage restore when high
        pools.Add(p >= 60f ? HP : LP);

        // Karma: support good, guide bad
        if (k >= 25f) pools.Add(KP);
        else if (k <= -25f) pools.Add(KN);

        // Repairs encouraged more when polluted
        if (p >= 60f && Random.value < pushRepairWhenPolluted) pools.Add(RP);

        // Sometimes call out Mang Carding
        if (Random.value < jabAtCardingChance) pools.Add(JC);

        // Always include generic
        pools.Add(GE);

        string pick = GE[Random.Range(0, GE.Length)];
        const int tries = 8;
        for (int t = 0; t < tries; t++)
        {
            var pool = pools[Random.Range(0, pools.Count)];
            if (pool == null || pool.Length == 0) continue;
            var c = pool[Random.Range(0, pool.Length)];
            if (!avoidImmediateRepeat || c.GetHashCode() != _lastHash)
            {
                pick = c; break;
            }
        }
        _lastHash = pick.GetHashCode();
        label.text = pick;
    }

    // ---------- Defaults (short, fits the box) ----------
    static readonly string[] DefLowPoll = {
        "Bay’s breathing—let’s keep it that way.",
        "Clear water runs better than any engine.",
        "Good tides today. Fish with patience."
    };
    static readonly string[] DefHighPoll = {
        "If the water coughs, fix what we can.",
        "Dirty bay, hard work—start with clean gear.",
        "Heal the sea, then the village breathes."
    };
    static readonly string[] DefKarmaPos = {
        "Steady hands save fuel and fish.",
        "Kind choices last longer than engines.",
        "You fish like you’ll be here tomorrow."
    };
    static readonly string[] DefKarmaNeg = {
        "Fast profit burns parts and bridges.",
        "Ease up—nets aren’t the only things that tear.",
        "Let’s not outrun our future."
    };
    static readonly string[] DefRepair = {
        "Tune first, sail second.",
        "Eco engines run best on respect.",
        "A quiet motor leaves fish curious.",
        "Grease small now, save big later."
    };
    static readonly string[] DefJabCarding = {
        "Carding sells noise, not engines.",
        "Cheap today, costly tomorrow—that’s Carding.",
        "His nets catch fines more than fish.",
        "If Carding swears it’s ‘eco,’ check the smoke."
    };
    static readonly string[] DefGeneric = {
        "Sustainable gear, sustainable meals.",
        "We build what we can repair.",
        "Take what returns tomorrow.",
        "I design for the bay, not against it."
    };
}

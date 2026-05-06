using System.Collections.Generic;
using UnityEngine;
using TMPro;

[DisallowMultipleComponent]
public class AndengOneLinerBanner : MonoBehaviour
{
    [Header("Target")]
    public TMP_Text label;                 // drag the bottom box TMP here

    [Header("Behavior")]
    public bool autoOnEnable = true;       // pick a line when panel opens
    [Range(0f, 1f)] public float kulasChance = 0.33f;   // chance to throw shade at Mang Kulas
    public bool avoidImmediateRepeat = true;

    // --- Optional: override pools in the inspector. If you leave them empty, defaults are used. ---
    [Header("Lines (optional overrides)")]
    [TextArea] public string[] pollutionLow;
    [TextArea] public string[] pollutionMid;
    [TextArea] public string[] pollutionHigh;
    [TextArea] public string[] karmaPos;
    [TextArea] public string[] karmaNeg;
    [TextArea] public string[] generic;
    [TextArea] public string[] onKulas;

    int _lastHash;

    void OnEnable()
    {
        if (autoOnEnable) RefreshNow();
    }

    public void RefreshNow()
    {
        if (!label) return;

        // Pull defaults if pools are empty
        var low = pollutionLow?.Length > 0 ? pollutionLow : DefaultPollutionLow;
        var mid = pollutionMid?.Length > 0 ? pollutionMid : DefaultPollutionMid;
        var high = pollutionHigh?.Length > 0 ? pollutionHigh : DefaultPollutionHigh;
        var kPos = karmaPos?.Length > 0 ? karmaPos : DefaultKarmaPos;
        var kNeg = karmaNeg?.Length > 0 ? karmaNeg : DefaultKarmaNeg;
        var gen = generic?.Length > 0 ? generic : DefaultGeneric;
        var kulas = onKulas?.Length > 0 ? onKulas : DefaultOnKulas;

        // Read world state
        var gm = GameManager.Instance;
        float p = gm ? gm.pollutionLevel : 0f;   // 0..100
        float k = gm ? gm.karmaLevel : 0f;   // -100..100

        // Build candidate pools
        var pools = new List<string[]>();

        // Pollution priority
        if (p >= 70f) pools.Add(high);
        else if (p >= 35f) pools.Add(mid);
        else pools.Add(low);

        // Karma flavor
        if (k >= 30f) pools.Add(kPos);
        else if (k <= -30f) pools.Add(kNeg);

        // Occasional Kulas jab
        if (Random.value < kulasChance) pools.Add(kulas);

        // Always include generic as a fallback
        pools.Add(gen);

        // Choose a pool, then a line
        string pick = "";
        const int maxTries = 8;
        for (int t = 0; t < maxTries; t++)
        {
            var pool = pools[Random.Range(0, pools.Count)];
            if (pool == null || pool.Length == 0) continue;
            pick = pool[Random.Range(0, pool.Length)];

            if (!avoidImmediateRepeat) break;

            int h = pick.GetHashCode();
            if (h != _lastHash) { _lastHash = h; break; }
        }

        label.text = pick ?? "";
    }

    // ======== Defaults (short lines that fit the box) ========
    static readonly string[] DefaultPollutionLow = new[]
    {
        "Water’s clear today. Keep it that way.",
        "Tide looks honest. Take only what answers.",
        "Good color on the bay—fish breathe easier."
    };

    static readonly string[] DefaultPollutionMid = new[]
    {
        "Water’s heavy—watch your nets.",
        "If the bay tastes of rust, mend your ways.",
        "Midday haze on the tide. Don’t push it."
    };

    static readonly string[] DefaultPollutionHigh = new[]
    {
        "Bay’s choking. Leave the little ones.",
        "Too much trash, too many nets.",
        "This water remembers every cut."
    };

    static readonly string[] DefaultKarmaPos = new[]
    {
        "Your hands fish gentle. I notice.",
        "Good work. Sea returns what you return.",
        "Keep that patience—it pays longer."
    };

    static readonly string[] DefaultKarmaNeg = new[]
    {
        "Quick coins fade—reefs don’t recover.",
        "Shortcuts cost the village.",
        "Ease up. We’re not alone out here."
    };

    static readonly string[] DefaultGeneric = new[]
    {
        "Price honesty higher than weight.",
        "If the line’s quiet, change the question.",
        "Mend nets before dawn; tempers before dusk.",
        "Luck is a tide, not a plan.",
        "Count fish slow; count favors slower."
    };

    static readonly string[] DefaultOnKulas = new[]
    {
        "Kulas buys anything. That’s the problem.",
        "Kulas pays quick, spends souls.",
        "Don’t follow Kulas’ ledger—follow the sea.",
        "If Kulas calls it ‘a bargain,’ the reef pays.",
        "Easy coin with Kulas; hard tomorrow for us."
    };
}

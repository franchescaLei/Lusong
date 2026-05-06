using System.Collections.Generic;
using UnityEngine;
using TMPro;

[DisallowMultipleComponent]
public class KulasOneLinerBanner : MonoBehaviour
{
    [Header("Target")]
    public TMP_Text label;                 // drag the bottom TMP here

    [Header("Behavior")]
    public bool autoOnEnable = true;
    public bool avoidImmediateRepeat = true;

    [Header("Weights")]
    [Range(0f, 1f)] public float greedBiasWhenPolluted = 0.5f;  // more greedy lines when bay is dirty
    [Range(0f, 1f)] public float jabAtAndengChance = 0.25f;     // sometimes throw shade at Andeng

    [Header("Optional overrides (leave empty to use defaults)")]
    [TextArea] public string[] greed;
    [TextArea] public string[] pollutionLow;
    [TextArea] public string[] pollutionHigh;
    [TextArea] public string[] karmaPos;
    [TextArea] public string[] karmaNeg;
    [TextArea] public string[] jabAndeng;
    [TextArea] public string[] generic;

    int _lastHash;

    void OnEnable()
    {
        if (autoOnEnable) RefreshNow();
    }

    public void RefreshNow()
    {
        if (!label) return;

        // pools with defaults
        var G = greed?.Length > 0 ? greed : DefGreed;
        var PL = pollutionLow?.Length > 0 ? pollutionLow : DefPollutionLow;
        var PH = pollutionHigh?.Length > 0 ? pollutionHigh : DefPollutionHigh;
        var KP = karmaPos?.Length > 0 ? karmaPos : DefKarmaPos;
        var KN = karmaNeg?.Length > 0 ? karmaNeg : DefKarmaNeg;
        var JA = jabAndeng?.Length > 0 ? jabAndeng : DefJabAndeng;
        var GE = generic?.Length > 0 ? generic : DefGeneric;

        var gm = GameManager.Instance;
        float p = gm ? gm.pollutionLevel : 0f;    // 0..100
        float k = gm ? gm.karmaLevel : 0f;    // -100..100

        var pools = new List<string[]>();
        // Pollution slant
        pools.Add(p >= 60f ? PH : PL);

        // Karma flavor (Kulas flips it—he praises bad karma, mocks good)
        if (k <= -20f) pools.Add(KN);
        else if (k >= 20f) pools.Add(KP);

        // Greed bias if polluted
        if (p >= 60f && Random.value < greedBiasWhenPolluted) pools.Add(G);

        // Shade Andeng sometimes
        if (Random.value < jabAtAndengChance) pools.Add(JA);

        // Always add generic
        pools.Add(GE);

        // pick
        string pick = GE[Random.Range(0, GE.Length)];
        const int tries = 8;
        for (int t = 0; t < tries; t++)
        {
            var pool = pools[Random.Range(0, pools.Count)];
            if (pool == null || pool.Length == 0) continue;
            var candidate = pool[Random.Range(0, pool.Length)];
            if (!avoidImmediateRepeat || candidate.GetHashCode() != _lastHash)
            {
                pick = candidate;
                break;
            }
        }
        _lastHash = pick.GetHashCode();
        label.text = pick;
    }

    // ---------- Defaults (short; fits the box) ----------
    static readonly string[] DefGreed = {
        "Money’s a net—cast it wide.",
        "Weight first, questions never.",
        "Bring the rare ones. I pay rarer.",
        "Coin doesn’t ask how you caught it."
    };
    static readonly string[] DefPollutionLow = {
        "Bay looks clean—boring. Make it interesting.",
        "Clear water, cheap prices. Tsk.",
        "Sea’s gentle. Profit isn’t."
    };
    static readonly string[] DefPollutionHigh = {
        "Smell that? That’s discounts.",
        "Dead reef, live wallet.",
        "Trash in, cash out."
    };
    static readonly string[] DefKarmaPos = {
        "Good boy today? My loss.",
        "Saints don’t eat well.",
        "Honest fish? Honest poverty."
    };
    static readonly string[] DefKarmaNeg = {
        "Now that’s hustle.",
        "Rules bend; coins stack.",
        "Nets tight, mouth shut—deal."
    };
    static readonly string[] DefJabAndeng = {
        "Andeng cries; I buy.",
        "Her rules, my customers.",
        "Let saints starve—I’ll pay you."
    };
    static readonly string[] DefGeneric = {
        "I buy what others won’t.",
        "No lecture, just ledger.",
        "Bring more. Don’t ask.",
        "Heavy buckets, heavier payout."
    };
}

using System.Collections.Generic;
using UnityEngine;
using TMPro;

[DisallowMultipleComponent]
public class CardingOneLinerBanner : MonoBehaviour
{
    [Header("Target")]
    public TMP_Text label;                 // drag the bottom TMP here

    [Header("Behavior")]
    public bool autoOnEnable = true;
    public bool avoidImmediateRepeat = true;

    [Header("Weights")]
    [Range(0f, 1f)] public float hypeCheapWhenPolluted = 0.55f; // more hype when bay is dirty
    [Range(0f, 1f)] public float jabAtJopayChance = 0.25f;      // sometimes mock Jopay

    [Header("Optional overrides (leave empty to use defaults)")]
    [TextArea] public string[] cheapFast;        // pushes cheap engines / illegal nets (no how-to)
    [TextArea] public string[] pollutionLow;     // grumbles when bay is clean
    [TextArea] public string[] pollutionHigh;    // celebrates when bay is dirty
    [TextArea] public string[] karmaPos;         // mocks good karma
    [TextArea] public string[] karmaNeg;         // praises cutthroat
    [TextArea] public string[] jabJopay;         // shade at Jopay
    [TextArea] public string[] generic;          // baseline patter

    int _lastHash;

    void OnEnable()
    {
        if (autoOnEnable) RefreshNow();
    }

    public void RefreshNow()
    {
        if (!label) return;

        var CF = cheapFast?.Length > 0 ? cheapFast : DefCheapFast;
        var PL = pollutionLow?.Length > 0 ? pollutionLow : DefPollutionLow;
        var PH = pollutionHigh?.Length > 0 ? pollutionHigh : DefPollutionHigh;
        var KP = karmaPos?.Length > 0 ? karmaPos : DefKarmaPos;
        var KN = karmaNeg?.Length > 0 ? karmaNeg : DefKarmaNeg;
        var JJ = jabJopay?.Length > 0 ? jabJopay : DefJabJopay;
        var GE = generic?.Length > 0 ? generic : DefGeneric;

        var gm = GameManager.Instance;
        float p = gm ? gm.pollutionLevel : 0f;   // 0..100
        float k = gm ? gm.karmaLevel : 0f;   // -100..100

        var pools = new List<string[]>();
        // Pollution slant
        pools.Add(p >= 60f ? PH : PL);

        // Karma flavor (Carding flips it—mocks good karma, praises bad)
        if (k >= 25f) pools.Add(KP);
        else if (k <= -25f) pools.Add(KN);

        // Hype cheap/fast more when polluted
        if (p >= 60f && Random.value < hypeCheapWhenPolluted) pools.Add(CF);

        // Sometimes jab Jopay
        if (Random.value < jabAtJopayChance) pools.Add(JJ);

        // Always include generic
        pools.Add(GE);

        string pick = GE[Random.Range(0, GE.Length)];
        const int tries = 8;
        for (int t = 0; t < tries; t++)
        {
            var pool = pools[Random.Range(0, pools.Count)];
            if (pool == null || pool.Length == 0) continue;
            var c = pool[Random.Range(0, pool.Length)];
            if (!avoidImmediateRepeat || c.GetHashCode() != _lastHash) { pick = c; break; }
        }
        _lastHash = pick.GetHashCode();
        label.text = pick;
    }

    // ---------- Defaults (short, fits the box) ----------
    static readonly string[] DefCheapFast = {
        "Cheap today, rich tonight.",
        "Loud motors, louder profits.",
        "Net it all—count it later.",
        "Fast parts, faster payout."
    };
    static readonly string[] DefPollutionLow = {
        "Bay’s too clear—must be slow season.",
        "Clean water, quiet coins.",
        "Nice view, thin wallet."
    };
    static readonly string[] DefPollutionHigh = {
        "Smog on the tide—sales in the bag.",
        "Dirty bay, busy shop.",
        "If it smokes, it pays."
    };
    static readonly string[] DefKarmaPos = {
        "Playing saint again? Cute.",
        "Good deeds don’t fuel engines.",
        "Honest fish, hungry pockets."
    };
    static readonly string[] DefKarmaNeg = {
        "Now that’s business.",
        "Bend rules, stack bills.",
        "Grease the gears, not the conscience."
    };
    static readonly string[] DefJabJopay = {
        "Jopay sells sermons; I sell results.",
        "Eco this, eco that—does eco pay rent?",
        "Her engines whisper; mine deliver.",
        "She fixes futures. I fix today."
    };
    static readonly string[] DefGeneric = {
        "No questions, just receipts.",
        "If it runs, it earns.",
        "Break even? Break limits.",
        "Heavy hands, heavy profit."
    };
}

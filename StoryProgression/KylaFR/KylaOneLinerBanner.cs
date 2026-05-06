using System.Collections.Generic;
using UnityEngine;
using TMPro;

[DisallowMultipleComponent]
public class KylaOneLinerBanner : MonoBehaviour
{
    [Header("Target")]
    public TMP_Text label;                 // drag Kyla's bottom TMP here
    public SimpleDialogueUI dialogueUI;    // alternative: use dialogue system

    [Header("Behavior")]
    public bool autoOnEnable = true;
    public bool avoidImmediateRepeat = true;

    [Header("Weights")]
    [Range(0f, 1f)] public float pushActionWhenPolluted = 0.55f; // more �what to do now� lines if bay is dirty
    [Range(0f, 1f)] public float lawFactChance = 0.40f;          // how often to surface law facts
    [Range(0f, 1f)] public float recycleTipChance = 0.50f;       // how often to surface recycling tips

    [Header("Optional overrides (leave empty to use defaults)")]
    [TextArea] public string[] sustainLowPollution;   // praise/keep-it-up
    [TextArea] public string[] sustainHighPollution;  // urge concrete eco-actions
    [TextArea] public string[] karmaPos;              // applaud kindness/ethics
    [TextArea] public string[] karmaNeg;              // nudge back to ethics
    [TextArea] public string[] lawFacts;              // short PH law facts (verify per build if needed)
    [TextArea] public string[] recycleTips;           // reduce/reuse/recycle guidance
    [TextArea] public string[] oceanFacts;            // ocean protection facts
    [TextArea] public string[] generic;               // catch-all

    int _lastHash;

    void OnEnable()
    {
        if (autoOnEnable) RefreshNow();
    }

    public void RefreshNow()
    {
        if (!label && !dialogueUI) return;
        
        ShowRandomOneLiner();
    }
    
    /// <summary>
    /// Show a random one-liner based on current game state
    /// </summary>
    public void ShowRandomOneLiner()
    {
        if (!label && !dialogueUI) return;

        var LP = sustainLowPollution?.Length > 0 ? sustainLowPollution : DefLowPoll;
        var HP = sustainHighPollution?.Length > 0 ? sustainHighPollution : DefHighPoll;
        var KP = karmaPos?.Length > 0 ? karmaPos : DefKarmaPos;
        var KN = karmaNeg?.Length > 0 ? karmaNeg : DefKarmaNeg;
        var LF = lawFacts?.Length > 0 ? lawFacts : DefLawFacts;
        var RT = recycleTips?.Length > 0 ? recycleTips : DefRecycleTips;
        var OF = oceanFacts?.Length > 0 ? oceanFacts : DefOceanFacts;
        var GE = generic?.Length > 0 ? generic : DefGeneric;

        var gm = GameManager.Instance;
        float p = gm ? gm.pollutionLevel : 0f;   // 0..100
        float k = gm ? gm.karmaLevel : 0f;       // -100..100

        var pools = new List<string[]>();

        // Pollution gating: praise when low; push action when high
        pools.Add(p >= 60f ? HP : LP);

        // Karma flavor
        if (k >= 25f) pools.Add(KP);
        else if (k <= -25f) pools.Add(KN);

        // When polluted, increase actionable tips
        if (p >= 60f && Random.value < pushActionWhenPolluted) pools.Add(RT);

        // Surface law facts and recycling tips periodically
        if (Random.value < lawFactChance) pools.Add(LF);
        if (Random.value < recycleTipChance) pools.Add(RT);

        // Always include ocean facts + generic
        pools.Add(OF);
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
        
        // Display in label if available
        if (label) label.text = pick;
        
        // Display in dialogue system if available
        if (dialogueUI)
        {
            // Use the dialogue system to show the one-liner
            dialogueUI.Open_simple(pick, null, null, null);
        }
    }
    
    /// <summary>
    /// Show a specific category of one-liner
    /// </summary>
    public void ShowOneLinerCategory(OneLinerCategory category)
    {
        if (!label && !dialogueUI) return;
        
        string[] lines = category switch
        {
            OneLinerCategory.LowPollution => sustainLowPollution?.Length > 0 ? sustainLowPollution : DefLowPoll,
            OneLinerCategory.HighPollution => sustainHighPollution?.Length > 0 ? sustainHighPollution : DefHighPoll,
            OneLinerCategory.PositiveKarma => karmaPos?.Length > 0 ? karmaPos : DefKarmaPos,
            OneLinerCategory.NegativeKarma => karmaNeg?.Length > 0 ? karmaNeg : DefKarmaNeg,
            OneLinerCategory.LawFacts => lawFacts?.Length > 0 ? lawFacts : DefLawFacts,
            OneLinerCategory.RecycleTips => recycleTips?.Length > 0 ? recycleTips : DefRecycleTips,
            OneLinerCategory.OceanFacts => oceanFacts?.Length > 0 ? oceanFacts : DefOceanFacts,
            OneLinerCategory.Generic => generic?.Length > 0 ? generic : DefGeneric,
            _ => DefGeneric
        };
        
        if (lines.Length == 0) return;
        
        string pick = lines[Random.Range(0, lines.Length)];
        
        // Display in label if available
        if (label) label.text = pick;
        
        // Display in dialogue system if available
        if (dialogueUI)
        {
            dialogueUI.Open_simple(pick, null, null, null);
        }
    }
    
    public enum OneLinerCategory
    {
        LowPollution,
        HighPollution,
        PositiveKarma,
        NegativeKarma,
        LawFacts,
        RecycleTips,
        OceanFacts,
        Generic
    }

    // -------- Defaults (short, fits the one-liner box) --------
    static readonly string[] DefLowPoll = {
        "The bay looks clearer, let's keep plastics out of it.",
        "Clean shores mean safer nets and boats.",
        "Nice work! Small cleanups stack into big wins."
    };

    static readonly string[] DefHighPoll = {
        "Cloudy water? Bag the trash and sort it, start at the dock.",
        "Oil sheen? Don't run the motor, report and contain first.",
        "Fix the leak, then fish. Sea first, profit follows."
    };

    static readonly string[] DefKarmaPos = {
        "Kind choices ripple, thanks for sorting and sharing.",
        "You fish like a steward, not just a visitor.",
        "Teaching others multiplies your impact."
    };

    static readonly string[] DefKarmaNeg = {
        "Shortcuts drift, responsibility anchors us.",
        "Lets not trade today's catch for tomorrow's empty nets.",
        "We protect what we depend on."
    };

    // Keep each law fact < ~90 chars; avoid legalese; verify in your build notes if you surface RA numbers.
    static readonly string[] DefLawFacts = {
        "PH Solid Waste law: segregate at source; littering and open dumping are penalized.",
        "Clean Water rules: dumping waste into rivers or seas can lead to fines.",
        "Illegal fishing harms reefs and livelihoods, authorities can seize gear and vessels.",
        "Marine wildlife is protected, endangered species must never be sold."
    };

    static readonly string[] DefRecycleTips = {
        "Rinse bottles; remove caps if your MRF needs them separate.",
        "Keep wet organics away from recyclables to avoid contamination.",
        "Bring used oil to a collection point, never pour into drains.",
        "Pack plastics in sacks; label by type if your MRF requests it."
    };

    static readonly string[] DefOceanFacts = {
        "Most ocean trash starts on land, ditches lead to seas.",
        "Clean mangroves shelter young fish, trash chokes their roots.",
        "Microplastics enter fish guts; prevention starts with sorting.",
        "A healthy reef feeds a whole barangay."
    };

    static readonly string[] DefGeneric = {
        "Recycle what you can, refuse what you don't need.",
        "Lets turn waste into resources, start with one sorted bag.",
        "Teach one neighbor today; the bay will feel it.",
        "Small habits steer big tides."
    };
}

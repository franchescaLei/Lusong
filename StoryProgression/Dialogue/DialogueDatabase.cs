using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "DialogueDatabase", menuName = "Lusong/Dialogue/Database")]
public class DialogueDatabase : ScriptableObject
{
    public List<NPCDialogue> npcs = new();
    public NPCDialogue Get(string npcId) => npcs.Find(n => n != null && n.npcId == npcId);

}

[Serializable]
public class NPCDialogue
{
    [Tooltip("Stable key you’ll call from buttons, e.g. Mayor, Andeng, Jopay…")]
    public string npcId;

    [Tooltip("PlayerPrefs key for first-meet. Tip: prefix by island, e.g. Met_Siargao_Mayor")]
    public string firstMeetKey;

    [Tooltip("All barks/variants for this NPC. First matching conditions wins.")]
    public List<DialogueVariant> variants = new();
}

[Serializable]
public class DialogueVariant
{
    [Tooltip("Optional label, e.g. FirstMeet, DebtEarly, PollutionHigh…")]
    public string key;

    [Tooltip("Lines to show in order.")]
    [TextArea(2, 5)] public string[] lines;

    [Tooltip("Optional choices (first-meet only). Leave empty for one-way talk.")]
    public List<DialogueChoice> choices;

    [Tooltip("All conditions must pass for this variant to be eligible.")]
    public List<ConditionSpec> conditions;

    [Tooltip("Actions fired after this variant fully finishes (or after a choice is taken).")]
    public List<ActionSpec> onEnd;

    [Tooltip("If multiple variants pass, higher weight is more likely.")]
    public int weight = 1;
}

[Serializable]
public class DialogueChoice
{
    public string text;                     // what the player clicks
    [TextArea(2, 5)] public string[] reply;  // short NPC response after choosing
    public List<ActionSpec> onChoose;       // fire actions when picked
}

public enum ConditionType
{
    Always,
    FirstMeetIsTrue,            // uses NPCDialogue.firstMeetKey
    FirstMeetIsFalse,           // ””
    QuestStageAtLeast,          // intValue
    QuestStageAtMost,           // intValue
    PollutionAtLeast,           // intValue (0-100)
    PollutionAtMost,            // intValue
    FlagTrue,                   // keyOrId
    FlagFalse                   // keyOrId
}

[Serializable]
public class ConditionSpec
{
    public ConditionType type = ConditionType.Always;
    public string keyOrId;  // firstMeet key, questId, or custom PlayerPrefs key
    public int intValue;    // stage or threshold
}

public enum ActionType
{
    None,
    MarkFirstMeetTrue,       // uses NPCDialogue.firstMeetKey
    SetFlagTrue,             // keyOrId
    StartQuest,              // keyOrId = questId
    SetQuestStage,           // keyOrId = questId, intValue = stage
    AdvanceQuest,            // keyOrId = questId, +1
    GiveCoins,               // intValue = amount
    OpenShopPanel,           // keyOrId = resource/path if you want
    OpenPrefab,              // keyOrId = prefab address/path (optional)
}

[Serializable]
public class ActionSpec
{
    public ActionType type = ActionType.None;
    public string keyOrId;
    public int intValue;
}

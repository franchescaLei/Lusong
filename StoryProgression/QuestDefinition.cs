using UnityEngine;

[System.Serializable]
public class QuestDefinition
{
    [Tooltip("Stable key, e.g. \"Main\"")]
    public string id = "Main";

    [Tooltip("Pretty name for UI/journal")]
    public string displayName = "Main Quest";

    [Min(0)]
    [Tooltip("Max legal stage (optional; used only to clamp SetStage/Advance)")]
    public int maxStage = 10;

    [Tooltip("Optional labels per stage (index = stage)")]
    public string[] stageLabels;
}

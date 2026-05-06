using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// ScriptableObject that acts as a container for all AchievementData assets.
/// Used by CodexPanelController to populate the achievements tab.
/// </summary>
[CreateAssetMenu(fileName = "Achievement Database", menuName = "Game/Achievement Database")]
public class AchievementDatabase : ScriptableObject
{
    [Header("All Achievements")]
    [Tooltip("List of all achievement data assets in the game.")]
    public List<AchievementData> allAchievements = new List<AchievementData>();
}
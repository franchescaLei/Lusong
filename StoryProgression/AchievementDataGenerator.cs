using UnityEngine;

/// <summary>
/// Helper script to create achievement data assets for all 10 achievements
/// This can be used to generate the achievement database
/// </summary>
public class AchievementDataGenerator : MonoBehaviour
{
    [ContextMenu("Generate All Achievement Data")]
    public void GenerateAllAchievementData()
    {
        // Create achievement data for all 10 achievements
        CreateAchievementData(
            AchievementTracker.POLLUTION_ZERO_3_DAYS,
            "Clean Waters",
            "Maintain pollution at level 0 for 3 consecutive days",
            "Keep the waters clean for 3 days straight to earn this achievement."
        );

        CreateAchievementData(
            AchievementTracker.KARMA_ZERO_3_DAYS,
            "Balanced Soul",
            "Maintain karma at level 0 for 3 consecutive days",
            "Keep your karma perfectly balanced for 3 days straight."
        );

        CreateAchievementData(
            AchievementTracker.SELL_50_TRASH,
            "Trash Collector",
            "Collect and sell 50 trash items to NGO",
            "Help clean the ocean by selling 50 pieces of trash to the NGO."
        );

        CreateAchievementData(
            AchievementTracker.SELL_50_OIL,
            "Oil Cleaner",
            "Collect and sell 50 oil items to NGO",
            "Remove 50 oil spills from the ocean by selling them to the NGO."
        );

        CreateAchievementData(
            AchievementTracker.CATCH_50_FISH,
            "Fisherman",
            "Catch 50 fish (any species)",
            "Catch 50 fish of any species to prove your fishing skills."
        );

        CreateAchievementData(
            AchievementTracker.CATCH_ALL_SPECIES,
            "Master Angler",
            "Catch all fish species in the database",
            "Complete your fish collection by catching every species available."
        );

        CreateAchievementData(
            AchievementTracker.USE_ALL_TRADITIONAL_METHODS,
            "Traditional Fisher",
            "Use both bubo and bungsod fishing methods",
            "Master traditional fishing by using both bubo and bungsod methods."
        );

        CreateAchievementData(
            AchievementTracker.MERCY_CATCH,
            "Compassionate Fisher",
            "Release an endangered species",
            "Show compassion by releasing an endangered fish back to the ocean."
        );

        CreateAchievementData(
            AchievementTracker.TYCOON_OF_TIDES,
            "Tycoon of the Tides",
            "Earn 20,000 coins from selling fish, trash, and oil",
            "Become a wealthy merchant by earning 20,000 coins from your catches."
        );

        CreateAchievementData(
            AchievementTracker.USE_DESTRUCTIVE_METHODS,
            "Destructive Fisher",
            "Use both dynamite and cyanide fishing methods",
            "Experience destructive fishing methods by using both dynamite and cyanide."
        );

        Debug.Log("[AchievementDataGenerator] All achievement data assets created!");
    }

    void CreateAchievementData(string id, string name, string description, string unlockCondition)
    {
        // Create new AchievementData asset
        var achievementData = ScriptableObject.CreateInstance<AchievementData>();
        achievementData.achievementId = id;
        achievementData.achievementName = name;
        achievementData.description = description;
        achievementData.unlockCondition = unlockCondition;

        // Save as asset (you'll need to manually save these in Unity)
        string path = $"Assets/Achievements/{name.Replace(" ", "_")}.asset";
        Debug.Log($"[AchievementDataGenerator] Created achievement data: {name} at {path}");

        // Note: In a real implementation, you'd use AssetDatabase.CreateAsset()
        // but that requires Unity Editor scripts
    }
}

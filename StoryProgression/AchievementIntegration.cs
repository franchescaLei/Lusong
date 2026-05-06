using UnityEngine;

/// <summary>
/// MonoBehaviour that acts as a central point for achievement tracking integration.
/// Subscribes to game events and calls appropriate AchievementTracker methods.
/// </summary>
public class AchievementIntegration : MonoBehaviour
{
    public static AchievementIntegration Instance { get; private set; }

    private void Awake()
    {
        // Singleton pattern
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        // Subscribe to GameManager events if available
        var gameManager = GameManager.Instance;
        if (gameManager != null)
        {
            // Subscribe to day progression events
            // Note: You may need to add these events to GameManager if they don't exist
        }
    }

    // =============== Public Methods for Game Systems to Call ===============

    /// <summary>
    /// Called when a new day progresses. Checks streak-based achievements.
    /// </summary>
    public void OnDayProgressed()
    {
        // Update pollution and karma streaks based on current levels
        var gameManager = GameManager.Instance;
        if (gameManager != null)
        {
            AchievementTracker.UpdatePollutionStreak(gameManager.pollutionLevel);
            AchievementTracker.UpdateKarmaStreak(gameManager.karmaLevel);
        }
        
        // Check pollution and karma streaks
        AchievementTracker.CheckPollutionStreak();
        AchievementTracker.CheckKarmaStreak();
    }

    /// <summary>
    /// Called when a fish is caught (from FishCatchUI or fishing minigame)
    /// </summary>
    public void OnFishCaught(FishData fishData)
    {
        if (fishData != null)
        {
            AchievementTracker.OnFishCaught(fishData);
        }
    }

    /// <summary>
    /// Called when an endangered fish is released (from FishCatchUI)
    /// </summary>
    public void OnEndangeredFishReleased(FishData fishData)
    {
        if (fishData != null)
        {
            AchievementTracker.OnEndangeredReleased(fishData);
        }
    }

    /// <summary>
    /// Called when trash is sold to NGO
    /// </summary>
    public void OnTrashSold(int amount = 1)
    {
        AchievementTracker.OnTrashSold(amount);
    }

    /// <summary>
    /// Called when oil is sold to NGO
    /// </summary>
    public void OnOilSold(int amount = 1)
    {
        AchievementTracker.OnOilSold(amount);
    }

    /// <summary>
    /// Called when fish are sold (for 50 fish achievement)
    /// </summary>
    public void OnFishSold(int amount = 1)
    {
        AchievementTracker.OnFishSold(amount);
    }

    /// <summary>
    /// Called when coins are earned from selling items
    /// </summary>
    public void OnCoinsEarnedFromSelling(int coinsEarned)
    {
        AchievementTracker.OnCoinsEarnedFromSelling(coinsEarned);
    }

    /// <summary>
    /// Called when a traditional fishing method is used (bubo, bungsod)
    /// </summary>
    public void OnTraditionalFishingMethodUsed(RigGearKind method)
    {
        AchievementTracker.OnTraditionalMethodUsed(method);
    }

    /// <summary>
    /// Called when a destructive fishing method is used (dynamite, cyanide)
    /// </summary>
    public void OnDestructiveFishingMethodUsed(RigGearKind method)
    {
        AchievementTracker.OnDestructiveMethodUsed(method);
    }

    // =============== Debug Methods ===============

    /// <summary>
    /// Debug method to test achievement unlocking
    /// </summary>
    [ContextMenu("Test Unlock All Achievements")]
    public void TestUnlockAllAchievements()
    {
        AchievementTracker.UnlockAchievement(AchievementTracker.POLLUTION_ZERO_3_DAYS);
        AchievementTracker.UnlockAchievement(AchievementTracker.KARMA_ZERO_3_DAYS);
        AchievementTracker.UnlockAchievement(AchievementTracker.SELL_50_TRASH);
        AchievementTracker.UnlockAchievement(AchievementTracker.SELL_50_OIL);
        AchievementTracker.UnlockAchievement(AchievementTracker.CATCH_50_FISH);
        AchievementTracker.UnlockAchievement(AchievementTracker.CATCH_ALL_SPECIES);
        AchievementTracker.UnlockAchievement(AchievementTracker.USE_ALL_TRADITIONAL_METHODS);
        AchievementTracker.UnlockAchievement(AchievementTracker.MERCY_CATCH);
        AchievementTracker.UnlockAchievement(AchievementTracker.TYCOON_OF_TIDES);
        AchievementTracker.UnlockAchievement(AchievementTracker.USE_DESTRUCTIVE_METHODS);
        Debug.Log("[AchievementIntegration] All achievements unlocked for testing!");
    }

    /// <summary>
    /// Debug method to reset all achievements
    /// </summary>
    [ContextMenu("Reset All Achievements")]
    public void ResetAllAchievements()
    {
        AchievementTracker.ResetAllAchievements();
        Debug.Log("[AchievementIntegration] All achievements reset!");
    }
}
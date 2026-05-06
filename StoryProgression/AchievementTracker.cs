using UnityEngine;

/// <summary>
/// Static class that manages achievement tracking and unlocking.
/// Uses PlayerPrefs for persistent storage across game sessions.
/// </summary>
public static class AchievementTracker
{
    // Events for notification system
    public static event System.Action<string> OnAchievementUnlocked;
    // Achievement IDs - must match the achievementId field in AchievementData assets
    public const string POLLUTION_ZERO_3_DAYS = "pollution_zero_3_days";
    public const string KARMA_ZERO_3_DAYS = "karma_zero_3_days"; // Now requires karma < 15 for 3 days
    public const string SELL_50_TRASH = "sell_50_trash";
    public const string SELL_50_OIL = "sell_50_oil";
    public const string CATCH_50_FISH = "catch_50_fish";
    public const string CATCH_ALL_SPECIES = "catch_all_species";
    public const string USE_ALL_TRADITIONAL_METHODS = "use_all_traditional_methods";
    public const string MERCY_CATCH = "mercy_catch";
    public const string TYCOON_OF_TIDES = "tycoon_of_tides";
    public const string USE_DESTRUCTIVE_METHODS = "use_destructive_methods";

    /// <summary>
    /// Gets the slot-specific prefix for achievement keys
    /// </summary>
    static string SlotPrefix
    {
        get
        {
            int slot = 1;
            try { slot = Mathf.Clamp(GameLoadRequest.SelectedSlot, 1, 3); }
            catch { slot = 1; }
            return $"S{slot}_";
        }
    }

    /// <summary>
    /// Unlocks an achievement by setting its PlayerPrefs flag to true.
    /// </summary>
    /// <param name="achievementId">The unique ID of the achievement to unlock</param>
    public static void UnlockAchievement(string achievementId)
    {
        PlayerPrefs.SetInt($"{SlotPrefix}achievement_{achievementId}", 1);
        PlayerPrefs.Save();
        Debug.Log($"Achievement unlocked: {achievementId} (slot {GameLoadRequest.SelectedSlot})");
        
        // Trigger notification event
        OnAchievementUnlocked?.Invoke(achievementId);
    }

    /// <summary>
    /// Checks if an achievement is unlocked by reading from PlayerPrefs.
    /// </summary>
    /// <param name="achievementId">The unique ID of the achievement to check</param>
    /// <returns>True if the achievement is unlocked, false otherwise</returns>
    public static bool IsUnlocked(string achievementId)
    {
        return PlayerPrefs.GetInt($"{SlotPrefix}achievement_{achievementId}", 0) == 1;
    }

    /// <summary>
    /// Updates pollution streak based on current pollution level (below 15% = good day).
    /// </summary>
    public static void UpdatePollutionStreak(float currentPollution)
    {
        if (IsUnlocked(POLLUTION_ZERO_3_DAYS)) return;

        int currentStreak = GetPollutionStreak();
        
        if (currentPollution < 15f)
        {
            // Good day - increment streak
            currentStreak++;
            SetPollutionStreak(currentStreak);
            Debug.Log($"[AchievementTracker] Pollution streak: {currentStreak} days (pollution: {currentPollution:F1}%)");
        }
        else
        {
            // Bad day - reset streak
            if (currentStreak > 0)
            {
                SetPollutionStreak(0);
                Debug.Log($"[AchievementTracker] Pollution streak reset (pollution: {currentPollution:F1}%)");
            }
        }
    }

    /// <summary>
    /// Checks pollution streak achievement (3 consecutive days at pollution level below 15%).
    /// </summary>
    public static void CheckPollutionStreak()
    {
        if (IsUnlocked(POLLUTION_ZERO_3_DAYS)) return;

        int currentStreak = GetPollutionStreak();
        if (currentStreak >= 3)
        {
            UnlockAchievement(POLLUTION_ZERO_3_DAYS);
        }
    }

    /// <summary>
    /// Updates karma streak based on current karma level (below 15 = good day).
    /// </summary>
    public static void UpdateKarmaStreak(float currentKarma)
    {
        if (IsUnlocked(KARMA_ZERO_3_DAYS)) return;

        int currentStreak = GetKarmaStreak();
        
        if (currentKarma < 15f)
        {
            // Good day - increment streak
            currentStreak++;
            SetKarmaStreak(currentStreak);
            Debug.Log($"[AchievementTracker] Karma streak: {currentStreak} days (karma: {currentKarma:F1})");
        }
        else
        {
            // Bad day - reset streak
            if (currentStreak > 0)
            {
                SetKarmaStreak(0);
                Debug.Log($"[AchievementTracker] Karma streak reset (karma: {currentKarma:F1})");
            }
        }
    }

    /// <summary>
    /// Checks karma streak achievement (3 consecutive days at karma level below 15).
    /// </summary>
    public static void CheckKarmaStreak()
    {
        if (IsUnlocked(KARMA_ZERO_3_DAYS)) return;

        int currentStreak = GetKarmaStreak();
        if (currentStreak >= 3)
        {
            UnlockAchievement(KARMA_ZERO_3_DAYS);
        }
    }

    /// <summary>
    /// Tracks trash sold to NGO and checks if 50 trash achievement is unlocked.
    /// </summary>
    /// <param name="amount">Number of trash items sold</param>
    public static void OnTrashSold(int amount = 1)
    {
        if (IsUnlocked(SELL_50_TRASH)) return;

        int currentCount = GetTrashSoldCount();
        currentCount += amount;
        SetTrashSoldCount(currentCount);

        if (currentCount >= 50)
        {
            UnlockAchievement(SELL_50_TRASH);
        }
    }

    /// <summary>
    /// Tracks oil sold to NGO and checks if 50 oil achievement is unlocked.
    /// </summary>
    /// <param name="amount">Number of oil items sold</param>
    public static void OnOilSold(int amount = 1)
    {
        if (IsUnlocked(SELL_50_OIL)) return;

        int currentCount = GetOilSoldCount();
        currentCount += amount;
        SetOilSoldCount(currentCount);

        if (currentCount >= 50)
        {
            UnlockAchievement(SELL_50_OIL);
        }
    }

    /// <summary>
    /// Tracks fish sold and checks if 50 fish achievement is unlocked.
    /// </summary>
    /// <param name="amount">Number of fish items sold</param>
    public static void OnFishSold(int amount = 1)
    {
        if (IsUnlocked(CATCH_50_FISH)) return;

        int currentCount = GetFishSoldCount();
        currentCount += amount;
        SetFishSoldCount(currentCount);

        if (currentCount >= 50)
        {
            UnlockAchievement(CATCH_50_FISH);
        }
    }

    /// <summary>
    /// Tracks fish caught and checks if 50 fish achievement is unlocked.
    /// </summary>
    /// <param name="fishData">The fish data of the caught fish</param>
    public static void OnFishCaught(FishData fishData)
    {
        if (IsUnlocked(CATCH_50_FISH)) return;

        int currentCount = GetFishCaughtCount();
        currentCount++;
        SetFishCaughtCount(currentCount);

        if (currentCount >= 50)
        {
            UnlockAchievement(CATCH_50_FISH);
        }

        // Also check if all species caught
        CheckAllSpeciesCaught();
    }

    /// <summary>
    /// Checks if all fish species have been caught at least once.
    /// </summary>
    public static void CheckAllSpeciesCaught()
    {
        if (IsUnlocked(CATCH_ALL_SPECIES)) return;

        FishDatabase fishDb = FindFishDatabase();
        if (fishDb == null) return;

        bool allCaught = true;
        foreach (FishData fish in fishDb.allFish)
        {
            if (!IsFishSpeciesCaught(fish.idKey))
            {
                allCaught = false;
                break;
            }
        }

        if (allCaught)
        {
            UnlockAchievement(CATCH_ALL_SPECIES);
        }
    }

    /// <summary>
    /// Tracks traditional fishing method usage (bubo, bungsod, legal lambat).
    /// </summary>
    /// <param name="method">The fishing method used</param>
    public static void OnTraditionalMethodUsed(RigGearKind method)
    {
        if (IsUnlocked(USE_ALL_TRADITIONAL_METHODS)) return;

        if (method == RigGearKind.SmallBubo)
        {
            PlayerPrefs.SetInt($"{SlotPrefix}used_small_bubo", 1);
        }
        else if (method == RigGearKind.Bungsod)
        {
            PlayerPrefs.SetInt($"{SlotPrefix}used_bungsod", 1);
        }
        else if (method == RigGearKind.LambatLegal)
        {
            PlayerPrefs.SetInt($"{SlotPrefix}used_legal_lambat", 1);
        }

        // Check if all three traditional methods have been used
        if (PlayerPrefs.GetInt($"{SlotPrefix}used_small_bubo", 0) == 1 &&
            PlayerPrefs.GetInt($"{SlotPrefix}used_bungsod", 0) == 1 &&
            PlayerPrefs.GetInt($"{SlotPrefix}used_legal_lambat", 0) == 1)
        {
            UnlockAchievement(USE_ALL_TRADITIONAL_METHODS);
        }
    }

    /// <summary>
    /// Tracks when an endangered fish is released (mercy catch achievement).
    /// </summary>
    /// <param name="fishData">The endangered fish that was released</param>
    public static void OnEndangeredReleased(FishData fishData)
    {
        if (IsUnlocked(MERCY_CATCH)) return;

        if (fishData != null && fishData.isEndangered)
        {
            UnlockAchievement(MERCY_CATCH);
        }
    }

    /// <summary>
    /// Tracks coins earned from selling and checks if 20,000 coins achievement is unlocked.
    /// </summary>
    /// <param name="coinsEarned">Amount of coins earned from selling</param>
    public static void OnCoinsEarnedFromSelling(int coinsEarned)
    {
        if (IsUnlocked(TYCOON_OF_TIDES)) return;

        int currentTotal = GetTotalCoinsEarned();
        currentTotal += coinsEarned;
        SetTotalCoinsEarned(currentTotal);

        if (currentTotal >= 20000)
        {
            UnlockAchievement(TYCOON_OF_TIDES);
        }
    }

    /// <summary>
    /// Tracks destructive fishing method usage (dynamite, cyanide, illegal lambat).
    /// </summary>
    /// <param name="method">The destructive fishing method used</param>
    public static void OnDestructiveMethodUsed(RigGearKind method)
    {
        if (IsUnlocked(USE_DESTRUCTIVE_METHODS)) return;

        if (method == RigGearKind.Dynamite)
        {
            PlayerPrefs.SetInt($"{SlotPrefix}used_dynamite", 1);
        }
        else if (method == RigGearKind.CyanideBottle)
        {
            PlayerPrefs.SetInt($"{SlotPrefix}used_cyanide", 1);
        }
        else if (method == RigGearKind.LambatIllegal)
        {
            PlayerPrefs.SetInt($"{SlotPrefix}used_illegal_lambat", 1);
        }

        // Check if all three destructive methods have been used
        if (PlayerPrefs.GetInt($"{SlotPrefix}used_dynamite", 0) == 1 &&
            PlayerPrefs.GetInt($"{SlotPrefix}used_cyanide", 0) == 1 &&
            PlayerPrefs.GetInt($"{SlotPrefix}used_illegal_lambat", 0) == 1)
        {
            UnlockAchievement(USE_DESTRUCTIVE_METHODS);
        }
    }

    // Helper methods for getting/setting tracking data
    private static int GetPollutionStreak() => PlayerPrefs.GetInt($"{SlotPrefix}pollution_streak", 0);
    private static int GetKarmaStreak() => PlayerPrefs.GetInt($"{SlotPrefix}karma_streak", 0);
    private static int GetTrashSoldCount() => PlayerPrefs.GetInt($"{SlotPrefix}trash_sold_count", 0);
    private static int GetOilSoldCount() => PlayerPrefs.GetInt($"{SlotPrefix}oil_sold_count", 0);
    private static int GetFishCaughtCount() => PlayerPrefs.GetInt($"{SlotPrefix}fish_caught_count", 0);
    private static int GetFishSoldCount() => PlayerPrefs.GetInt($"{SlotPrefix}fish_sold_count", 0);
    private static int GetTotalCoinsEarned() => PlayerPrefs.GetInt($"{SlotPrefix}total_coins_earned", 0);

    private static void SetPollutionStreak(int streak) => PlayerPrefs.SetInt($"{SlotPrefix}pollution_streak", streak);
    private static void SetKarmaStreak(int streak) => PlayerPrefs.SetInt($"{SlotPrefix}karma_streak", streak);
    private static void SetTrashSoldCount(int count) => PlayerPrefs.SetInt($"{SlotPrefix}trash_sold_count", count);
    private static void SetOilSoldCount(int count) => PlayerPrefs.SetInt($"{SlotPrefix}oil_sold_count", count);
    private static void SetFishCaughtCount(int count) => PlayerPrefs.SetInt($"{SlotPrefix}fish_caught_count", count);
    private static void SetFishSoldCount(int count) => PlayerPrefs.SetInt($"{SlotPrefix}fish_sold_count", count);
    private static void SetTotalCoinsEarned(int total) => PlayerPrefs.SetInt($"{SlotPrefix}total_coins_earned", total);

    private static bool IsFishSpeciesCaught(string fishId) => PlayerPrefs.GetInt($"{SlotPrefix}fish_caught_{fishId}", 0) == 1;

    /// <summary>
    /// Finds the FishDatabase asset in the project.
    /// </summary>
    /// <returns>FishDatabase asset or null if not found</returns>
    private static FishDatabase FindFishDatabase()
    {
        FishDatabase[] databases = Resources.FindObjectsOfTypeAll<FishDatabase>();
        return databases.Length > 0 ? databases[0] : null;
    }

    /// <summary>
    /// Resets all achievement data (for debugging/testing).
    /// </summary>
    public static void ResetAllAchievements()
    {
        string[] achievementIds = {
            POLLUTION_ZERO_3_DAYS, KARMA_ZERO_3_DAYS, SELL_50_TRASH, SELL_50_OIL,
            CATCH_50_FISH, CATCH_ALL_SPECIES, USE_ALL_TRADITIONAL_METHODS,
            MERCY_CATCH, TYCOON_OF_TIDES, USE_DESTRUCTIVE_METHODS
        };

        string prefix = SlotPrefix;
        Debug.Log($"[AchievementTracker] Resetting achievements for slot prefix: '{prefix}' (GameLoadRequest.SelectedSlot: {GameLoadRequest.SelectedSlot})");

        foreach (string id in achievementIds)
        {
            PlayerPrefs.DeleteKey($"{prefix}achievement_{id}");
        }

        // Reset tracking data with slot prefix
        PlayerPrefs.DeleteKey($"{prefix}pollution_streak");
        PlayerPrefs.DeleteKey($"{prefix}karma_streak");
        PlayerPrefs.DeleteKey($"{prefix}trash_sold_count");
        PlayerPrefs.DeleteKey($"{prefix}oil_sold_count");
        PlayerPrefs.DeleteKey($"{prefix}fish_caught_count");
        PlayerPrefs.DeleteKey($"{prefix}total_coins_earned");
        PlayerPrefs.DeleteKey($"{prefix}used_small_bubo");
        PlayerPrefs.DeleteKey($"{prefix}used_bungsod");
        PlayerPrefs.DeleteKey($"{prefix}used_legal_lambat");
        PlayerPrefs.DeleteKey($"{prefix}used_dynamite");
        PlayerPrefs.DeleteKey($"{prefix}used_cyanide");
        PlayerPrefs.DeleteKey($"{prefix}used_illegal_lambat");

        PlayerPrefs.Save();
        Debug.Log($"[AchievementTracker] All achievements reset for slot {GameLoadRequest.SelectedSlot}!");
    }

    /// <summary>
    /// Gets the current progress for an achievement (for UI display).
    /// </summary>
    /// <param name="achievementId">The achievement ID</param>
    /// <returns>Current progress value</returns>
    public static int GetAchievementProgress(string achievementId)
    {
        switch (achievementId)
        {
            case POLLUTION_ZERO_3_DAYS: return GetPollutionStreak();
            case KARMA_ZERO_3_DAYS: return GetKarmaStreak();
            case SELL_50_TRASH: return GetTrashSoldCount();
            case SELL_50_OIL: return GetOilSoldCount();
            case CATCH_50_FISH: return GetFishCaughtCount();
            case TYCOON_OF_TIDES: return GetTotalCoinsEarned();
            default: return 0;
        }
    }

    /// <summary>
    /// Gets the target value for an achievement (for UI display).
    /// </summary>
    /// <param name="achievementId">The achievement ID</param>
    /// <returns>Target value</returns>
    public static int GetAchievementTarget(string achievementId)
    {
        switch (achievementId)
        {
            case POLLUTION_ZERO_3_DAYS: return 3;
            case KARMA_ZERO_3_DAYS: return 3;
            case SELL_50_TRASH: return 50;
            case SELL_50_OIL: return 50;
            case CATCH_50_FISH: return 50;
            case TYCOON_OF_TIDES: return 20000;
            default: return 1;
        }
    }
}
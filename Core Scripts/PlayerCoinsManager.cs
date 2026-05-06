using System;
using TMPro;
using UnityEngine;

public class PlayerCoinsManager : MonoBehaviour
{
    public static PlayerCoinsManager Instance { get; private set; }

    [Header("Save / Init")]
    [Min(0)] public int defaultStartingCoins = 0;
    public string playerPrefsKey = "PlayerCoins_v1";
    public bool persistBetweenScenes = true;
    public bool autoSave = true;
    public bool useSlotSpecificSaving = true; // NEW: Enable slot-specific saving

    [Header("UI (optional)")]
    public TMP_Text coinsTextDisplay;   // drag a TMP label here
    public string uiPrefix = "";        // e.g., "₱ " or "Coins: "

    public event Action<int> OnCoinsChanged;

    public int Coins { get; private set; }

    // Slot-specific key generation
    private string GetSlotSpecificKey()
    {
        if (!useSlotSpecificSaving) return playerPrefsKey;
        
        int slot = 1;
        try { slot = Mathf.Clamp(GameLoadRequest.SelectedSlot, 1, 3); }
        catch { slot = 1; }
        
        return $"S{slot}_PlayerCoins";
    }

    // Migration helper for backward compatibility
    private void MigrateGlobalCoinsToSlot()
    {
        if (!useSlotSpecificSaving) return;
        
        // Check if we have global coins but no slot-specific coins
        if (PlayerPrefs.HasKey(playerPrefsKey) && !PlayerPrefs.HasKey(GetSlotSpecificKey()))
        {
            int globalCoins = PlayerPrefs.GetInt(playerPrefsKey, 0);
            string slotKey = GetSlotSpecificKey();
            PlayerPrefs.SetInt(slotKey, globalCoins);
            PlayerPrefs.Save();
            Debug.Log($"[PlayerCoinsManager] Migrated {globalCoins} coins from global to slot-specific storage");
        }
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        if (persistBetweenScenes) DontDestroyOnLoad(gameObject);

        Load();
        RefreshUI();
    }

    // ----- Public API -----

    public void SetCoins(int amount)
    {
        amount = Mathf.Max(0, amount);
        if (Coins == amount) { RefreshUI(); return; }

        Coins = amount;
        // When slot-specific saving is enabled, SaveManager handles persistence
        // Only auto-save if using legacy global saving
        if (autoSave && !useSlotSpecificSaving) Save();
        OnCoinsChanged?.Invoke(Coins);
        RefreshUI();
    }

    public void AddCoins(int amount)
    {
        if (amount == 0) return;

        long sum = (long)Coins + amount;                // avoid overflow
        int newAmount = (int)Mathf.Clamp(sum, 0, int.MaxValue);
        SetCoins(newAmount);
    }

    public bool TrySpend(int amount)
    {
        if (amount <= 0) return true;                   // nothing to spend
        if (Coins < amount) return false;               // not enough
        SetCoins(Coins - amount);
        return true;
    }

    public bool CanAfford(int amount) => Coins >= amount;

    // --- Handy hooks for UI Buttons (no code needed) ---
    public void AddCoins_Button(int amount) => AddCoins(amount);
    public void SpendCoins_Button(int amount) => TrySpend(amount);

    // ----- Internal -----

    public void RefreshUI()
    {
        if (!coinsTextDisplay) return;
        coinsTextDisplay.text = string.IsNullOrEmpty(uiPrefix)
            ? Coins.ToString()
            : $"{uiPrefix}{Coins}";
    }

    public void Save()
    {
        string key = GetSlotSpecificKey();
        PlayerPrefs.SetInt(key, Coins);
        PlayerPrefs.Save();
    }

    public void Load()
    {
        // Migrate global coins to slot-specific if needed
        MigrateGlobalCoinsToSlot();
        
        string key = GetSlotSpecificKey();
        Coins = PlayerPrefs.GetInt(key, defaultStartingCoins);
    }

    void OnApplicationQuit() { 
        // When slot-specific saving is enabled, SaveManager handles persistence
        // Only auto-save if using legacy global saving
        if (autoSave && !useSlotSpecificSaving) Save(); 
    }
    void OnDestroy() { if (Instance == this) Instance = null; }
}

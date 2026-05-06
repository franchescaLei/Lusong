using UnityEngine;

public static class FishdexTracker
{
    static string SlotPrefix 
    { 
        get 
        {
            int slot = GameLoadRequest.SelectedSlot;
            if (slot <= 0)
            {
                Debug.LogWarning($"[FishdexTracker] GameLoadRequest.SelectedSlot is {slot}, returning empty prefix to prevent slot contamination");
                return ""; // Return empty prefix to prevent slot contamination
            }
            return $"S{Mathf.Clamp(slot, 1, 3)}_";
        }
    }
    static string Key(FishData f) => f ? (SlotPrefix + "FishDex_" + f.fishName) : null;

    public static void MarkCaught(FishData fish)
    {
        var k = Key(fish); if (string.IsNullOrEmpty(k)) return;
        PlayerPrefs.SetInt(k, 1);
        PlayerPrefs.Save();
    }

    public static bool HasCaught(FishData fish)
    {
        var k = Key(fish); 
        if (string.IsNullOrEmpty(k)) 
        {
            Debug.Log($"[FishdexTracker] HasCaught({fish?.fishName}) - no valid key, returning false (GameLoadRequest.SelectedSlot: {GameLoadRequest.SelectedSlot})");
            return false;
        }
        bool result = PlayerPrefs.GetInt(k, 0) == 1;
        Debug.Log($"[FishdexTracker] HasCaught({fish?.fishName}) using key '{k}' -> {result} (GameLoadRequest.SelectedSlot: {GameLoadRequest.SelectedSlot})");
        return result;
    }
}

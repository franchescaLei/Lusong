using UnityEngine;

public static class GameLoadRequest
{
    // null = nothing decided yet
    // false = player chose New Game
    // true = player chose Continue
    public static bool? LoadSaveOnStart = null;

    // NEW: which save slot (1..3). Default to 1.
    private static int _selectedSlot = 1;
    public static int SelectedSlot 
    { 
        get { return _selectedSlot; }
        set 
        { 
            int oldValue = _selectedSlot;
            _selectedSlot = value;
            Debug.Log($"[GameLoadRequest] SelectedSlot changed from {oldValue} to {_selectedSlot} (called from {System.Environment.StackTrace.Split('\n')[1].Trim()})");
        }
    }
    
    /// <summary>
    /// Set the selected slot with debug logging to track when it changes
    /// </summary>
    public static void SetSelectedSlot(int slot)
    {
        SelectedSlot = slot; // This will trigger the property setter with debug logging
    }

    // NEW: Target scene for loading transitions
    public static string TargetScene = "";
    public static bool IsLoading = false;

    /// <summary>
    /// Request to load a specific scene with a specific slot
    /// </summary>
    public static void RequestLoad(int slot, string sceneName = "MainScene")
    {
        SelectedSlot = slot;
        TargetScene = sceneName;
        IsLoading = true;

        Debug.Log($"[GameLoadRequest] Requesting load: Slot {slot}, Scene {sceneName}");
    }

    /// <summary>
    /// Request to load the loading scene first, then the target scene
    /// </summary>
    public static void RequestLoadWithLoading(int slot, string targetScene = "MainScene", string loadingScene = "LoadingScreen")
    {
        SelectedSlot = slot;
        TargetScene = targetScene;
        IsLoading = true;

        Debug.Log($"[GameLoadRequest] Requesting load with loading scene: Slot {slot}, Target {targetScene}, Loading {loadingScene}");

        // Load the loading scene first
        UnityEngine.SceneManagement.SceneManager.LoadScene(loadingScene);
    }

    /// <summary>
    /// Clear the load request (call after successful load)
    /// </summary>
    public static void ClearRequest()
    {
        TargetScene = "";
        IsLoading = false;

        Debug.Log("[GameLoadRequest] Load request cleared");
    }
}

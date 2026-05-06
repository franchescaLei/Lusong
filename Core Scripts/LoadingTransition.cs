using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Utility class for smooth scene transitions with loading screens
/// </summary>
public static class LoadingTransition
{
    /// <summary>
    /// Load a scene with a loading screen transition
    /// </summary>
    public static void LoadSceneWithLoading(string targetScene, string loadingScene = "LoadingScene")
    {
        Debug.Log($"[LoadingTransition] Loading {targetScene} via {loadingScene}");
        
        // Set the target scene for the loading scene to load
        GameLoadRequest.TargetScene = targetScene;
        
        // Load the loading scene
        SceneManager.LoadScene(loadingScene);
    }
    
    /// <summary>
    /// Load a scene with a loading screen transition and specific slot
    /// </summary>
    public static void LoadSceneWithLoading(int slot, string targetScene, string loadingScene = "LoadingScene")
    {
        Debug.Log($"[LoadingTransition] LoadSceneWithLoading called with slot: {slot}, targetScene: {targetScene}, loadingScene: {loadingScene}");
        
        // Set the slot and target scene (preserve existing LoadSaveOnStart if already set)
        GameLoadRequest.SelectedSlot = slot;
        GameLoadRequest.TargetScene = targetScene;
        Debug.Log($"[LoadingTransition] Set GameLoadRequest.SelectedSlot to {GameLoadRequest.SelectedSlot} and TargetScene to {GameLoadRequest.TargetScene}");
        Debug.Log($"[LoadingTransition] GameLoadRequest values after setting - SelectedSlot: {GameLoadRequest.SelectedSlot}, LoadSaveOnStart: {GameLoadRequest.LoadSaveOnStart}, TargetScene: {GameLoadRequest.TargetScene}");
        
        // Load the loading scene
        Debug.Log($"[LoadingTransition] Loading scene: {loadingScene}");
        SceneManager.LoadScene(loadingScene);
    }
    
    /// <summary>
    /// Load MainScene with loading screen (most common use case)
    /// </summary>
    public static void LoadMainSceneWithLoading(int slot = 1, string loadingScene = "LoadingScene")
    {
        LoadSceneWithLoading(slot, "MainScene", loadingScene);
    }
    
    /// <summary>
    /// Load MainMenu with loading screen
    /// </summary>
    public static void LoadMainMenuWithLoading(string loadingScene = "LoadingScene")
    {
        LoadSceneWithLoading("MainMenu", loadingScene);
    }
}

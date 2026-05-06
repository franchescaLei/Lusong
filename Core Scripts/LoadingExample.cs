using UnityEngine;

/// <summary>
/// Example script showing how to use the loading system
/// </summary>
public class LoadingExample : MonoBehaviour
{
    [Header("Example Usage")]
    public int exampleSlot = 1;
    public string exampleScene = "MainScene";
    
    /// <summary>
    /// Example: Load MainScene with loading screen
    /// </summary>
    [ContextMenu("Load MainScene with Loading")]
    public void LoadMainSceneWithLoading()
    {
        LoadingTransition.LoadMainSceneWithLoading(exampleSlot);
    }
    
    /// <summary>
    /// Example: Load MainMenu with loading screen
    /// </summary>
    [ContextMenu("Load MainMenu with Loading")]
    public void LoadMainMenuWithLoading()
    {
        LoadingTransition.LoadMainMenuWithLoading();
    }
    
    /// <summary>
    /// Example: Load custom scene with loading screen
    /// </summary>
    [ContextMenu("Load Custom Scene with Loading")]
    public void LoadCustomSceneWithLoading()
    {
        LoadingTransition.LoadSceneWithLoading(exampleSlot, exampleScene);
    }
    
    /// <summary>
    /// Example: Direct scene load (no loading screen)
    /// </summary>
    [ContextMenu("Load Scene Directly")]
    public void LoadSceneDirectly()
    {
        UnityEngine.SceneManagement.SceneManager.LoadScene(exampleScene);
    }
}

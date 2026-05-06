using UnityEngine;
using UnityEngine.SceneManagement;
using SaveSystem;

public class MainMenuButtons : MonoBehaviour
{
    [Header("Scene Names")]
    public string introCutsceneScene = "IntroCutscene"; // set in Inspector
    public string gameScene = "Game";                   // set in Inspector

    public void OnNewGameClicked()
    {
        Debug.Log("[MainMenuButtons] OnNewGameClicked called - New Game button is working!");
        
        // 1. Clear save files (optional - you might want to keep saves)
        if (SaveManager.Instance != null)
        {
            // Clear all save slots for a fresh start (1-based indexing)
            for (int i = 1; i <= 3; i++)
            {
                SaveManager.Instance.DeleteSave(i);
            }
        }

        // 2. Mark this as a NEW GAME
        GameLoadRequest.LoadSaveOnStart = false;

        // 3. Stop and destroy main menu music before changing scenes
        if (MainMenuAudioManager.Instance != null)
        {
            MainMenuAudioManager.Instance.StopAndDestroy();
            Debug.Log("[MainMenuButtons] Stopped and destroyed main menu audio manager for new game");
        }

        // 4. Use loading scene to transition to intro cutscene
        if (!string.IsNullOrEmpty(introCutsceneScene))
        {
            // New game flow: MainMenu → LoadingScreen → IntroCutscene → MainScene
            // Use slot 1 as default for new game (1-based indexing)
            GameLoadRequest.RequestLoadWithLoading(1, introCutsceneScene);
        }
        else
        {
            // Direct to game: MainMenu → LoadingScreen → MainScene
            // Use slot 1 as default for new game (1-based indexing)
            GameLoadRequest.RequestLoadWithLoading(1, gameScene);
        }
    }

    /// <summary>
    /// Debug method to test if New Game button is connected
    /// </summary>
    [ContextMenu("Test New Game Button")]
    public void TestNewGameButton()
    {
        Debug.Log("[MainMenuButtons] Testing New Game button functionality...");
        OnNewGameClicked();
    }
}

using UnityEngine;
using UnityEngine.SceneManagement;

public class NewGameStarter : MonoBehaviour
{
    [Header("Scene Names")]
    public string introSceneName = "IntroScene";   // <- set in Inspector

    [ContextMenu("Start New Game")]
    public void StartNewGame()
    {
        // mark that we need the first-run onboarding when MainScene loads
        PlayerPrefs.SetInt("FirstRun_OnboardingPending", 1);

        // (optional but recommended) clear mayor first-meet so intro shows once
        PlayerPrefs.DeleteKey("Met_Mayor");

        // you can also clear other �first-meet� keys here if needed

        PlayerPrefs.Save();

        // Use loading scene to transition to intro
        // Use slot 1 as default for new game (1-based indexing)
        GameLoadRequest.RequestLoadWithLoading(1, introSceneName);
    }
}

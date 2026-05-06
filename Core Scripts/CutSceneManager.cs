using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

public class CutsceneManager : MonoBehaviour
{
    public VideoPlayer videoPlayer;
    public string nextSceneName = "Game"; // your gameplay scene name

    void Start()
    {
        if (videoPlayer != null)
        {
            videoPlayer.loopPointReached += OnVideoFinished; // callback when video ends
        }
    }

    void OnVideoFinished(VideoPlayer vp)
    {
        // CRITICAL: Preserve the current slot instead of hardcoding slot 0
        int currentSlot = GameLoadRequest.SelectedSlot;
        Debug.Log($"[CutSceneManager] Preserving current slot {currentSlot} when transitioning to {nextSceneName}");
        
        // Use loading scene to transition to next scene
        GameLoadRequest.RequestLoadWithLoading(currentSlot, nextSceneName);
    }
}

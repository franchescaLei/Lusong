using UnityEngine;
using UnityEngine.Video;
using UnityEngine.UI;
using System.Collections;

public class BakunawaCinematicController : MonoBehaviour
{
    [Header("UI")]
    public GameObject panelRoot;
    public RawImage renderImage;

    [Header("Video")]
    public VideoPlayer videoPlayer;
    public VideoClip clip70;
    public VideoClip clip90;
    public VideoClip clip100;

    [Header("Options")]
    public float unpauseDelay = 0.1f;
    public bool forceNoLoop = true;
    public bool blockInput = true;

    public bool IsPlaying { get; private set; }

    // 🔔 new: raised when a cinematic fully closes (game resumes)
    public event System.Action<int> onCinematicFinished;

    float _savedTimeScale = 1f;
    int _playingThreshold = -1;

    void Awake()
    {
        if (panelRoot) panelRoot.SetActive(false);
        if (videoPlayer)
        {
            videoPlayer.playOnAwake = false;
            videoPlayer.loopPointReached += OnClipFinished;
        }
    }

    void OnDestroy()
    {
        if (videoPlayer)
            videoPlayer.loopPointReached -= OnClipFinished;
    }

    public bool PlayForThreshold(int threshold)
    {
        if (IsPlaying) return false;

        VideoClip clip = null;
        switch (threshold)
        {
            case 70: clip = clip70; break;
            case 90: clip = clip90; break;
            case 100: clip = clip100; break;
            default: return false;
        }
        if (!clip || !videoPlayer) return false;

        _playingThreshold = threshold;
        StartCoroutine(PlayRoutine(clip));
        return true;
    }

    IEnumerator PlayRoutine(VideoClip clip)
    {
        IsPlaying = true;

        _savedTimeScale = Time.timeScale;
        Time.timeScale = 0f;

        if (panelRoot) panelRoot.SetActive(true);
        if (forceNoLoop) videoPlayer.isLooping = false;

        videoPlayer.clip = clip;
        videoPlayer.time = 0;
        
        // Set up video stretching to fill screen
        if (renderImage != null)
        {
            var fitter = renderImage.GetComponent<AspectRatioFitter>();
            if (fitter == null)
                fitter = renderImage.gameObject.AddComponent<AspectRatioFitter>();
                
            float aspect = (clip.height > 0) ? (clip.width / (float)clip.height) : (16f / 9f);
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; // Stretch to fill screen
            fitter.aspectRatio = aspect;
        }
        
        videoPlayer.Play();

        while (!videoPlayer.isPlaying) yield return null;
        // Wait for loopPointReached -> OnClipFinished
    }

    void OnClipFinished(VideoPlayer vp)
    {
        StartCoroutine(CloseAfterDelay());
    }

    IEnumerator CloseAfterDelay()
    {
        yield return null;
        if (unpauseDelay > 0f) yield return new WaitForSecondsRealtime(unpauseDelay);

        if (videoPlayer && videoPlayer.isPlaying) videoPlayer.Stop();
        if (panelRoot) panelRoot.SetActive(false);

        Time.timeScale = _savedTimeScale;
        IsPlaying = false;

        // 🔔 notify
        var t = _playingThreshold;
        _playingThreshold = -1;
        onCinematicFinished?.Invoke(t);
    }
}

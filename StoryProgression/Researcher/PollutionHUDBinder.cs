using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class PollutionHUDBinder : MonoBehaviour
{
    [Header("Unlock Gate (same key as listener)")]
    public string prefsKeyUnlocked = "PollutionMeterUnlocked";
    public GameObject root; // meter panel (can be this GO)

    [Header("Source")]
    public PollutionSourceBase source; // drag GameManagerPollutionSource

    [Header("Bindings (optional)")]
    public Image fillImage;       // uses fillAmount [0..1]
    public Slider slider;         // uses value [0..1]
    public TMP_Text percentLabel; // "67%"

    [Header("Refresh")]
    public bool poll = true;
    public float pollInterval = 0.25f;

    void OnEnable()
    {
        RefreshNow();
        if (poll) InvokeRepeating(nameof(RefreshNow), pollInterval, pollInterval);
    }
    void OnDisable()
    {
        if (poll) CancelInvoke(nameof(RefreshNow));
    }

    public void RefreshNow()
    {
        bool unlocked = QuestProgressTracker.GetBool(prefsKeyUnlocked, false);
        if (root) root.SetActive(unlocked);
        if (!unlocked) return;

        var pollutionSource = GetPollutionSource();
        float v01 = pollutionSource ? Mathf.Clamp01(pollutionSource.Get01()) : 0f;

        if (fillImage) fillImage.fillAmount = v01;
        if (slider) slider.value = v01;
        if (percentLabel) percentLabel.text = pollutionSource != null
            ? pollutionSource.GetLabel()
            : $"{Mathf.RoundToInt(v01 * 100f)}%";
    }

    PollutionSourceBase GetPollutionSource()
    {
        // Use manually assigned source if available
        if (source) return source;
        
        // Auto-find GameManagerPollutionSource if reference is lost
#if UNITY_2023_1_OR_NEWER
        return FindFirstObjectByType<GameManagerPollutionSource>(FindObjectsInactive.Include);
#else
        return FindObjectOfType<GameManagerPollutionSource>(true);
#endif
    }
}

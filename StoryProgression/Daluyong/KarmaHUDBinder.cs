using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class KarmaHUDBinder : MonoBehaviour
{
    [Header("Unlock Gate (same key as listener)")]
    public string prefsKeyUnlocked = "KarmaMeterUnlocked";
    public GameObject root; // meter panel (can be this GO)

    [Header("Source")]
    public KarmaSourceBase source; // drag GameManagerKarmaSource

    [Header("Bindings (optional)")]
    public Image fillImage;       // uses fillAmount [0..1]
    public Slider slider;         // uses value [0..1]
    public TMP_Text labelText;    // "Good", "Bad", etc.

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

        var karmaSource = GetKarmaSource();
        float v01 = karmaSource ? Mathf.Clamp01(karmaSource.Get01()) : 0.5f;

        if (fillImage) fillImage.fillAmount = v01;
        if (slider) slider.value = v01;
        if (labelText) labelText.text = karmaSource != null
            ? karmaSource.GetLabel()
            : "0";
    }

    KarmaSourceBase GetKarmaSource()
    {
        // Use manually assigned source if available
        if (source) return source;
        
        // Auto-find GameManagerKarmaSource if reference is lost
#if UNITY_2023_1_OR_NEWER
        return FindFirstObjectByType<GameManagerKarmaSource>(FindObjectsInactive.Include);
#else
        return FindObjectOfType<GameManagerKarmaSource>(true);
#endif
    }
}

using UnityEngine;
using TMPro;

[DisallowMultipleComponent]
public class GameTimeMirror : MonoBehaviour
{
    [Header("Targets (optional)")]
    public TMP_Text dayLabel;    // e.g., "Sunday, Day 1"
    public TMP_Text clockLabel;  // e.g., "14:30"

    [Header("Refresh")]
    [Tooltip("How often to pull the time from GameManager (seconds).")]
    [Range(0.05f, 2f)] public float refreshInterval = 0.25f;

    GameManager GM => GameManager.Instance;

    void OnEnable()
    {
        Refresh();
        if (refreshInterval > 0f)
            InvokeRepeating(nameof(Refresh), refreshInterval, refreshInterval);
    }

    void OnDisable()
    {
        CancelInvoke(nameof(Refresh));
    }

    public void Refresh()
    {
        if (GM == null)
        {
            // If GM not ready yet, try again next tick
            return;
        }
        GM.WriteDayClockTo(dayLabel, clockLabel);
    }
}

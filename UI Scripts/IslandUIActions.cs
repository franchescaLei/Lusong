using UnityEngine;
using TMPro;

public class IslandUIActions : MonoBehaviour
{
    [Header("Optional Time/Day UI")]
    public TMP_Text dayText;
    public TMP_Text clockText;

    public void ExitDock()
    {
        if (GameManager.Instance) GameManager.Instance.ExitDockView();
    }

    public void OpenPanel(GameObject panel) { if (panel) panel.SetActive(true); }
    public void ClosePanel(GameObject panel) { if (panel) panel.SetActive(false); }
    public void ExitFishing()
    {
        if (GameManager.Instance) GameManager.Instance.ExitFishingView();
    }

    public void ExitTrashCollection()
    {
        if (GameManager.Instance) GameManager.Instance.ExitTrashView();
    }

    public void ExitOilCollection()
    {
        if (GameManager.Instance) GameManager.Instance.ExitOilView();
    }

    void Update()
    {
        if (GameManager.Instance)
        {
            // Always pull the current game day/clock from GameManager
            if (dayText) dayText.text = BuildDayLabel();
            if (clockText) clockText.text = BuildClockLabel();
        }
    }

    private string BuildDayLabel()
    {
        var gm = GameManager.Instance;
        int dayIndex = (gm.currentDay - 1) % 7;
        string[] daysOfWeek =
            { "Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday" };
        return $"{daysOfWeek[dayIndex]}, Day {gm.currentDay}";
    }

    private string BuildClockLabel()
    {
        var gm = GameManager.Instance;
        float totalMinutes = gm.timeOfDay * 24f * 60f;
        int hours = Mathf.FloorToInt(totalMinutes / 60f) % 24;
        int minutes = Mathf.FloorToInt(totalMinutes % 60f);
        minutes = (minutes / 10) * 10; // round to 10s
        if (minutes >= 60) minutes = 50;
        return $"{hours:00}:{minutes:00}";
    }
}

using UnityEngine;

public class GameManagerPollutionSource : PollutionSourceBase
{
    [Header("Target (drag your GameManager component)")]
    public GameManager target;

    public override float Get01()
    {
        var gm = GetGameManager();
        if (!gm) return 0f;
        // GameManager.pollutionLevel is 0..100
        return Mathf.Clamp01(gm.pollutionLevel / 100f);
    }

    public override string GetLabel()
    {
        var gm = GetGameManager();
        if (!gm) return "0%";
        int pct = Mathf.RoundToInt(Mathf.Clamp01(gm.pollutionLevel / 100f) * 100f);
        return $"{pct}%";
    }

    GameManager GetGameManager()
    {
        // Use manually assigned target if available
        if (target) return target;
        
        // Auto-find GameManager if reference is lost
        return GameManager.Instance;
    }
}

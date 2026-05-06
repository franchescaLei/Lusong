using UnityEngine;

public class GameManagerKarmaSource : KarmaSourceBase
{
    [Header("Target (drag your GameManager component)")]
    public GameManager target;

    public override float Get01()
    {
        var gm = GetGameManager();
        if (!gm) return 0.5f; // neutral karma
        // GameManager.karmaLevel is -100..100, normalize to 0..1
        return Mathf.Clamp01((gm.karmaLevel + 100f) / 200f);
    }

    public override string GetLabel()
    {
        var gm = GetGameManager();
        if (!gm) return "0";
        
        float karma = gm.karmaLevel;
        int value = Mathf.RoundToInt(karma);
        return $"{value}";
    }

    GameManager GetGameManager()
    {
        // Use manually assigned target if available
        if (target) return target;
        
        // Auto-find GameManager if reference is lost
        return GameManager.Instance;
    }
}

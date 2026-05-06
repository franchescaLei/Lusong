using UnityEngine;

public abstract class KarmaSourceBase : MonoBehaviour
{
    public abstract float Get01();          // 0..1 (karma normalized to 0-1 range)
    public virtual string GetLabel() => ""; // e.g., "Good" or "Bad" or percentage
}

using UnityEngine;
public abstract class PollutionSourceBase : MonoBehaviour
{
    public abstract float Get01();          // 0..1
    public virtual string GetLabel() => ""; // e.g., "67%"
}

using UnityEngine;
using UnityEngine.UI;

public class BoatDamageToggleDisplay : MonoBehaviour
{
    [Header("Damage X overlays (left → right)")]
    public Image[] xOverlays;   // drag the X images here (Box1/X, Box2/X, Box3/X ...)
    public bool fillFromLeft = true;

    GameManager GM => GameManager.Instance;

    void OnEnable()
    {
        if (GM) GM.onLivesChanged += OnLivesChanged;
        Refresh();
    }
    void OnDisable()
    {
        if (GM) GM.onLivesChanged -= OnLivesChanged;
    }

    void OnLivesChanged(int cur, int max) => Refresh();

    public void Refresh()
    {
        if (!GM || xOverlays == null || xOverlays.Length == 0) return;

        int max = GM.maxLives;
        int damage = Mathf.Clamp(max - GM.currentLives, 0, max);
        int n = Mathf.Min(max, xOverlays.Length);

        // turn all OFF
        for (int i = 0; i < xOverlays.Length; i++)
            if (xOverlays[i]) xOverlays[i].enabled = false;

        // enable first `damage` Xs
        for (int i = 0; i < damage && i < n; i++)
        {
            int idx = fillFromLeft ? i : (n - 1 - i);
            if (xOverlays[idx]) xOverlays[idx].enabled = true;
        }
    }
}

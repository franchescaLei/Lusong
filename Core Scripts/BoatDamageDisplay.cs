using UnityEngine;
using UnityEngine.UI;

public class BoatDamageDisplay : MonoBehaviour
{
    [Header("Sprites")]
    public Sprite emptyBoxSprite;   // red square outline
    public Sprite xBoxSprite;       // red square with X

    [Header("Boxes (left→right)")]
    public Image[] boxes;           // drag your Image children here
    public bool xFromLeft = true;   // Xs fill from the left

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
        if (!GM || boxes == null || boxes.Length == 0) return;
        int max = GM.maxLives;
        int damage = Mathf.Clamp(max - GM.currentLives, 0, max);

        int n = Mathf.Min(max, boxes.Length);
        for (int i = 0; i < n; i++)
        {
            int idx = xFromLeft ? i : (n - 1 - i);
            var img = boxes[idx];
            if (!img) continue;
            img.enabled = true;
            img.sprite = (i < damage) ? xBoxSprite : emptyBoxSprite;
        }
        // hide extras if you placed more than maxLives
        for (int i = n; i < boxes.Length; i++)
            if (boxes[i]) boxes[i].enabled = false;
    }
}

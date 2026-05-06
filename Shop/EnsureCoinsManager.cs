using TMPro;
using UnityEngine;

public class EnsureCoinsManager : MonoBehaviour
{
    public int initialCoins = 100;
    public bool dontDestroy = true;
    public TMP_Text shopCoinsLabel;   // optional, if you want the shop to drive its own label

    void Awake()
    {
        if (PlayerCoinsManager.Instance != null)
        {
            // If global exists but has no label and you provided one, set it.
            if (shopCoinsLabel && PlayerCoinsManager.Instance.coinsTextDisplay == null)
            {
                PlayerCoinsManager.Instance.coinsTextDisplay = shopCoinsLabel;
                PlayerCoinsManager.Instance.RefreshUI();
            }
            return;
        }

        var go = new GameObject("PlayerCoinsManager");
        var pcm = go.AddComponent<PlayerCoinsManager>();
        pcm.defaultStartingCoins = initialCoins;
        pcm.persistBetweenScenes = dontDestroy;
        pcm.coinsTextDisplay = shopCoinsLabel; // ok if null
        if (dontDestroy) DontDestroyOnLoad(go);

        // initialize display
        pcm.Load();
        pcm.RefreshUI();
    }
}

using TMPro;
using UnityEngine;

public class CoinsHUDBinder : MonoBehaviour
{
    public TMP_Text label; // or UnityEngine.UI.Text

    void OnEnable() { Refresh(); }

    public void Refresh()
    {
        if (!label) return;
        var pcm = PlayerCoinsManager.Instance;
        int coins = 0;
        if (pcm != null)
        {
            var t = pcm.GetType();
            var p1 = t.GetProperty("Coins"); if (p1 != null) coins = (int)p1.GetValue(pcm);
            else { var m = t.GetMethod("GetCoins"); if (m != null) coins = (int)m.Invoke(pcm, null); }
        }
        label.text = coins.ToString();
    }

    // Hook this to ShopSeller.onCoinsTotal
    public void SetCoins(int amount)
    {
        if (!label) return;
        label.text = amount.ToString();
    }
}

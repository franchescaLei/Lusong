using System.Collections;
using UnityEngine;

[DefaultExecutionOrder(10000)]
public class CoinsStartup : MonoBehaviour
{
    [Header("Start-up Coins")]
    [Tooltip("Coins to start the run with. Change this before Play.")]
    public int startingCoins = 100;

    [Header("Behavior")]
    [Tooltip("If ON, we ignore any saved coins and force the starting amount every Play.")]
    public bool overrideSavedEveryPlay = true;

    [Tooltip("Also clear the PlayerPrefs key if PlayerCoinsManager exposes one (optional).")]
    public bool clearSavedKey = false;

    IEnumerator Start()
    {
        // Wait one frame so PlayerCoinsManager finishes its Awake/Start/load.
        yield return null;

        var pcm = PlayerCoinsManager.Instance
                  ?? FindFirstObjectByType<PlayerCoinsManager>(FindObjectsInactive.Include);
        if (pcm == null) { Debug.LogWarning("[CoinsStartup] No PlayerCoinsManager found."); yield break; }

        if (!overrideSavedEveryPlay) yield break;

        // (Optional) clear saved key if the manager exposes it.
        if (clearSavedKey)
        {
            try
            {
                var keyField = typeof(PlayerCoinsManager).GetField("playerPrefsKey",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
                if (keyField != null)
                {
                    string key = keyField.GetValue(pcm) as string;
                    if (!string.IsNullOrEmpty(key) && PlayerPrefs.HasKey(key)) PlayerPrefs.DeleteKey(key);
                }
            }
            catch { /* ignore */ }
        }

        // Prefer SetCoins(int). Fallback: AddCoins(delta). Finally: set field then refresh.
        try
        {
            var mSet = typeof(PlayerCoinsManager).GetMethod("SetCoins",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic,
                null, new System.Type[] { typeof(int) }, null);

            if (mSet != null)
            {
                mSet.Invoke(pcm, new object[] { startingCoins });
            }
            else
            {
                var pCoins = typeof(PlayerCoinsManager).GetProperty("Coins",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);

                int current = pCoins != null ? (int)pCoins.GetValue(pcm) : 0;

                var mAdd = typeof(PlayerCoinsManager).GetMethod("AddCoins",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic,
                    null, new System.Type[] { typeof(int) }, null);

                if (mAdd != null) mAdd.Invoke(pcm, new object[] { startingCoins - current });
                else
                {
                    var fCoins = typeof(PlayerCoinsManager).GetField("coins",
                        System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
                    if (fCoins != null) fCoins.SetValue(pcm, startingCoins);
                }
            }

            var mSave = typeof(PlayerCoinsManager).GetMethod("Save",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
            var mRefresh = typeof(PlayerCoinsManager).GetMethod("RefreshUI",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
            if (mSave != null) mSave.Invoke(pcm, null);
            if (mRefresh != null) mRefresh.Invoke(pcm, null);

        }
        catch (System.SystemException ex)
        {
            Debug.LogWarning("[CoinsStartup] Failed to set coins: " + ex.Message);
        }
    }
}

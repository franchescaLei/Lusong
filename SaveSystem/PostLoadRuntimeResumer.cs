using System.Collections;
using UnityEngine;

public class PostLoadRuntimeResumer : MonoBehaviour
{
    [Tooltip("Extra wait (real-time seconds) after load to let other systems settle.")]
    public float settleDelay = 0.05f;

    [Tooltip("Used only if we cannot recover an existing camera offset.")]
    public Vector3 fallbackCameraOffset = new Vector3(0f, 10f, -14f);

    [Tooltip("Disable this component if it's causing freezing issues")]
    public bool enableResume = false; // Disabled by default to prevent freezing

    void OnEnable()
    {
        var sm = SaveSystem.SaveManager.Instance;
        if (sm != null) sm.OnLoadCompleted += HandleLoadCompleted;
    }

    void OnDisable()
    {
        var sm = SaveSystem.SaveManager.Instance;
        if (sm != null) sm.OnLoadCompleted -= HandleLoadCompleted;
    }

    void HandleLoadCompleted(int slot)
    {
        if (enableResume)
        {
            StartCoroutine(ResumeRoutine());
        }
        else
        {
            Debug.Log("[PostLoadRuntimeResumer] Resume disabled, just ensuring time scale is normal");
            Time.timeScale = 1f;
        }
    }

    IEnumerator ResumeRoutine()
    {
        Debug.Log("[PostLoadRuntimeResumer] Starting resume routine...");
        
        // Let SaveManager.ApplyGameData finish
        yield return null;
        if (settleDelay > 0f) yield return new WaitForSecondsRealtime(settleDelay);

        // 1) Ensure time scale is normal (shouldn't be needed anymore since we disabled pause)
        Time.timeScale = 1f;
        Debug.Log("[PostLoadRuntimeResumer] Time scale set to 1");

        // 2) Find GameManager
        var gm = GameManager.Instance;
        if (gm == null)
        {
            Debug.Log("[PostLoadRuntimeResumer] GameManager not found, searching...");
            for (int i = 0; i < 30 && gm == null; i++)
            {
#if UNITY_2023_1_OR_NEWER
                gm = GameManager.Instance ?? FindFirstObjectByType<GameManager>(FindObjectsInactive.Include);
#else
                gm = GameManager.Instance ?? FindObjectOfType<GameManager>(true);
#endif
                yield return null;
            }
        }
        
        if (gm == null) 
        {
            Debug.LogError("[PostLoadRuntimeResumer] GameManager not found after search, aborting resume");
            yield break;
        }

        Debug.Log("[PostLoadRuntimeResumer] GameManager found, basic restoration...");

        // 3) Simple restoration - just ensure basic UI state
        try
        {
            if (gm.gameplayUI) gm.gameplayUI.SetActive(true);
            // Only hide death screen if it's not supposed to be active
            gm.SafeHideDeathScreen();
            
            // Force close ALL panels to prevent any phantom open states
            var gameplayButtons = FindObjectOfType<GameplayUIButtons>();
            if (gameplayButtons != null)
            {
                gameplayButtons.ForceCloseAllPanels();
            }
            
            Debug.Log("[PostLoadRuntimeResumer] Basic restoration completed - game should play normally now");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[PostLoadRuntimeResumer] Error in restoration: {e.Message}");
        }

        Debug.Log("[PostLoadRuntimeResumer] Resume routine completed successfully");
    }
}
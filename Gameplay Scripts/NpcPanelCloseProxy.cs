using UnityEngine;

public class NpcPanelCloseProxy : MonoBehaviour
{
    [HideInInspector] public IslandNpcPanelSpawner host;
    [HideInInspector] public string firstMeetKeyToMarkOnClose;

    public void CloseSelf()
    {
        // SFX: close NPC panel
        if (SoundEffectsManager.Instance != null)
            SoundEffectsManager.Instance.PlaySoundEffect("ClosePanel");

        if (!string.IsNullOrEmpty(firstMeetKeyToMarkOnClose))
        {
            PlayerPrefs.SetInt(firstMeetKeyToMarkOnClose, 1);
            PlayerPrefs.Save();
            firstMeetKeyToMarkOnClose = null;
        }

        if (!host)
        {
#if UNITY_2023_1_OR_NEWER
            host = FindFirstObjectByType<IslandNpcPanelSpawner>(FindObjectsInactive.Include);
#else
            host = FindObjectOfType<IslandNpcPanelSpawner>(true);
#endif
        }

        if (host) host.CloseNpcUI();
        else Destroy(gameObject);
    }
}

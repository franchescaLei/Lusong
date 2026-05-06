using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Handles the reward display when the Apo Daluyong quest is completed.
/// Shows karma meter information and handles the transition back to island UI.
/// </summary>
public class ApoDaluyongQuestReward : MonoBehaviour
{
    [Header("Reward UI")]
    public GameObject rewardPanel;
    public Image rewardImage;
    public TMP_Text rewardTitle;
    public TMP_Text rewardDescription;
    public Button closeButton;

    [Header("Reward Content")]
    public Sprite karmaMeterSprite;
    public string rewardTitleText = "Karma Meter Unlocked!";
    public string rewardDescriptionText = "You can now monitor your karma levels. Your actions affect the balance of the world around you!";

    [Header("References")]
    public ApoDaluyongIntroQuestStarter questStarter;

    void Reset()
    {
        if (!questStarter) questStarter = GetComponent<ApoDaluyongIntroQuestStarter>();
    }

    void Awake()
    {
        if (closeButton)
        {
            closeButton.onClick.AddListener(OnCloseReward);
        }
    }

    void OnDestroy()
    {
        if (closeButton)
        {
            closeButton.onClick.RemoveListener(OnCloseReward);
        }
    }

    /// <summary>
    /// Called when the quest is completed. Shows the reward panel.
    /// </summary>
    public void ShowReward()
    {
        Debug.Log("[ApoDaluyongQuestReward] ShowReward() called");
        
        if (rewardPanel)
        {
            Debug.Log("[ApoDaluyongQuestReward] Activating reward panel");
            rewardPanel.SetActive(true);
            
            // Ensure the panel is visible and on top
            if (rewardPanel.transform.parent != null)
            {
                rewardPanel.transform.SetAsLastSibling();
            }
        }
        else
        {
            Debug.LogError("[ApoDaluyongQuestReward] rewardPanel is not assigned!");
        }

        if (rewardImage && karmaMeterSprite)
        {
            rewardImage.sprite = karmaMeterSprite;
        }

        if (rewardTitle)
        {
            rewardTitle.text = rewardTitleText;
        }

        if (rewardDescription)
        {
            rewardDescription.text = rewardDescriptionText;
        }
    }

    void OnCloseReward()
    {
        // SFX: close reward panel
        if (SoundEffectsManager.Instance != null)
            SoundEffectsManager.Instance.PlaySoundEffect("ClosePanel");

        if (rewardPanel)
        {
            rewardPanel.SetActive(false);
        }

        // Unlock the karma meter
        PlayerPrefs.SetInt("KarmaMeterUnlocked", 1);
        PlayerPrefs.Save();
        Debug.Log("[ApoDaluyongQuestReward] Karma meter unlocked!");

        // After accepting reward, show post-quest chatter
        if (questStarter && questStarter.dialogueUI)
        {
            var postQuestChatter = questStarter.GetComponent<ApoDaluyongPostQuestChatter>();
            if (postQuestChatter)
            {
                postQuestChatter.PlayRandomOneLiner(questStarter.dialogueUI);
            }
            else
            {
                // Fallback
                DialogueRunner.I.StartDialogueByKey("ApoDaluyong", "PostQuest_Generic_01", questStarter.dialogueUI);
            }
        }

        Debug.Log("[ApoDaluyongQuestReward] Reward accepted! Showing post-quest chatter.");
    }
}

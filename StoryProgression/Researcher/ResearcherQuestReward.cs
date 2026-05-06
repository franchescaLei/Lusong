using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Handles the reward display when the researcher quest is completed.
/// Shows pollution meter information and handles the transition back to island UI.
/// </summary>
public class ResearcherQuestReward : MonoBehaviour
{
    [Header("Reward UI")]
    public GameObject rewardPanel;
    public Image rewardImage;
    public TMP_Text rewardTitle;
    public TMP_Text rewardDescription;
    public Button closeButton;

    [Header("Reward Content")]
    public Sprite pollutionMeterSprite;
    public string rewardTitleText = "Pollution Meter Unlocked!";
    public string rewardDescriptionText = "You can now monitor pollution levels in the ocean. Keep the waters clean to maintain healthy fish populations!";

    [Header("References")]
    public ResearcherIntroQuestStarter questStarter;

    void Reset()
    {
        if (!questStarter) questStarter = GetComponent<ResearcherIntroQuestStarter>();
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
        Debug.Log("[ResearcherQuestReward] ShowReward() called");
        
        if (rewardPanel)
        {
            Debug.Log("[ResearcherQuestReward] Activating reward panel");
            rewardPanel.SetActive(true);
            
            // Ensure the panel is visible and on top
            if (rewardPanel.transform.parent != null)
            {
                rewardPanel.transform.SetAsLastSibling();
            }
        }
        else
        {
            Debug.LogError("[ResearcherQuestReward] rewardPanel is not assigned!");
        }

        if (rewardImage && pollutionMeterSprite)
        {
            rewardImage.sprite = pollutionMeterSprite;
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

        // After accepting reward, show post-quest chatter (like Mayor does after debt is cleared)
        if (questStarter && questStarter.dialogueUI)
        {
            var postQuestChatter = questStarter.GetComponent<ResearcherPostQuestChatter>();
            if (postQuestChatter)
            {
                postQuestChatter.PlayRandomOneLiner(questStarter.dialogueUI);
            }
            else
            {
                // Fallback
                DialogueRunner.I.StartDialogueByKey("Researcher", "PostQuest_Generic_01", questStarter.dialogueUI);
            }
        }

        Debug.Log("[ResearcherQuestReward] Reward accepted! Showing post-quest chatter.");
    }
}

using UnityEngine;

[CreateAssetMenu(fileName = "New Tutorial", menuName = "Game/Tutorial Data")]
public class TutorialData : ScriptableObject
{
    [Header("Tutorial Info")]
    public string tutorialId;

    [Header("Visual")]
    public Sprite tutorialImage;
}
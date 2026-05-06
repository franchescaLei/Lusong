using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Tutorial Database", menuName = "Game/Tutorial Database")]
public class TutorialDatabase : ScriptableObject
{
    [Header("All Tutorials")]
    public List<TutorialData> allTutorials = new List<TutorialData>();
}
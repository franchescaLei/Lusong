using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "FishDatabase", menuName = "Fishing/Fish Database", order = 2)]
public class FishDatabase : ScriptableObject
{
    public List<FishData> allFish = new List<FishData>();
}

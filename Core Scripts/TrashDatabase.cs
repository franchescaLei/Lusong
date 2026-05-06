using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "TrashDatabase", menuName = "Fishing/Trash Database", order = 3)]
public class TrashDatabase : ScriptableObject
{
    public List<FishData> allTrash = new List<FishData>();
    public bool Contains(FishData data) => data != null && allTrash != null && allTrash.Contains(data);
}

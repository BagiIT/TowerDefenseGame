using UnityEngine;

[System.Serializable]
public struct BuildingDatabaseEnty
{
    public TowerDefinition Definition;
    public GameObject Prefab;
    public bool IsUnlocked;
}

[CreateAssetMenu(menuName = "Game/Building Database")]
public sealed class BuildingDatabase : ScriptableObject
{
    public BuildingDatabaseEnty[] Buildings;
}




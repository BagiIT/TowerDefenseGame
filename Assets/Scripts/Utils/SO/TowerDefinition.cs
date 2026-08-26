using UnityEngine;

[CreateAssetMenu(menuName = "ScriptableObjects/TowerDefinition", fileName = "TowerDefinition")]
public class TowerDefinition : BaseItemDefinition
{
    public TowerDataObject TowerObj = new();
}

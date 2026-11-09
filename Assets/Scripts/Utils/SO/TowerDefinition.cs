using UnityEngine;

[CreateAssetMenu(menuName = "ScriptableObjects/TowerDefinition", fileName = "TowerDefinition")]
public class TowerDefinition : BaseItemDefinition
{
    public TowerUpgradeDataObj TowerUpgradeObj = new();
    public TowerDataObject TowerObj = new();
}

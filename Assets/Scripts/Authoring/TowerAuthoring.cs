
using Unity.Entities;
using UnityEngine;


[RequireComponent(typeof(HealthAuthoring))]
[RequireComponent(typeof(InitializableAuthoring))]
[RequireComponent(typeof(TypeAuthoring))]
[RequireComponent(typeof(EntityNameAuthoring))]
public class TowerAuthoring : MonoBehaviour
{
    public TowerDefinition TowerData;
    public GameObject RangeVisualGO;
}

class TowerAuthoringBaker : Baker<TowerAuthoring>
{
    public override void Bake(TowerAuthoring authoring)
    {
        Entity entity = GetEntity(TransformUsageFlags.Dynamic);

        AddComponent(entity, new Tower
        {
            TowerData = BlobAuthoringUtility.BakeToBlob(this, authoring.TowerData.TowerObj)
        });
        AddComponent(entity, new TowerUpgradeStats
        {
            PathAIndex = -1,
            PathBIndex = -1,
        });
        AddComponent(entity, new TowerUpgrade
        {
            TowerUpgradeData = BlobAuthoringUtility.BakeToBlob(this, authoring.TowerData.TowerUpgradeObj)
        });
        
        
        AddComponent(entity, new RangeVisualEntity
        {
            Value = GetEntity(authoring.RangeVisualGO, TransformUsageFlags.Dynamic)
        });
        
        AddComponent(entity, new Selected());
        SetComponentEnabled<Selected>(entity, false);
    }
}

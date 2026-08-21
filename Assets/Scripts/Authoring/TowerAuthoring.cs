
using Unity.Entities;
using UnityEngine;


[RequireComponent(typeof(HealthAuthoring))]
[RequireComponent(typeof(InitializableAuthoring))]
[RequireComponent(typeof(TypeAuthoring))]
[RequireComponent(typeof(EntityNameAuthoring))]
public class TowerAuthoring : MonoBehaviour
{
    public TowerDataObject TowerData;
}

class TowerAuthoringBaker : Baker<TowerAuthoring>
{
    public override void Bake(TowerAuthoring authoring)
    {
        Entity entity = GetEntity(TransformUsageFlags.Dynamic);

        AddComponent(entity, new Tower
        {
            TowerData = BlobAuthoringUtility.BakeToBlob(this, authoring.TowerData)
        });
    }
}

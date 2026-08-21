using Unity.Entities;
using UnityEngine;



[RequireComponent(typeof(HealthAuthoring))]
[RequireComponent(typeof(InitializableAuthoring))]
[RequireComponent(typeof(TypeAuthoring))]
[RequireComponent(typeof(EntityNameAuthoring))]
class UnitAuthoring : MonoBehaviour
{
    public UnitDataObject UnitData;
}

class UnitAuthoringBaker : Baker<UnitAuthoring>
{
    public override void Bake(UnitAuthoring authoring)
    {
        Entity entity = GetEntity(authoring, TransformUsageFlags.Dynamic);
        AddComponent(entity, new Unit
        {
            UnitData = BlobAuthoringUtility.BakeToBlob(this, authoring.UnitData),
            
            MaxSpeedMultiplier = 1f
        });
    }
}

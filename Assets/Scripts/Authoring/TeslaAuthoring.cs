using Unity.Entities;
using UnityEngine;

[RequireComponent(typeof(TowerAuthoring))]
class TeslaAuthoring : MonoBehaviour
{
    public TowerAuthoring TowerAuthoring;
}

class TeslaAuthoringBaker : Baker<TeslaAuthoring>
{
    public override void Bake(TeslaAuthoring authoring)
    {
        Entity entity = GetEntity(TransformUsageFlags.Dynamic);
        AddComponent(entity,new TargetDetection
        {
            DetectionTimer = authoring.TowerAuthoring.TowerData.TowerObj.Data.DetectionInterval,
            SelectionType = authoring.TowerAuthoring.TowerData.TowerObj.Data.SelectionType,
            CurrentTarget = Entity.Null
        });
        AddComponent(entity,new AttackCooldown
        {
            AttackTimer = authoring.TowerAuthoring.TowerData.TowerObj.Data.AttackDelay
        });
        AddComponent(entity, new AttackRange
        {
            Range = authoring.TowerAuthoring.TowerData.TowerObj.Data.AttackRange,
            RangeMultiplier = 1f
        });
        AddComponent(entity,new AOE_Attack
        {
            DamageMultiplier = 1f,
            Radius = authoring.TowerAuthoring.TowerData.TowerObj.Data.AttackRange,
        });
        AddComponent(entity, new ExecuteAttack());
        SetComponentEnabled<ExecuteAttack>(entity,false);
        
    }
}

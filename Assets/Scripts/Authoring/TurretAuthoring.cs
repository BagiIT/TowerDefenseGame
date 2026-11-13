using Unity.Entities;
using UnityEngine;


[RequireComponent(typeof(TowerAuthoring))]
class TurretAuthoring : MonoBehaviour
{
    public GameObject ProjectilePrefab;
    public TowerAuthoring TowerAuthoring;
}

class TurretAuthoringBaker : Baker<TurretAuthoring>
{
    public override void Bake(TurretAuthoring authoring)
    {
        Entity entity = GetEntity(authoring, TransformUsageFlags.Dynamic);
        AddComponent(entity, new TargetDetection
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
        AddComponent(entity, new DirectAttack
        {
            DamageMultiplier = 1f
        });
        AddComponent(entity, new ExecuteAttack());
        SetComponentEnabled<ExecuteAttack>(entity,false);
    }
}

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
            DetectionTimer = authoring.TowerAuthoring.TowerData.Data.DetectionInterval,
            UnitSelectionType = 1,
            CurrentTarget = Entity.Null
        });
        AddComponent(entity,new AttackCooldown
        {
            AttackTimer = authoring.TowerAuthoring.TowerData.Data.AttackDelay
        });
        AddComponent(entity, new ProjectileAttack
        {
            ProjectilePrefab = GetEntity(authoring.ProjectilePrefab,TransformUsageFlags.Dynamic),
            ProjectileSpeedMultiplier = 1f,
            ProjectilesPerShotMultiplier = 1f,
            DamageMultiplier = 1f
            
        });
        AddComponent(entity, new ExecuteAttack());
        SetComponentEnabled<ExecuteAttack>(entity,false);
    }
}

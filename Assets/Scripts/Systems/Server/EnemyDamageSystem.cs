using Unity.Burst;
using Unity.Entities;

[WorldSystemFilter(WorldSystemFilterFlags.ServerSimulation)]
public partial struct EnemyDamageSystem : ISystem
{
    private ComponentLookup<Health> HealthLookup;
    
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        HealthLookup = state.GetComponentLookup<Health>();
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        HealthLookup.Update(ref state);
        foreach (var (tag, path,faction,health, entity) in SystemAPI.Query<Unit, RefRO<PathFollower>, RefRO<ActorFaction>, RefRW<Health>>().WithEntityAccess())
        {
            if (path.ValueRO.IsComplete == 1)
            {
                //at the end of line do damage
                var data = tag.UnitData.Value;
                var towerHealth = HealthLookup[tag.TargetPlayerEntity];
                towerHealth.CurrentHealth -= 10;
                HealthLookup[tag.TargetPlayerEntity] = towerHealth;
                health.ValueRW.CurrentHealth = 0;
                health.ValueRW.LastDeltDamageBy = -1;
            }
        }
    }

    [BurstCompile]
    public void OnDestroy(ref SystemState state)
    {

    }
}
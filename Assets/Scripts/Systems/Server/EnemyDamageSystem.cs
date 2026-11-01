using Unity.Burst;
using Unity.Entities;
using Unity.Netcode;
using Unity.VisualScripting;
using UnityEngine;

[WorldSystemFilter(WorldSystemFilterFlags.ServerSimulation)]
public partial struct EnemyDamageSystem : ISystem
{
    private ComponentLookup<Health> HealthLookup;
    
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<GameIsSimulating>();
        HealthLookup = state.GetComponentLookup<Health>();
    }

    //[BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        HealthLookup.Update(ref state);
        foreach (var (tag, path,faction,health, entity) in SystemAPI.Query<Unit, RefRO<PathFollower>, RefRO<ActorFaction>, RefRW<Health>>().WithEntityAccess())
        {
            if (path.ValueRO.IsComplete == 1)
            {
                //at the end of line do damage
                var data = tag.UnitData.Value;
                if(tag.TargetPlayerEntity == Entity.Null) return;
                
                var playerHealth = HealthLookup[tag.TargetPlayerEntity];
                playerHealth.CurrentHealth -= 10;
                HealthLookup[tag.TargetPlayerEntity] = playerHealth;
                health.ValueRW.CurrentHealth = 0;
                health.ValueRW.LastDeltDamageBy = state.EntityManager.GetComponentData<GhostOwner>(tag.TargetPlayerEntity).NetworkId;
            }
        }
    }

    [BurstCompile]
    public void OnDestroy(ref SystemState state)
    {

    }
}
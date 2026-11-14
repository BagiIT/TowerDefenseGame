using System.Reflection.Metadata;
using Unity.Burst;
using Unity.Entities;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;


[WorldSystemFilter(WorldSystemFilterFlags.ServerSimulation)]
public partial struct ServerUpgradeSystem : ISystem
{
    private ComponentLookup<Unity.Netcode.NetworkId> networkIdFromEntity;
    
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<GameIsSimulating>();
        state.RequireForUpdate<EndSimulationEntityCommandBufferSystem.Singleton>();
        networkIdFromEntity = state.GetComponentLookup<Unity.Netcode.NetworkId>(true);
    }

    [BurstDiscard]
    public void OnUpdate(ref SystemState state)
    { 
        networkIdFromEntity.Update(ref state);
        var ecb = SystemAPI.GetSingleton<EndSimulationEntityCommandBufferSystem.Singleton>().CreateCommandBuffer(state.WorldUnmanaged);
        foreach (var (rpc, req,reqEntity) in SystemAPI.Query<ReceiveRpcCommandRequest, RefRO<ClientUpgradeRequestRpc>>().WithEntityAccess())
        {
            Debug.Log($"Entity {reqEntity} made request to upgrade {req.ValueRO.TowerEntity} for path {req.ValueRO.IsPathA}");
            
            var networkId = networkIdFromEntity[rpc.SourceConnection];
            Entity playerEntity = Entity.Null;

            foreach (var (ghostOwner, entity) in SystemAPI.Query<RefRO<GhostOwner>>().WithEntityAccess().WithAll<PlayerTag>())
            {
                if (ghostOwner.ValueRO.NetworkId == networkId.Value)
                {
                    playerEntity = entity;
                    break;
                }
            }
            
            var money = state.EntityManager.GetComponentDataRW<PlayerCurrency>(playerEntity);
            var upgradeProgress = state.EntityManager.GetComponentDataRW<TowerUpgradeStats>(req.ValueRO.TowerEntity);
            var towerUpgrades = state.EntityManager.GetComponentData<TowerUpgrade>(req.ValueRO.TowerEntity);
            var nextIndex = -1;
            
            switch (req.ValueRO.IsPathA)
            {
                case 0:
                    nextIndex = upgradeProgress.ValueRO.PathBIndex;
                    nextIndex++;
                    
                    if(nextIndex >= towerUpgrades.TowerUpgradeData.Value.PathB.Length)
                    {
                        Debug.Log("index above got path lenght");
                        ecb.DestroyEntity(reqEntity);
                        continue;
                    }
                    
                    if (money.ValueRO.Value >= towerUpgrades.TowerUpgradeData.Value.PathB[nextIndex].ResourceCost)
                    {
                        //can upgrade
                        money.ValueRW.Value -= towerUpgrades.TowerUpgradeData.Value.PathB[nextIndex].ResourceCost;
                        Debug.Log(towerUpgrades.TowerUpgradeData.Value.PathB[nextIndex].ResourceCost + " " +towerUpgrades.TowerUpgradeData.Value.PathB[nextIndex].Name);
                        upgradeProgress.ValueRW.PathBIndex++;
                        
                        //apply effects
                        GrantEffects(ref state,req.ValueRO.TowerEntity, towerUpgrades.TowerUpgradeData.Value.PathB[nextIndex]);
                    }
                    else
                    {
                        Debug.Log("money not passed");
                        //cant upgrade not enough money
                        ecb.DestroyEntity(reqEntity);
                        continue;
                    }
                    break;
                case 1:
                    nextIndex = upgradeProgress.ValueRO.PathAIndex;
                    nextIndex++;

                    if(nextIndex >= towerUpgrades.TowerUpgradeData.Value.PathA.Length)
                    {
                        Debug.Log("index above got path lenght");
                        ecb.DestroyEntity(reqEntity);
                        continue;
                    }
                    
                    if (money.ValueRO.Value >= towerUpgrades.TowerUpgradeData.Value.PathA[nextIndex].ResourceCost)
                    {
                        //can upgrade
                        money.ValueRW.Value -= towerUpgrades.TowerUpgradeData.Value.PathA[nextIndex].ResourceCost;
                        Debug.Log(towerUpgrades.TowerUpgradeData.Value.PathA[nextIndex].ResourceCost + " " + towerUpgrades.TowerUpgradeData.Value.PathA[nextIndex].Name);
                        upgradeProgress.ValueRW.PathAIndex++;

                        //apply effects
                        GrantEffects(ref state,req.ValueRO.TowerEntity, towerUpgrades.TowerUpgradeData.Value.PathA[nextIndex]);
                    }
                    else
                    {
                        Debug.Log("money not passed");
                        //cant upgrade not enough money
                        ecb.DestroyEntity(reqEntity);
                        continue;
                    }
                    break;
            }
            ecb.DestroyEntity(reqEntity);
        }
    }

    private void GrantEffects(ref SystemState state, Entity tower, TowerUpgradeDefinition upgrade)
    {
        var data = state.EntityManager.GetComponentData<Tower>(tower).TowerData;
        if (upgrade.Effects.AttackSpeedBonus > 0)
        {
            if (state.EntityManager.HasComponent<DirectAttack>(tower))
            {
                var da = state.EntityManager.GetComponentDataRW<DirectAttack>(tower);
                
            }
            if(state.EntityManager.HasComponent<ProjectileAttack>(tower))
            {
                var pa = state.EntityManager.GetComponentDataRW<ProjectileAttack>(tower);
                
            }

            if (state.EntityManager.HasComponent<AOE_Attack>(tower))
            {
                var aa = state.EntityManager.GetComponentDataRW<AOE_Attack>(tower);
                
            }
        }
        if (upgrade.Effects.DamageBonus > 0)
        {
            if (state.EntityManager.HasComponent<DirectAttack>(tower))
            {
                var da = state.EntityManager.GetComponentDataRW<DirectAttack>(tower);
                da.ValueRW.DamageMultiplier *= upgrade.Effects.DamageBonus;
            }
            if(state.EntityManager.HasComponent<ProjectileAttack>(tower))
            {
                var pa = state.EntityManager.GetComponentDataRW<ProjectileAttack>(tower);
                pa.ValueRW.DamageMultiplier *= upgrade.Effects.DamageBonus;
            }

            if (state.EntityManager.HasComponent<AOE_Attack>(tower))
            {
                var aa = state.EntityManager.GetComponentDataRW<AOE_Attack>(tower);
                aa.ValueRW.DamageMultiplier *= upgrade.Effects.DamageBonus;
            }
        }
        if (upgrade.Effects.RnageBonus > 0)
        {
            if (state.EntityManager.HasComponent<AOE_Attack>(tower))
            {
                var aa = state.EntityManager.GetComponentDataRW<AOE_Attack>(tower);
                aa.ValueRW.Radius *= upgrade.Effects.RnageBonus;
            }

            if (state.EntityManager.HasComponent<AttackRange>(tower))
            {
                var ar = state.EntityManager.GetComponentDataRW<AttackRange>(tower);
                ar.ValueRW.RangeMultiplier *= upgrade.Effects.RnageBonus;
                ar.ValueRW.Range = data.Value.AttackRange * ar.ValueRO.RangeMultiplier;
            }
        }
        
    }

    [BurstCompile]
    public void OnDestroy(ref SystemState state)
    {

    }
}

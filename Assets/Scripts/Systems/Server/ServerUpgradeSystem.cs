using Unity.Burst;
using Unity.Entities;
using Unity.Netcode;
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
            var currentIndex = -1;
            BlobArray<TowerUpgradeDefinition> path = new BlobArray<TowerUpgradeDefinition>();
            switch (req.ValueRO.IsPathA)
            {
                case 0:
                    path = towerUpgrades.TowerUpgradeData.Value.PathB;
                    currentIndex = upgradeProgress.ValueRO.PathBIndex;
                    break;
                case 1:
                    path = towerUpgrades.TowerUpgradeData.Value.PathA;
                    currentIndex = upgradeProgress.ValueRO.PathAIndex;
                    break;
            }
            if (path.Length == 0 )
            {
                Debug.Log("paht == 0");
                ecb.DestroyEntity(reqEntity);
                continue;
            }
            if(currentIndex >= path.Length)
            {
                Debug.Log("index above got path lenght");
                ecb.DestroyEntity(reqEntity);
                continue;
            }
            if (money.ValueRO.Value >= path[currentIndex].ResourceCost)
            {
                //can upgrade
                money.ValueRW.Value -= path[currentIndex].ResourceCost;
                if (req.ValueRO.IsPathA == 1)
                {
                    upgradeProgress.ValueRW.PathAIndex++;
                }
                else
                {
                    upgradeProgress.ValueRW.PathBIndex++;
                }
                
                //apply effects
                
            }
            else
            {
                Debug.Log("money not passed");
                //cant upgrade not enough money
                ecb.DestroyEntity(reqEntity);
                continue;
            }
            
            
            ecb.DestroyEntity(reqEntity);
        }
    }

    [BurstCompile]
    public void OnDestroy(ref SystemState state)
    {

    }
}

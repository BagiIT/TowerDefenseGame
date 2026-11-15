using Unity.Burst;
using Unity.Entities;
using Unity.Netcode;
using UnityEngine.InputSystem;

[WorldSystemFilter(WorldSystemFilterFlags.ClientSimulation | WorldSystemFilterFlags.ClientSimulation)]
public partial struct PlayerUpgradeSystem : ISystem
{
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {

    }

    //[BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        Entity player = Entity.Null;
        Entity tower;
        var ecb = SystemAPI.GetSingletonRW<EndSimulationEntityCommandBufferSystem.Singleton>().ValueRW.CreateCommandBuffer(state.WorldUnmanaged);
        foreach (var (tag,entity) in SystemAPI.Query<PlayerTag>().WithAll<GhostOwnerIsLocal>().WithEntityAccess())
        {
            player = entity;
        }
        foreach (var (upgradeStats, towerUpgrade, entity) in SystemAPI.Query<RefRW<TowerUpgradeStats>,RefRO<TowerUpgrade>>().WithAll<Selected>().WithEntityAccess())
        {
            //debug for now
            if (Keyboard.current.iKey.wasPressedThisFrame)
            {
                //left
                var req = ecb.CreateEntity();
                ecb.AddComponent(req, new RequestUpgradeEvent
                {
                    IsPathA = 1,
                    towerEntity = entity,
                    playerEntity = player,
                });
            }
            if (Keyboard.current.oKey.wasPressedThisFrame)
            {
                var req = ecb.CreateEntity();
                ecb.AddComponent(req, new RequestUpgradeEvent
                {
                    IsPathA = 0,
                    towerEntity = entity,
                    playerEntity = player,
                });
                //right
            }
        }
        
        foreach (var (requestUpgradeEvent,entity) in SystemAPI.Query<RefRO<RequestUpgradeEvent>>().WithEntityAccess())
        {
            var reqEntity = ecb.CreateEntity();
            var req = new ClientUpgradeRequestRpc
            {
                IsPathA = requestUpgradeEvent.ValueRO.IsPathA,
                TowerEntity = requestUpgradeEvent.ValueRO.towerEntity
            };
            
            ecb.AddComponent(reqEntity,req);
            ecb.AddComponent<SendRpcCommandRequest>(reqEntity);
            
            ecb.DestroyEntity(entity);
        }
    }

    [BurstCompile]
    public void OnDestroy(ref SystemState state)
    {

    }
}
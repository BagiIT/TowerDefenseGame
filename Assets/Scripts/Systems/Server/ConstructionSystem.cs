using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Netcode;
using Unity.Transforms;
using UnityEngine;


[WorldSystemFilter(WorldSystemFilterFlags.ServerSimulation)]
public partial struct ConstructionSystem : ISystem
{
    private ComponentLookup<Unity.Netcode.NetworkId> networkIdFromEntity;
    private ComponentLookup<GhostOwner> _ghostOwnerFromEntity;
    
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        networkIdFromEntity = state.GetComponentLookup<Unity.Netcode.NetworkId>(true);
        _ghostOwnerFromEntity = state.GetComponentLookup<GhostOwner>(true);
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        networkIdFromEntity.Update(ref state);
        _ghostOwnerFromEntity.Update(ref state);
        
        var ecb = new EntityCommandBuffer(Allocator.Temp);
        foreach (var (request, reqSrc, reqEntity) in SystemAPI.Query<RefRO<ClientBuildRequestRpc>,RefRW<ReceiveRpcCommandRequest>>().WithEntityAccess())
        {
            var networkId = networkIdFromEntity[reqSrc.ValueRO.SourceConnection];
            
            // Find the player entity owned by this NetworkId
            Entity playerEntity = Entity.Null;

            // Option A: iterate all GhostOwner entities (fine if player count is small)
            foreach (var (ghostOwner, entity) in SystemAPI
                         .Query<RefRO<GhostOwner>>()
                         .WithEntityAccess()
                         .WithAll<PlayerTag>()) // ensure it's a player-like entity
            {
                if (ghostOwner.ValueRO.NetworkId == networkId.Value)
                {
                    playerEntity = entity;
                    break;
                }
            }

            if (playerEntity == Entity.Null)
                continue; // no player entity found for this connection
            Debug.Log(playerEntity);
            var buildCatalog = state.EntityManager.GetBuffer<BuildCatalogEntry>(playerEntity);
            var building = buildCatalog.ElementAt(request.ValueRO.BuildingIndex);
            if (building.IsUnlocked == 0)
            {
                //buildign locked cant build.
                ecb.DestroyEntity(reqEntity);
                continue;
            }
            //building unlocked
            var playerCurrency = state.EntityManager.GetComponentDataRW<PlayerCurrency>(playerEntity);
            if (playerCurrency.ValueRO.Value < 10)
            {
                //no enough points to build
                ecb.DestroyEntity(reqEntity);
                continue;
            }

            playerCurrency.ValueRW.Value -= 10;
            var e = ecb.Instantiate(building.Prefab);
            ecb.SetComponent(e, new GhostOwner{NetworkId = networkId.Value});
            ecb.SetComponent(e, LocalTransform.FromPosition(request.ValueRO.BuildPosition));
            ecb.DestroyEntity(reqEntity);
        }
        ecb.Playback(state.EntityManager);
    }

    [BurstCompile]
    public void OnDestroy(ref SystemState state)
    {

    }
}
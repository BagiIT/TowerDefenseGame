using Microsoft.Extensions.DependencyInjection;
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
        state.RequireForUpdate<GameIsSimulating>();
        state.RequireForUpdate<EndSimulationEntityCommandBufferSystem.Singleton>();
        networkIdFromEntity = state.GetComponentLookup<Unity.Netcode.NetworkId>(true);
        _ghostOwnerFromEntity = state.GetComponentLookup<GhostOwner>(true);
    }

    //[BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        networkIdFromEntity.Update(ref state);
        _ghostOwnerFromEntity.Update(ref state);

        var ecb = SystemAPI
            .GetSingleton<EndSimulationEntityCommandBufferSystem.Singleton>()
            .CreateCommandBuffer(state.WorldUnmanaged);

        HandleBuildRequests(ref state, ecb);
        HandleRemovaleRequests(ref state, ecb);
    }

    [BurstCompile]
    public void OnDestroy(ref SystemState state)
    {

    }

    private void HandleBuildRequests(ref SystemState state, EntityCommandBuffer ecb)
    {
        foreach (var (request, reqSrc, reqEntity) in SystemAPI
                     .Query<RefRO<ClientBuildRequestRpc>, RefRW<ReceiveRpcCommandRequest>>().WithEntityAccess())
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
            if (!SystemAPI.TryGetComponent(building.Prefab, out Tower tower))
            {
                ecb.DestroyEntity(reqEntity);
                continue;
            }

            if (playerCurrency.ValueRO.Value < tower.TowerData.Value.ResourcesCost)
            {
                //no enough points to build
                ecb.DestroyEntity(reqEntity);
                continue;
            }

            playerCurrency.ValueRW.Value -= tower.TowerData.Value.ResourcesCost;
            var e = ecb.Instantiate(building.Prefab);
            ecb.SetComponent(e, new GhostOwner { NetworkId = networkId.Value });
            ecb.SetComponent(e, LocalTransform.FromPosition(request.ValueRO.BuildPosition));
            
            var playerFaction = state.EntityManager.GetComponentData<ActorFaction>(playerEntity).Value;
            ecb.SetComponent(e, new ActorFaction { Value = playerFaction });
            ecb.DestroyEntity(reqEntity);
        }
    }

    private void HandleRemovaleRequests(ref SystemState state, EntityCommandBuffer ecb)
    {
        foreach (var (request, reqSrc, reqEntity) in SystemAPI
                     .Query<RefRO<ClientRemoveRequestRpc>, RefRW<ReceiveRpcCommandRequest>>().WithEntityAccess())
        {
            var networkId = networkIdFromEntity[reqSrc.ValueRO.SourceConnection].Value;
            var removalNetworkId = state.EntityManager.GetComponentData<GhostOwner>(request.ValueRO.EntityToRemove)
                .NetworkId;
#if UNITY_EDITOR
            Debug.Log(
                $"NetworkdId of the rpc requester: {networkId}, :: NetworkId of the entity to be removed: {removalNetworkId}");
#endif
            if (networkId != removalNetworkId)
            {
                //entity to remove is not owned by the requester
                ecb.DestroyEntity(reqEntity);
                break;
            }

            var clientsMap = SystemAPI.GetSingletonBuffer<ClientsMap>();
            if (removalNetworkId >= clientsMap.Length)
            {
#if UNITY_EDITOR
                Debug.LogWarning($"NetworkdId removing : {removalNetworkId} is outside the clients map");
#endif
                ecb.DestroyEntity(reqEntity);
                continue;
            }

            Entity removalPlayerEntity = clientsMap[removalNetworkId].PlayerEntity;
            //same so owns it
            //issue refund for the build cost
            TowerData data = SystemAPI.GetComponent<Tower>(request.ValueRO.EntityToRemove).TowerData.Value;
            var pCurrency = state.EntityManager.GetComponentDataRW<PlayerCurrency>(removalPlayerEntity);
            pCurrency.ValueRW.Value += data.ResourcesCost;


            //remove the tower
            ecb.DestroyEntity(request.ValueRO.EntityToRemove);

            //remove rpc
            ecb.DestroyEntity(reqEntity);
        }
    }
}
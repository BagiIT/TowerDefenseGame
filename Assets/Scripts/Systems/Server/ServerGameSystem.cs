using System;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Netcode;
using Unity.Transforms;
using UnityEngine;
using Random = Unity.Mathematics.Random;

[WorldSystemFilter(WorldSystemFilterFlags.ServerSimulation)]
[UpdateBefore(typeof(InitializeGameSystem))]
public partial struct ServerGameSystem : ISystem
{
    private ComponentLookup<JoinedClient> _joinedClientLookup;

    private bool _requestDisconnect;
    private int _disconnectedId;
    private bool editor;
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<NetworkStreamDriver>();
        state.RequireForUpdate<ClientsMap>();

        Entity randomEntity = state.EntityManager.CreateEntity();
        uint seed = unchecked((uint)DateTime.UtcNow.Ticks);
        state.EntityManager.AddComponentData(randomEntity, new FixedRandom
        {
            Random = Random.CreateFromIndex(seed),
        });

        _requestDisconnect = false;
        _disconnectedId = -1;
        editor = false;
        
        var mapSingleton = state.EntityManager.CreateSingletonBuffer<ClientsMap>();
        state.EntityManager.GetBuffer<ClientsMap>(mapSingleton).Add(default);
        _joinedClientLookup = state.GetComponentLookup<JoinedClient>();
    }

    [BurstDiscard]
    public void OnUpdate(ref SystemState state)
    {
        _joinedClientLookup.Update(ref state);

        var ecb = SystemAPI.GetSingletonRW<BeginSimulationEntityCommandBufferSystem.Singleton>().ValueRW
            .CreateCommandBuffer(state.WorldUnmanaged);
        var clientsMap = SystemAPI.GetSingletonBuffer<ClientsMap>();

        SyncExistingConnections(ref state, clientsMap);

        var connectionEventsForTick = SystemAPI.GetSingleton<NetworkStreamDriver>().ConnectionEventsForTick;
        RefreshClientsMap(ref state, ecb, clientsMap, connectionEventsForTick);

        if (SystemAPI.HasSingleton<GameSceneReady>() && SystemAPI.TryGetSingleton(out Spawner spawner))
        {
            CheckGameReady(ref state, clientsMap);
            HandleJoinRequests(ref state, spawner.PlayerPrefab, ecb);
        }

        if (_requestDisconnect)
        {
            _requestDisconnect = false;
            NetcodeConnectionBridge.RaiseClientDisconnected(_disconnectedId);
        }
    }

    private void SyncExistingConnections(ref SystemState state, DynamicBuffer<ClientsMap> clientsMap)
    {
        foreach (var (networkId, entity) in SystemAPI.Query<RefRO<NetworkId>>().WithEntityAccess())
        {
            var id = networkId.ValueRO.Value;
            if (clientsMap.Length < id + 1)
                clientsMap.Resize(id + 1, NativeArrayOptions.ClearMemory);

            if (clientsMap[id].ConnectionEntity == Entity.Null)
                clientsMap.ElementAt(id).ConnectionEntity = entity;
        }
    }

    private void CheckGameReady(ref SystemState state, DynamicBuffer<ClientsMap> clientsMap)
    {
        if (!SystemAPI.TryGetSingletonEntity<GameStateTag>(out var game))
            return;

        int players = 0;
        for (int i = 1; i < clientsMap.Length; i++)
            if (clientsMap[i].ConnectionEntity != Entity.Null)
                players++;

        if (players < 2)
        {
            if (SystemAPI.IsComponentEnabled<GameIsSimulatingTag>(game))
                SystemAPI.SetComponentEnabled<GameIsSimulatingTag>(game, false);
            if (SystemAPI.IsComponentEnabled<GameReadyTag>(game))
                SystemAPI.SetComponentEnabled<GameReadyTag>(game, false);
            return;
        }

        if (!SystemAPI.IsComponentEnabled<GameReadyTag>(game))
            SystemAPI.SetComponentEnabled<GameReadyTag>(game, true);
    }

    private void HandleJoinRequests(ref SystemState state, Entity spawnerPlayerPrefab, EntityCommandBuffer ecb)
    {
        foreach (var (request, rpcReceive, entity) in SystemAPI
                     .Query<RefRO<ClientJoinRequestRpc>, RefRW<ReceiveRpcCommandRequest>>().WithEntityAccess())
        {
            if (SystemAPI.HasComponent<NetworkId>(rpcReceive.ValueRW.SourceConnection) &&
                !SystemAPI.HasComponent<NetworkStreamInGame>(rpcReceive.ValueRW.SourceConnection))
            {
                SpawnPlayerCharacter(ref state, ecb, rpcReceive.ValueRW.SourceConnection, request.ValueRO.PlayerName);
            }
            ecb.DestroyEntity(entity);
        }
    }

    private void SpawnPlayerCharacter(ref SystemState state, EntityCommandBuffer ecb, Entity connectionEntity, FixedString64Bytes playerName)
    {
        var playerPrefab = SystemAPI.GetSingleton<Spawner>().PlayerPrefab;
        var ownerNetworkId = SystemAPI.GetComponent<NetworkId>(connectionEntity);
        var playerEntity = ecb.Instantiate(playerPrefab);
        ecb.SetComponent(playerEntity, new GhostOwner { NetworkId = ownerNetworkId.Value });

        ecb.SetComponent(playerEntity, LocalTransform.FromPosition(new float3(UnityEngine.Random.Range(-10, +10), 0, 0)));
        if (ownerNetworkId.Value == 1)
        {
            ecb.SetComponent(playerEntity, new ActorFaction { Value = Faction.PlayerA });
        }
        else if (ownerNetworkId.Value == 2)
        {
            ecb.SetComponent(playerEntity, new ActorFaction { Value = Faction.PlayerB });
        }

        ecb.SetName(playerEntity, playerName);
        ecb.SetComponent(playerEntity, new PlayerName { Name = playerName });

        var clientsMap = SystemAPI.GetSingletonBuffer<ClientsMap>();
        if (clientsMap.Length <= ownerNetworkId.Value)
            clientsMap.Resize(ownerNetworkId.Value + 1, NativeArrayOptions.ClearMemory);
        clientsMap.ElementAt(ownerNetworkId.Value).PlayerEntity = playerEntity;

        if (!SystemAPI.HasComponent<JoinedClient>(connectionEntity))
        {
            ecb.AddComponent(connectionEntity, new JoinedClient
            {
                PlayerEntity = playerEntity,
                PlayerName = playerName,
            });
        }

        ecb.AppendToBuffer(connectionEntity, new LinkedEntityGroup { Value = playerEntity });
        ecb.AddComponent(connectionEntity, new NetworkStreamInGame());
    }

    private void RefreshClientsMap(ref SystemState state, EntityCommandBuffer ecb, DynamicBuffer<ClientsMap> clientsMap, NativeArray<NetcodeConnectionEvent>.ReadOnly connectionEventsForTick)
    {
        foreach (var evt in connectionEventsForTick)
        {
            if (evt.State == ConnectionState.State.Connected)
            {
                var lengthNeeded = evt.Id.Value + 1;
                if (clientsMap.Length < lengthNeeded)
                {
                    clientsMap.Resize(lengthNeeded, NativeArrayOptions.ClearMemory);
                }

                clientsMap.ElementAt(evt.Id.Value).ConnectionEntity = evt.ConnectionEntity;
            }

            if (evt.State == ConnectionState.State.Disconnected)
            {
                var networkId = evt.Id.Value;
                _requestDisconnect = true;
                _disconnectedId = networkId;

                foreach (var (ghostOwner, entity) in SystemAPI.Query<RefRO<GhostOwner>>().WithEntityAccess())
                {
                    Debug.Log($"Ghost owner {ghostOwner.ValueRO.NetworkId} + checking network {networkId}");
                    if (ghostOwner.ValueRO.NetworkId == networkId)
                    {
                        
                        Debug.Log($"[Server] Found and destroying PlayerEntity {entity} for disconnected client {networkId}.");
                        ecb.DestroyEntity(entity);
                        break;
                    }
                }

                if (networkId < clientsMap.Length)
                    clientsMap.ElementAt(networkId) = default;
            }
        }

        for (var i = clientsMap.Length - 1; i >= 0; --i)
        {
            ref var map = ref clientsMap.ElementAt(i);
            if (map.OwnerNetworkId.Value == default)
            {
                break;
            }

            ref var dest = ref clientsMap.ElementAt(map.OwnerNetworkId.Value);
            Patch(map.PlayerEntity, ref dest.PlayerEntity);
            map = default;

            static void Patch(Entity possibleRemapValue, ref Entity destination)
            {
                if (possibleRemapValue != Entity.Null)
                {
                    destination = possibleRemapValue;
                }
            }
        }
    }

    [BurstCompile]
    public void OnDestroy(ref SystemState state)
    {
    }
}


/*using System;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Netcode;
using Unity.Transforms;
using UnityEngine;
using Random = Unity.Mathematics.Random;

[WorldSystemFilter(WorldSystemFilterFlags.ServerSimulation)]
[UpdateBefore(typeof(InitializeGameSystem))]
public partial struct ServerGameSystem : ISystem
{
    private ComponentLookup<JoinedClient> _joinedClientLookup;
    
    //[BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<NetworkStreamDriver>();
        state.RequireForUpdate<ClientsMap>();
        
        Entity randomEntity = state.EntityManager.CreateEntity(); uint seed = unchecked((uint)DateTime.UtcNow.Ticks);
        state.EntityManager.AddComponentData(randomEntity, new FixedRandom
        {
            Random = Random.CreateFromIndex(seed),
        });

        var mapSingleton = state.EntityManager.CreateSingletonBuffer<ClientsMap>();
        state.EntityManager.GetBuffer<ClientsMap>(mapSingleton).Add(default); //The server NetworkId is 0
        _joinedClientLookup = state.GetComponentLookup<JoinedClient>();
        
    }

    [BurstDiscard]
    public void OnUpdate(ref SystemState state)
    {
        _joinedClientLookup.Update(ref state);
        
        var ecb = SystemAPI.GetSingletonRW<BeginSimulationEntityCommandBufferSystem.Singleton>().ValueRW
            .CreateCommandBuffer(state.WorldUnmanaged);
        var clientsMap = SystemAPI.GetSingletonBuffer<ClientsMap>();
        
        if (clientsMap.Length == 3)
        {
            if(clientsMap[1].PlayerEntity != Entity.Null && clientsMap[2].PlayerEntity != Entity.Null)
            {
//                Debug.Log($"Client map at 2 now setting gameReady");
                var game = SystemAPI.GetSingletonEntity<GameStateTag>();
                SystemAPI.SetComponentEnabled<GameReadyTag>(game,true);
                return;
            }
        }
        
        var gameplayMapsEntity = SystemAPI.GetSingletonEntity<ClientsMap>();
        var connectionEventsForTick = SystemAPI.GetSingleton<NetworkStreamDriver>().ConnectionEventsForTick;
        RefreshClientsMap(ref state, ecb, clientsMap, connectionEventsForTick);

        if (!SystemAPI.TryGetSingleton(out Spawner spawner) && !SystemAPI.TryGetSingleton(out GameStateTag gameStateTag))
        {
            return;
        }
        
        HandleJoinRequests(ref state, gameplayMapsEntity, spawner.PlayerPrefab, ecb);
        
    }

    private void HandleJoinRequests(ref SystemState state, Entity gameplayMapsEntity, Entity spawnerPlayerPrefab, EntityCommandBuffer ecb)
    {
        foreach (var (request, rpcReceive, entity) in SystemAPI
                     .Query<RefRO<ClientJoinRequestRpc>, RefRW<ReceiveRpcCommandRequest>>().WithEntityAccess())
        {
            if (SystemAPI.HasComponent<NetworkId>(rpcReceive.ValueRW.SourceConnection) &&
                !SystemAPI.HasComponent<NetworkStreamInGame>(rpcReceive.ValueRW.SourceConnection))
            {
                SpawnPlayerCharacter(ref state, ecb, rpcReceive.ValueRW.SourceConnection, request.ValueRO.PlayerName);
            }
            ecb.DestroyEntity(entity);
        }
    }

    private void SpawnPlayerCharacter(ref SystemState state, EntityCommandBuffer ecb, Entity connectionEntity, FixedString64Bytes playerName)
    {
        var playerPrefab = SystemAPI.GetSingleton<Spawner>().PlayerPrefab;
        var ownerNetworkId = SystemAPI.GetComponent<NetworkId>(connectionEntity);
        var playerEntity = ecb.Instantiate(playerPrefab);
        ecb.SetComponent(playerEntity, new GhostOwner { NetworkId = ownerNetworkId.Value });
        
        ecb.SetComponent(playerEntity, LocalTransform.FromPosition(new float3(UnityEngine.Random.Range(-10,+10),0,0)));
        if (ownerNetworkId.Value == 1)
        {
            ecb.SetComponent(playerEntity, new ActorFaction{Value = Faction.PlayerA});
        }else if (ownerNetworkId.Value == 2)
        {
            ecb.SetComponent(playerEntity, new ActorFaction{Value = Faction.PlayerB});
        }
        
        ecb.SetName(playerEntity, playerName);
        ecb.SetComponent(playerEntity, new PlayerName{Name = playerName});
            // Update the clients map
        var clientsMap = SystemAPI.GetSingletonBuffer<ClientsMap>();
        clientsMap.ElementAt(ownerNetworkId.Value).PlayerEntity = playerEntity;

        if (!SystemAPI.HasComponent<JoinedClient>(connectionEntity))
        {
            // Update the connection's JoinedClient component with the new player entity
            ecb.AddComponent(connectionEntity, new JoinedClient
            {
                PlayerEntity = playerEntity, PlayerName = playerName,
            });
        }

        

        ecb.AppendToBuffer(connectionEntity, new LinkedEntityGroup { Value = playerEntity });
        ecb.AddComponent(connectionEntity, new NetworkStreamInGame());
    }

    private void RefreshClientsMap(ref SystemState state, EntityCommandBuffer ecb, DynamicBuffer<ClientsMap> clientsMap, NativeArray<NetcodeConnectionEvent>.ReadOnly connectionEventsForTick)
    {
        Debug.Log("refresh start");
        foreach (var evt in connectionEventsForTick)
        {
            Debug.Log("refresh loop  s");
            if (evt.State == ConnectionState.State.Connected)
            {
                
                Debug.Log("refresh connected state");
                var lenghtNeeded = evt.Id.Value + 1;
                if (clientsMap.Length < lenghtNeeded)
                {
                    clientsMap.Resize(lenghtNeeded, NativeArrayOptions.ClearMemory);
                }

                clientsMap.ElementAt(evt.Id.Value).ConnectionEntity = evt.ConnectionEntity;
            }

            if (evt.State == ConnectionState.State.Disconnected)
            {
                var networkId = evt.Id.Value;
                Debug.Log($"[Server] Client with NetworkId {networkId} has disconnected.");

                // Find and destroy the player character entity by querying for its GhostOwner.
                foreach (var (ghostOwner, entity) in SystemAPI.Query<RefRO<GhostOwner>>().WithEntityAccess())
                {
                    if (ghostOwner.ValueRO.NetworkId == networkId)
                    {
                        Debug.Log($"[Server] Found and destroying PlayerEntity {entity} for disconnected client {networkId}.");
                        ecb.DestroyEntity(entity);
                        break;
                    }
                }
                clientsMap.ElementAt(networkId) = default;
            }
        }
        // Entities created via ECB have temporary Entity IDs. Need to refresh this index lookup. So patch them.
        for (var i = clientsMap.Length - 1; i >= 0; --i)
        {
            ref var map = ref clientsMap.ElementAt(i);
            if (map.OwnerNetworkId.Value == default)
            {
                break;
            }

            ref var dest = ref clientsMap.ElementAt(map.OwnerNetworkId.Value);
            Patch(map.PlayerEntity, ref dest.PlayerEntity);
            map = default;

            static void Patch(Entity possibleRemapValue, ref Entity destination)
            {
                if (possibleRemapValue != Entity.Null)
                {
                    destination = possibleRemapValue;
                }
            }

            ;
        }
    }

    [BurstCompile]
    public void OnDestroy(ref SystemState state)
    {

    }
}*/

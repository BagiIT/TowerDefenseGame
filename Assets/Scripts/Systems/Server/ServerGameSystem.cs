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

    private NativeQueue<int> _disconnectedIds;
    
    private float _endTimer;
    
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

        _disconnectedIds = new NativeQueue<int>(Allocator.Persistent);
        _endTimer = 0f;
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
        
        CheckGameState(ref state, ecb);

        while (_disconnectedIds.TryDequeue(out int disconnectedId))
        {
            NetcodeConnectionBridge.RaiseClientDisconnected(disconnectedId);
        }
    }

    private void CheckGameState(
        ref SystemState state,
        EntityCommandBuffer ecb)
    {
        if (!SystemAPI.TryGetSingletonEntity<GameStateTag>(out var game))
            return;

        var match = SystemAPI.GetComponentRW<MatchState>(game);

        if (match.ValueRO.Phase == GamePhase.Ended)
        {
            _endTimer += SystemAPI.Time.DeltaTime;
            
            if (_endTimer >= match.ValueRO.ReturnToMenuSeconds)
            {
                match.ValueRW.Phase = GamePhase.Closing;

                foreach (var (_, connection) in
                         SystemAPI.Query<RefRO<NetworkStreamConnection>>()
                             .WithNone<NetworkStreamRequestDisconnect>()
                             .WithEntityAccess())
                {
                    ecb.AddComponent(connection, new NetworkStreamRequestDisconnect());
                }
            }

            return;
        }

        if (match.ValueRO.Phase != GamePhase.Playing || !SystemAPI.IsComponentEnabled<GameIsSimulatingTag>(game))
        {
            return;
        }

        bool anyPlayerDead = false;
        int winnerId = 0;

        foreach (var (health, owner) in
                 SystemAPI.Query<RefRO<Health>, RefRO<GhostOwner>>()
                     .WithAll<PlayerTag>())
        {
            if (health.ValueRO.IsDead)
                anyPlayerDead = true;
            else
                winnerId = owner.ValueRO.NetworkId;
        }

        if (!anyPlayerDead)
            return;

        

        match.ValueRW.Phase = GamePhase.Ended;
        match.ValueRW.WinningPlayerId = winnerId;
        _endTimer = 0f;

        SystemAPI.SetComponentEnabled<GameIsSimulatingTag>(game, false);

        Entity rpc = ecb.CreateEntity();
        ecb.AddComponent(rpc, new ServerWinnerAnounmentRpc
        {
            WinnerNetworkId = winnerId
        });
        ecb.AddComponent(rpc, new SendRpcCommandRequest
        {
            TargetConnection = Entity.Null
        });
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
        
        var match = SystemAPI.GetComponentRW<MatchState>(game);
        
        if (match.ValueRO.Phase == GamePhase.Ended || match.ValueRO.Phase == GamePhase.Closing)
        {
            return;
        }

        int players = 0;
        for (int i = 1; i < clientsMap.Length; i++)
            if (clientsMap[i].ConnectionEntity != Entity.Null)
                players++;

        if (players < 2)
        {
            SystemAPI.SetComponentEnabled<GameIsSimulatingTag>(game, false);
            SystemAPI.SetComponentEnabled<GameReadyTag>(game, false);

            match.ValueRW.Phase = GamePhase.Waiting;
            return;
        }

        SystemAPI.SetComponentEnabled<GameReadyTag>(game, true);
        if (SystemAPI.IsComponentEnabled<GameIsSimulatingTag>(game))
        {
            match.ValueRW.Phase = GamePhase.Playing;
        }
        
        
        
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
        Debug.Log("Server: Got name " + playerName);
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
                _disconnectedIds.Enqueue(networkId);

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
        if (_disconnectedIds.IsCreated)
            _disconnectedIds.Dispose();
    }
}
using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;

using Unity.Transforms;
using UnityEngine;
using Random = UnityEngine.Random;


[UpdateInGroup(typeof(BeginSimulationMainThreadGroup))]
[WorldSystemFilter(WorldSystemFilterFlags.ServerSimulation)]
partial struct InitializeGameSystem : ISystem
{
    //public uint _noneDeterministicSeed;
    //private EntityQuery _shipQuery;
    private float spawnDelay;
    private Unity.Mathematics.Random _random;
    private ComponentLookup<Unity.Netcode.NetworkId> networkIdFromEntity;
    
    //[BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<Config>();
        networkIdFromEntity = state.GetComponentLookup<Unity.Netcode.NetworkId>(true);
        spawnDelay = 0.1f;
        _random = Unity.Mathematics.Random.CreateFromIndex(12345u);
    }

    //[BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        if (SystemAPI.TryGetSingleton(out Config config))
        {
            if (!SystemAPI.TryGetSingletonEntity<GameStateTag>(out var GameState))
            {
                state.EntityManager.Instantiate(config.GameStatePrefab);
            }
            if (!SystemAPI.TryGetSingletonBuffer<VFXBulletRequestEntry>(out var bulletBuffer))
            {
                state.EntityManager.Instantiate(config.VFXManagerPrefab);
            }
            
            //create networkMapSingleton
            if (!SystemAPI.TryGetSingleton<SpatialDatabaseSingleton>(out var spatialDatabaseSingleton))
            {
                float3 simulationCubeHalfExtents = config.SimulationBoundsPadding;

                Entity runtimeResourcesEntity = state.EntityManager.CreateEntity();
                state.EntityManager.AddComponentData(runtimeResourcesEntity, new SpatialDatabaseSingleton());

                CreateTargetableSpatialDatabase(ref state, in config, simulationCubeHalfExtents);
            }
            
            if (!SystemAPI.TryGetSingletonEntity<WaveManager>(out var wavesingelton))
            {
                state.EntityManager.Instantiate(config.WaveManagerPrefab);
            }

            if(!config.MustInitializeGame)
                return;
            
            if (SystemAPI.TryGetSingletonEntity<GameStateTag>(out var stateEntity))
            {
                if (!SystemAPI.IsComponentEnabled<GameReadyTag>(stateEntity))
                {
                    return;
                }
            }
            config.MustInitializeGame = false;
            SystemAPI.SetSingleton(config);
            SystemAPI.SetComponentEnabled<GameIsSimulatingTag>(GameState, true);
            
            /*
            //spawn towers
            foreach (var spawner in SystemAPI.Query<RefRO<Spawner>>())
            {
                for (int i = 0; i < spawner.ValueRO.UnitSpawnNumber; i++)
                {
                    Entity enemy = state.EntityManager.Instantiate(spawner.ValueRO.UnitPrefab);
                    
                    var random = Random.Range(1, clientsMap.Length);
                    var target = clientsMap.ElementAt(random).PlayerEntity;
                    Debug.Log(random + " " + target);
                    var unit = state.EntityManager.GetComponentData<Unit>(enemy);

                    unit.TargetPlayerEntity = target;
                    state.EntityManager.SetComponentData(enemy, unit);
                    var faction = state.EntityManager.GetComponentData<ActorFaction>(target).Value;
                    state.EntityManager.SetComponentData(enemy,new ActorFaction
                    {
                        Value = faction
                    });
                    float3 spawnPosition;
                    if (faction == Faction.PlayerA)
                    {
                        spawnPosition = config.StartPositionA;
                    }
                    else
                    {
                        spawnPosition = config.StartPositionB;
                    }
                    spawnPosition += new float3(Random.Range(-2,2),0,Random.Range(-2,2));
                    state.EntityManager.SetComponentData(enemy, LocalTransform.FromPositionRotationScale(
                            spawnPosition, quaternion.identity, 1f));
                }
            }*/
        }
    }

    private void CreateTargetableSpatialDatabase(ref SystemState state, in Config config,
        float3 simulationCubeHalfExtents)
    {
        ref SpatialDatabaseSingleton spatialDatabaseSingleton = ref SystemAPI.GetSingletonRW<SpatialDatabaseSingleton>().ValueRW;
        spatialDatabaseSingleton.TargetableSpatialDatabase =
            state.EntityManager.Instantiate(config.SpatialDatabasePrefab);
        SpatialDatabase spatialDatabase =
            state.EntityManager.GetComponentData<SpatialDatabase>(spatialDatabaseSingleton.TargetableSpatialDatabase);
        DynamicBuffer<SpatialDatabaseCell> cellsBuffer =
            state.EntityManager.GetBuffer<SpatialDatabaseCell>(spatialDatabaseSingleton.TargetableSpatialDatabase);
        DynamicBuffer<SpatialDatabaseElement> elementsBuffer = 
            state.EntityManager.GetBuffer<SpatialDatabaseElement>(spatialDatabaseSingleton.TargetableSpatialDatabase);
        
        SpatialDatabase.Initialize(
            simulationCubeHalfExtents,
            config.SpatialDatabaseSubdivisions,
            config.EnemySpatialDatabaseCellCapacity,
            ref spatialDatabase,
            ref cellsBuffer,
            ref elementsBuffer);
        state.EntityManager.SetComponentData(spatialDatabaseSingleton.TargetableSpatialDatabase, spatialDatabase);
    }

    [BurstCompile]
    public void OnDestroy(ref SystemState state)
    {
        
    }
}

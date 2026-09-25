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
    private Unity.Mathematics.Random _random;
    private ComponentLookup<Unity.Netcode.NetworkId> networkIdFromEntity;
    
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<Config>();
        networkIdFromEntity = state.GetComponentLookup<Unity.Netcode.NetworkId>(true);
        
        _random = Unity.Mathematics.Random.CreateFromIndex(12345u);
    }

    //[BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        if (SystemAPI.TryGetSingleton(out Config config))
        {
            if(!config.MustInitializeGame)
                return;
            
            config.MustInitializeGame = false;
            SystemAPI.SetSingleton(config);

            var gameIsSimulating = SystemAPI.QueryBuilder().WithAll<GameIsSimulating>().Build();
            if(gameIsSimulating.CalculateEntityCount() > 0)
                return;
            
            state.EntityManager.Instantiate(config.GameStatePrefab);
            
            //spawn towers
            foreach (var spawner in SystemAPI.Query<RefRO<Spawner>>())
            {
                /*
                for (int i = 0; i < spawner.ValueRO.TowerSpawnNumber; i++)
                {
                    float2 direction = _random.NextFloat2Direction();
                    float distance = math.sqrt(_random.NextFloat()) * 3f;
                    float2 offset = direction * distance;

                    float3 spawnPosition = spawner.ValueRO.TowerSpawnPoint + new float3(offset.x, 0f, offset.y);
                    Entity tower = state.EntityManager.Instantiate(spawner.ValueRO.TowwerPrefab);
                    
                    state.EntityManager.SetComponentData(tower, LocalTransform.FromPositionRotationScale(
                        spawnPosition,
                        quaternion.identity,
                        1f));
                }*/

                for (int i = 0; i < spawner.ValueRO.UnitSpawnNumber; i++)
                {
                    float2 direction = _random.NextFloat2Direction();
                    float distance = math.sqrt(_random.NextFloat()) * 3f;
                    float2 offset = direction * distance;

                    float3 spawnPosition = spawner.ValueRO.UnitSpawnPoint + new float3(offset.x, 0f, offset.y);

                    Entity enemy = state.EntityManager.Instantiate(spawner.ValueRO.UnitPrefab);

                    state.EntityManager.SetComponentData(enemy, LocalTransform.FromPositionRotationScale(
                            spawnPosition,
                            quaternion.identity,
                            1f));
                }
            }

            if (!SystemAPI.TryGetSingletonBuffer<VFXBulletRequestEnty>(out var bulletBuffer))
            {
                state.EntityManager.Instantiate(config.VFXManagerPrefab);
            }
            
            //create networkMapSingleton
            
            
            
            float3 simulationCubeHalfExtents = config.SimulationBoundsPadding;
            
            Entity runtimeResourcesEntity = state.EntityManager.CreateEntity();
            state.EntityManager.AddComponentData(runtimeResourcesEntity, new SpatialDatabaseSingleton());
            
            CreateTargetableSpatialDatabase(ref state, in config,simulationCubeHalfExtents);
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

using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;
using Random = UnityEngine.Random;

[WorldSystemFilter(WorldSystemFilterFlags.ServerSimulation)]
[UpdateAfter(typeof(ServerGameSystem))]
partial struct ServerWaveManager : ISystem
{
    private float spawnTimer;
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<Config>();
        state.RequireForUpdate<WaveManager>();
        state.RequireForUpdate<GameReady>();
        state.RequireForUpdate<GameIsSimulating>();
        spawnTimer = 0f;
        
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        //Debug.Log("should not be running ");
        //wave stuff
        Entity waveManagerEntity = SystemAPI.GetSingletonEntity<WaveManager>();
        var wm = state.EntityManager.GetComponentDataRW<WaveManager>(waveManagerEntity);
        var activeWave = state.EntityManager.GetComponentDataRW<ActiveWaveData>(waveManagerEntity);

        Config config = SystemAPI.GetSingleton<Config>();
        
        
        if (!SystemAPI.TryGetSingleton<Spawner>(out var spawner))
        {
            return;
        }

        if (wm.ValueRO.WaveActive == 0)
        {
            //need to start a wave
            wm.ValueRW.CurrentWaveIndex++;
            activeWave.ValueRW.CurrentWaveEnemyCount = (int)(5 * wm.ValueRO.WaveScaleValue);
            activeWave.ValueRW.WaveSpawnFrequency = 0.2f;
            //calulate wave timers
            wm.ValueRW.CurrentWaveIndex = 2;

        }else if (wm.ValueRO.WaveActive == 1)
        {
            //wave active
            
            //do timer
            if (spawnTimer < activeWave.ValueRO.WaveSpawnFrequency)
            {
                spawnTimer += SystemAPI.Time.DeltaTime;
                return;
            }
            
            //has enemies left to spawn 
            if (activeWave.ValueRO.CurrentEnemySpawnedCount >= activeWave.ValueRO.CurrentWaveEnemyCount)
            {
                spawnTimer = 0f;
                return;
            }
            //should be able to spawn
            
            SpawnUnit(ref state, spawner, activeWave,config);
            
            //reset timer
            spawnTimer = 0f;
            
        }
    }

    [BurstCompile]
    public void OnDestroy(ref SystemState state)
    {
        
    }

    private void SpawnUnit(ref SystemState state, Spawner spawner, RefRW<ActiveWaveData> activeWave, /*DynamicBuffer<ClientsMap> clientsMap,*/ Config config)
    {
        var clientsMap = SystemAPI.GetSingletonBuffer<ClientsMap>();
        for (int i = 1; i < clientsMap.Length; i++)
        {
            
            Entity enemy = state.EntityManager.Instantiate(spawner.UnitPrefab);
            var target = clientsMap.ElementAt(i).PlayerEntity;
            var unit = state.EntityManager.GetComponentData<Unit>(enemy);

            unit.TargetPlayerEntity = target;
            state.EntityManager.SetComponentData(enemy, unit);
            var faction = state.EntityManager.GetComponentData<ActorFaction>(target).Value;
            state.EntityManager.SetComponentData(enemy, new ActorFaction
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

            spawnPosition += new float3(Random.Range(-2, 2), 0, Random.Range(-2, 2));
            state.EntityManager.SetComponentData(enemy, LocalTransform.FromPositionRotationScale(
                spawnPosition, quaternion.identity, 1f));
            activeWave.ValueRW.CurrentEnemySpawnedCount++;
            activeWave.ValueRW.CurrentWaveEnemyLeft++;
        }
    }
}

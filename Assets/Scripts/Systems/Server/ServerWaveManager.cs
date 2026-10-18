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
    private float waveDelayTimer;

    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<GameIsSimulating>();
        state.RequireForUpdate<GameReady>();
        state.RequireForUpdate<Config>();
        state.RequireForUpdate<WaveManager>();
        spawnTimer = 0f;
        waveDelayTimer = 0f;

    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        float dt = SystemAPI.Time.DeltaTime;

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
            wm.ValueRW.CurrentWaveIndex++;

            activeWave.ValueRW.CurrentWaveEnemyCount = (int)(5 * wm.ValueRO.WaveScaleValue);
            activeWave.ValueRW.WaveSpawnFrequency = 1.5f;
            activeWave.ValueRW.CurrentEnemySpawnedCount = 0;

            activeWave.ValueRW.PlayerAWaveEnemyCount = 0;
            activeWave.ValueRW.PlayerBWaveEnemyCount = 0;

            waveDelayTimer = 0f;
            spawnTimer = 0f;

            wm.ValueRW.WaveActive = 1;
        }

        //setup wave
        if (wm.ValueRO.WaveActive == 1)
        {
            waveDelayTimer += dt;
            if (waveDelayTimer < wm.ValueRO.WaveResetTime)
                return;

            waveDelayTimer = 0f;
            // Start wave
            wm.ValueRW.WaveActive = 2;
            return;
        }

        if (wm.ValueRO.WaveActive == 2)
        {
            if (activeWave.ValueRO.CurrentEnemySpawnedCount >= activeWave.ValueRO.CurrentWaveEnemyCount)
            {
                if (activeWave.ValueRO.PlayerAEnemyLeft <= 0 || activeWave.ValueRO.PlayerBEnemyLeft <= 0)
                {
                    wm.ValueRW.WaveActive = 0;
                }

                return;
            }

            // Spawn timer
            spawnTimer += dt;
            if (spawnTimer < activeWave.ValueRO.WaveSpawnFrequency)
                return;

            if (!SpawnUnit(ref state, spawner, activeWave, config))
                return;

            spawnTimer = 0f;
        }
    }

    [BurstCompile]
    public void OnDestroy(ref SystemState state)
    {

    }

    private bool SpawnUnit(ref SystemState state, Spawner spawner, RefRW<ActiveWaveData> activeWave, Config config)
    {
        var em = state.EntityManager;
        var clientsMap = SystemAPI.GetSingletonBuffer<ClientsMap>();

        if (clientsMap.Length < 3)
            return false;

        Entity player1 = clientsMap[1].PlayerEntity;
        Entity player2 = clientsMap[2].PlayerEntity;

        if (!em.Exists(player1) || !em.Exists(player2))
            return false;

        for (int i = 1; i <= 2; i++)
        {
            Entity target = i == 1 ? player1 : player2;
            var faction = em.GetComponentData<ActorFaction>(target).Value;

            Entity enemy = em.Instantiate(spawner.UnitPrefab);
            var unit = em.GetComponentData<Unit>(enemy);

            unit.TargetPlayerEntity = target;

            em.SetComponentData(enemy, unit);

            em.SetComponentData(enemy, new ActorFaction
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

            //spawnPosition += new float3(Random.Range(-2, 2), 0, Random.Range(-2, 2));

            em.SetComponentData(
                enemy,
                LocalTransform.FromPositionRotationScale(
                    spawnPosition,
                    quaternion.identity,
                    1f
                )
            );

            if (faction == Faction.PlayerA)
            {
                activeWave.ValueRW.PlayerAWaveEnemyCount++;
                activeWave.ValueRW.PlayerAEnemyLeft++;
            }
            else
            {
                activeWave.ValueRW.PlayerBWaveEnemyCount++;
                activeWave.ValueRW.PlayerBEnemyLeft++;
            }

            activeWave.ValueRW.CurrentWaveEnemyLeft++;
        }

        activeWave.ValueRW.CurrentEnemySpawnedCount++;

        return true;
    }

    //private void SpawnUnit(ref SystemState state, Spawner spawner, RefRW<ActiveWaveData> activeWave, /*DynamicBuffer<ClientsMap> clientsMap,*/ Config config)
    //{
    /*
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

        activeWave.ValueRW.CurrentWaveEnemyLeft++;
    }
    activeWave.ValueRW.CurrentEnemySpawnedCount++;
    */
}

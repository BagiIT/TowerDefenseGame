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
        state.RequireForUpdate<FixedRandom>();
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
            
            int waveOffset = math.max(0, wm.ValueRO.CurrentWaveIndex - 1);

            activeWave.ValueRW.CurrentWaveEnemyCount = wm.ValueRO.BaseEnemyCount + waveOffset * wm.ValueRO.ExtraEnemiesPerWave;
            
            float speedTier = waveOffset / math.max(1, wm.ValueRO.SpeedIncreasePerTier);

            float speedBonus = speedTier * wm.ValueRO.SpeedIncreasePerTier;

            wm.ValueRW.CurrentMinSpeed = wm.ValueRO.BaseMinSpeed + speedBonus;
            wm.ValueRW.CurrentMaxSpeed = wm.ValueRO.BaseMaxSpeed + speedBonus;

            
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

            if (!SpawnUnit(ref state, spawner,waveManagerEntity, config))
                return;

            spawnTimer = 0f;
        }
    }

    [BurstCompile]
    public void OnDestroy(ref SystemState state)
    {

    }

    private bool SpawnUnit(
        ref SystemState state,
        Spawner spawner,
        Entity waveManagerEntity,
        Config config)
    {
        var em = state.EntityManager;

        // Copy player entities before any structural changes.
        var clientsMap = SystemAPI.GetSingletonBuffer<ClientsMap>();

        if (clientsMap.Length < 3)
            return false;

        Entity player1 = clientsMap[1].PlayerEntity;
        Entity player2 = clientsMap[2].PlayerEntity;

        if (!em.Exists(player1) || !em.Exists(player2))
            return false;

        // Read before Instantiate() makes any structural changes.
        var wave = em.GetComponentData<WaveManager>(waveManagerEntity);
        var randomData = SystemAPI.GetSingleton<FixedRandom>();

        float speedMultiplier = randomData.Random.NextFloat(
            wave.CurrentMinSpeed,
            wave.CurrentMaxSpeed);

        SystemAPI.SetSingleton(randomData);

        int spawnedA = 0;
        int spawnedB = 0;

        for (int i = 0; i < 2; i++)
        {
            Entity target = i == 0 ? player1 : player2;
            var faction = em.GetComponentData<ActorFaction>(target).Value;

            Entity enemy = em.Instantiate(spawner.UnitPrefab);

            var unit = em.GetComponentData<Unit>(enemy);
            unit.TargetPlayerEntity = target;
            unit.MaxSpeedMultiplier = speedMultiplier;
            em.SetComponentData(enemy, unit);

            em.SetComponentData(enemy, new ActorFaction
            {
                Value = faction
            });

            float3 position = faction == Faction.PlayerA
                ? config.StartPositionA
                : config.StartPositionB;

            em.SetComponentData(
                enemy,
                LocalTransform.FromPositionRotationScale(
                    position,
                    quaternion.identity,
                    1f));

            if (faction == Faction.PlayerA)
                spawnedA++;
            else
                spawnedB++;
        }

        // Reacquire after structural changes from Instantiate().
        var activeWave =
            em.GetComponentDataRW<ActiveWaveData>(waveManagerEntity);

        activeWave.ValueRW.PlayerAWaveEnemyCount += spawnedA;
        activeWave.ValueRW.PlayerAEnemyLeft += spawnedA;

        activeWave.ValueRW.PlayerBWaveEnemyCount += spawnedB;
        activeWave.ValueRW.PlayerBEnemyLeft += spawnedB;

        activeWave.ValueRW.CurrentWaveEnemyLeft += spawnedA + spawnedB;
        activeWave.ValueRW.CurrentEnemySpawnedCount++;

        return true;
    }
}

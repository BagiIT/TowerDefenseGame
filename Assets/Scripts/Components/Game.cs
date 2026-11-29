using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Netcode;

public enum GamePhase : byte
{
    Waiting,
    Playing,
    Ended,
    Closing
}

public struct SpatialDatabaseSingleton : IComponentData
{
    public Entity TargetableSpatialDatabase;
}

public struct BuildCatalogEntry : IBufferElementData
{
    public int BuildingId;
    public Entity Prefab;
    public Entity PrefabHologram;
    public byte IsUnlocked;
}
[InternalBufferCapacity(64)]
public struct VFXBulletRequestEntry : IBufferElementData
{
    [GhostField] public float3 Start;
    [GhostField] public float3 End;
    [GhostField] public float3 Colour;
}
[InternalBufferCapacity(64)]
public struct VFXExplosionRequestEntry : IBufferElementData
{
    [GhostField] public float3 Position;
    [GhostField] public float Scale;
}

[InternalBufferCapacity(64)]
public struct VFXElectricalRequestEntry : IBufferElementData
{
    [GhostField] public float3 Position;
    [GhostField] public float Scale;
}



public struct WaveManager : IComponentData
{
    [GhostField] public int CurrentWaveIndex;

    public int BaseEnemyCount;
    public int ExtraEnemiesPerWave;
    
    public int SpeedIncreaseEveryWave;
    public float BaseMinSpeed;
    public float BaseMaxSpeed;
    public float SpeedIncreasePerTier;

    public float CurrentMinSpeed;
    public float CurrentMaxSpeed;
    
    public byte WaveActive;

    public float WaveScaleValue;
    public float WaveResetTime;
}

public struct ActiveWaveData : IComponentData
{
    public int PlayerAWaveEnemyCount;
    public int PlayerAEnemyLeft;

    public int PlayerBWaveEnemyCount;
    public int PlayerBEnemyLeft;
    
    public int CurrentEnemySpawnedCount;
    public int CurrentWaveEnemyCount; //To spawn in whole wave
    public int CurrentWaveEnemyLeft; //Left alive //active amount
    
    public float WaveSpawnFrequency;
}

public struct MatchState : IComponentData
{
    [GhostField] public GamePhase Phase;

    [GhostField] public int WinningPlayerId;
    [GhostField] public float ReturnToMenuSeconds;
}



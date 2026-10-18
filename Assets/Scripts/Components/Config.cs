
using Unity.Entities;
using Unity.Mathematics;
using Unity.Netcode;


[GhostComponent]
[GhostEnabledBit]
public struct GameIsSimulatingTag : IComponentData, IEnableableComponent {}
[GhostComponent]
[GhostEnabledBit]
public struct GameReadyTag : IComponentData, IEnableableComponent{}

public struct GameReady : IComponentData{}
public struct GameIsSimulating : IComponentData{}

public struct GameStateTag : IComponentData{}

public struct Config :IComponentData
{
    public Entity GameStatePrefab;
    public Entity VFXManagerPrefab;
    public Entity WaveManagerPrefab;
    
    public Entity SpatialDatabasePrefab;
    public bool BuildSpatialDatabaseParallel;
    public float3 SimulationBoundsPadding;
    public int SpatialDatabaseSubdivisions;
    public int EnemySpatialDatabaseCellCapacity;
    
    public bool AutoInitializeGame;
    public bool MustInitializeGame;

    public int GridCellSize;

    public float3 StartPositionA;
    public float3 StartPositionB;
    
    public uint BuildSurfaceLayers;
    public uint RemoveHoverLayers;
    public uint MouseHoverLayers;
}

public struct SimulationRate : IComponentData
{
    public bool UseFixedRate;
    public float FixedTimeStep;
    public float TimeScale;
    public bool Update;
}
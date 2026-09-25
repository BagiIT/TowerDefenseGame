
using Unity.Entities;
using Unity.Mathematics;


[Unity.Netcode.GhostComponent]
[Unity.Netcode.GhostEnabledBit]
public struct GameIsSimulating : IComponentData, IEnableableComponent
{
    
}
public struct Config :IComponentData
{
    public Entity GameStatePrefab;
    public Entity VFXManagerPrefab;
    
    public Entity SpatialDatabasePrefab;
    public bool BuildSpatialDatabaseParallel;
    public float3 SimulationBoundsPadding;
    public int SpatialDatabaseSubdivisions;
    public int EnemySpatialDatabaseCellCapacity;
    
    public bool AutoInitializeGame;
    public bool MustInitializeGame;

    public int GridCellSize;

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
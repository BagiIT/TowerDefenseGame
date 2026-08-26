
using Unity.Entities;
using Unity.Mathematics;

public struct GameIsSimulating : IComponentData
{
    
}
public struct Config :IComponentData
{
    public Entity SpatialDatabasePrefab;
    public bool BuildSpatialDatabaseParallel;
    public float3 SimulationBoundsPadding;
    public int SpatialDatabaseSubdivisions;
    public int EnemySpatialDatabaseCellCapacity;
    
    public bool AutoInitializeGame;
    public bool MustInitializeGame;

    public int GridCellSize;

    public uint MouseHoverLayers;
}

public struct SimulationRate : IComponentData
{
    public bool UseFixedRate;
    public float FixedTimeStep;
    public float TimeScale;
    public bool Update;
}
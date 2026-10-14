using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

class GameConfigAuthoring : MonoBehaviour
{
    public GameObject SpatialDatabasePrefab;
    public GameObject GameStatePrefab;
    public GameObject VFXManagerLink;
    public GameObject WaveManagerPrefab;

    [Header("TempSpawnPointsForSide")] 
    public Transform StartA;
    public Transform StartB;
    
    [Header("General")] 
    public bool AutoInitializeGame = true;
    public bool UseFixedSimulationDeltaTime = true;
    public float FixedDeltaTime = 0.0333333f;
    
    [Header("Acceleration Structures")] 
    public bool BuildSpatialDatabaseParallel = true;
    public float3 SimulationBoundsPadding;
    public int SpatialDatabaseSubdivisions = 5;
    public int EnemySpatialDatabaseCellCapacity = 256;
    
    [Header("Grid Config")]
    public int GridCellSize;

    [Header("Layers")] 
    public LayerMask BuildSurfaceLayerMask;
    public LayerMask RemoveHoverLayerMask;
    public LayerMask MouseHoverLayerMask;
}

class GameConfigAuthoringBaker : Baker<GameConfigAuthoring>
{
    public override void Bake(GameConfigAuthoring authoring)
    {
        Entity entity = GetEntity(TransformUsageFlags.None);
        AddComponent(entity, new Config
        {
            SpatialDatabasePrefab = GetEntity(authoring.SpatialDatabasePrefab,TransformUsageFlags.None),
            GameStatePrefab =  GetEntity(authoring.GameStatePrefab,TransformUsageFlags.None),
            VFXManagerPrefab = GetEntity(authoring.VFXManagerLink,TransformUsageFlags.None),
            WaveManagerPrefab = GetEntity(authoring.WaveManagerPrefab,TransformUsageFlags.None),
            
            SimulationBoundsPadding = authoring.SimulationBoundsPadding,
            SpatialDatabaseSubdivisions = authoring.SpatialDatabaseSubdivisions,
            EnemySpatialDatabaseCellCapacity = authoring.EnemySpatialDatabaseCellCapacity,
            
            AutoInitializeGame = authoring.AutoInitializeGame,
            MustInitializeGame = authoring.AutoInitializeGame,
            
            GridCellSize = authoring.GridCellSize,
            
            StartPositionA = authoring.StartA.position,
            StartPositionB =  authoring.StartB.position,
            
            BuildSurfaceLayers = GameUtil.BakeLayerMask(authoring.BuildSurfaceLayerMask),
            MouseHoverLayers = GameUtil.BakeLayerMask(authoring.MouseHoverLayerMask),
            RemoveHoverLayers = GameUtil.BakeLayerMask(authoring.RemoveHoverLayerMask),
        });
        
        AddComponent(entity,new SimulationRate
        {
            UseFixedRate = authoring.UseFixedSimulationDeltaTime,
            FixedTimeStep = authoring.FixedDeltaTime,
            TimeScale = 1f,
            Update = true
        });
    }
}

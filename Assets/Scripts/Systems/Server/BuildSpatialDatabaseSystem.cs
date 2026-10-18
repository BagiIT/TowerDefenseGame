using Unity.Burst;
using Unity.Burst.Intrinsics;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Entities;
using Unity.Jobs;
using Unity.Jobs.LowLevel.Unsafe;
using Unity.Mathematics;
using Unity.Transforms;
using Unity.VisualScripting;


[BurstCompile]
[UpdateInGroup(typeof(BuildSpatialDatabaseGroup))]
[WorldSystemFilter(WorldSystemFilterFlags.ServerSimulation)]
partial struct BuildSpatialDatabaseSystem : ISystem
{
    private EntityQuery _spatialDatabaseQuery;
    
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        _spatialDatabaseQuery = SystemAPI.QueryBuilder().WithAll<SpatialDatabase, SpatialDatabaseCell, SpatialDatabaseElement>().Build();
        state.RequireForUpdate<Config>();
        state.RequireForUpdate<GameIsSimulating>();
        state.RequireForUpdate<SpatialDatabaseSingleton>();
        state.RequireForUpdate(_spatialDatabaseQuery);
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        SpatialDatabaseSingleton spatialDatabaseSingleton = SystemAPI.GetSingleton<SpatialDatabaseSingleton>();

        BuildSpatialDatabaseParallelJob buildJob = new BuildSpatialDatabaseParallelJob
        {
            CachedSpatialDatabase = new CachedSpatialDatabaseUnsafeParallel
            {
                SpatialDatabaseEntity = spatialDatabaseSingleton.TargetableSpatialDatabase,
                SpatialDatabaseLookup = SystemAPI.GetComponentLookup<SpatialDatabase>(false),
                CellsBufferLookup = SystemAPI.GetBufferLookup<SpatialDatabaseCell>(false),
                ElementsBufferLookup = SystemAPI.GetBufferLookup<SpatialDatabaseElement>(false)
            }
        };
        state.Dependency = buildJob.ScheduleParallel(state.Dependency);
        
        int workersCountForSort = math.max(1, JobsUtility.JobWorkerCount - 1);
        SortSpatialDatabaseParallelJob sortElementtsJob = new SortSpatialDatabaseParallelJob
        {
            CellsIterationStride = workersCountForSort,
            CachedSpatialDatabase = new CachedSpatialDatabaseUnsafeParallel
            {
                SpatialDatabaseEntity = spatialDatabaseSingleton.TargetableSpatialDatabase,
                SpatialDatabaseLookup = SystemAPI.GetComponentLookup<SpatialDatabase>(false),
                CellsBufferLookup = SystemAPI.GetBufferLookup<SpatialDatabaseCell>(false),
                ElementsBufferLookup = SystemAPI.GetBufferLookup<SpatialDatabaseElement>(false)
            },
        };
        state.Dependency = sortElementtsJob.Schedule(workersCountForSort,1 ,state.Dependency);
    }

    [BurstCompile]
    public void OnDestroy(ref SystemState state)
    {
        
    }
    
    [WithAll(typeof(Targetable))]
    [BurstCompile(FloatPrecision.High,FloatMode.Deterministic)]
    public partial struct BuildSpatialDatabaseParallelJob : IJobEntity, IJobEntityChunkBeginEnd
    {
        public CachedSpatialDatabaseUnsafeParallel CachedSpatialDatabase;

        public void Execute(Entity entity, in LocalToWorld ltw, in ActorType actorType, in ActorFaction actorFaction)
        {
            SpatialDatabaseElement element = new SpatialDatabaseElement
            {
                Entity = entity,
                Position = ltw.Position,
                Type = actorType.Type,
                Team =  (byte)actorFaction.Value,
            };
            
            SpatialDatabase.AddToDataBaseParallel(in CachedSpatialDatabase._SpatialDatabase,
                ref CachedSpatialDatabase._SpatialDatabaseCells,
                ref CachedSpatialDatabase._SpatialDatabaseElements,
                element);
        }
        
        public bool OnChunkBegin(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in v128 chunkEnabledMask)
        {
            CachedSpatialDatabase.CacheData();
            return true;
        }

        public void OnChunkEnd(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in v128 chunkEnabledMask,
            bool chunkWasExecuted)
        {
        }
    }
    
    [BurstCompile(FloatPrecision.High, FloatMode.Deterministic)]
    public unsafe struct SortSpatialDatabaseParallelJob : IJobParallelFor
    {
        public int CellsIterationStride;
        public CachedSpatialDatabaseUnsafeParallel CachedSpatialDatabase;
        public void Execute(int index)
        {
            CachedSpatialDatabase.CacheData();
            UnsafeList<SpatialDatabaseCell> cells = CachedSpatialDatabase._SpatialDatabaseCells;
            UnsafeList<SpatialDatabaseElement> elements = CachedSpatialDatabase._SpatialDatabaseElements;

            for (int i = index; i < cells.Length; i += CellsIterationStride)
            {
                SpatialDatabaseCell cell = cells[i];
                int excessCount = cell.GetExcessElementsCount();
                if (excessCount > 0)
                {
                    cell.UncappedElementsCount = -cell.UncappedElementsCount;
                    cells[i] = cell;
                }
                else
                {
                    int trueElementsCount = cell.GetValidElementsCount();
                    if (trueElementsCount > 0)
                    {
                        UnsafeList<SpatialDatabaseElement> elementsSubList =
                            new UnsafeList<SpatialDatabaseElement>(elements.Ptr + (long)cell.StartIndex,
                                trueElementsCount);
                        
                        elementsSubList.Sort();
                    }
                }
            }
        }
    }
}

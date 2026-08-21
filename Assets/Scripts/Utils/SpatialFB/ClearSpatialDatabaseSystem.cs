using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using UnityEngine.Tilemaps;


[BurstCompile]
[UpdateInGroup(typeof(BuildSpatialDatabaseGroup), OrderFirst = true)]
public unsafe partial struct ClearSpatialDatabaseSystem : ISystem
{

    private EntityQuery _spatialDatabaseQuery;

    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<GameIsSimulating>();
        state.RequireForUpdate<Config>();
        _spatialDatabaseQuery = SystemAPI.QueryBuilder().WithAll<SpatialDatabase, SpatialDatabaseCell, SpatialDatabaseElement>().Build();
    }

    [BurstCompile(FloatPrecision.High, floatMode: FloatMode.Deterministic)]
    public void OnUpdate(ref SystemState state)
    {
        if (_spatialDatabaseQuery.CalculateEntityCount() > 0)
        {
            BufferLookup<SpatialDatabaseCell> cellsBufferLookup = SystemAPI.GetBufferLookup<SpatialDatabaseCell>(false);
            BufferLookup<SpatialDatabaseElement> elementsBufferLookup = SystemAPI.GetBufferLookup<SpatialDatabaseElement>(false);            
            NativeArray<Entity> spatialDatabaseEntities = _spatialDatabaseQuery.ToEntityArray(Allocator.TempJob);

            ClearSpatialDatabaseJob clearJob = new ClearSpatialDatabaseJob
            {
                SpatialDatabaseEntities = spatialDatabaseEntities,
                CellsBufferLookup = cellsBufferLookup,
                ElementsBufferLookup = elementsBufferLookup
            };
            
            state.Dependency = clearJob.ScheduleParallel(spatialDatabaseEntities.Length, 1,state.Dependency);
            
            spatialDatabaseEntities.Dispose(state.Dependency);
        }
    }

    [BurstCompile(FloatPrecision.High, FloatMode.Deterministic)]
    public struct ClearSpatialDatabaseJob : IJobFor
    {
        [ReadOnly]
        public NativeArray<Entity> SpatialDatabaseEntities;

        [NativeDisableParallelForRestriction]
        public BufferLookup<SpatialDatabaseCell> CellsBufferLookup;

        [NativeDisableParallelForRestriction]
        public BufferLookup<SpatialDatabaseElement> ElementsBufferLookup;

        public void Execute(int index)
        {
            Entity entity = SpatialDatabaseEntities[index];

            if (CellsBufferLookup.TryGetBuffer(entity, out DynamicBuffer<SpatialDatabaseCell> cellsBuffer) && ElementsBufferLookup.TryGetBuffer(entity, out DynamicBuffer<SpatialDatabaseElement> elementsBuffer))
            {
                SpatialDatabase.ClearAndResize(ref cellsBuffer, ref elementsBuffer);
            }
        }
    }
}

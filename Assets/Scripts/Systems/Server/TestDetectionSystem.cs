using System.Linq;
using Unity.Burst;
using Unity.Burst.Intrinsics;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using Unity.VisualScripting;
using UnityEngine;

[WorldSystemFilter(WorldSystemFilterFlags.ServerSimulation)]
[BurstCompile(FloatPrecision.High, FloatMode.Deterministic)]
[UpdateAfter(typeof(BuildSpatialDatabaseGroup))]
[UpdateBefore(typeof(TransformSystemGroup))]
[UpdateBefore(typeof(DeathSystem))]
[UpdateBefore(typeof(FinishInitializeSystem))]
partial struct TestDetectionSystem : ISystem
{
    private EntityQuery _spatialDatabasesQuery;

    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<GameIsSimulating>();
        _spatialDatabasesQuery = SystemAPI.QueryBuilder()
            .WithAll<SpatialDatabase, SpatialDatabaseCell, SpatialDatabaseElement>().Build();
        state.RequireForUpdate<Config>();
        state.RequireForUpdate<SpatialDatabaseSingleton>();
        state.RequireForUpdate(_spatialDatabasesQuery);
        state.RequireForUpdate<BeginSimulationEntityCommandBufferSystem.Singleton>();
    }

    [BurstCompile(FloatPrecision.High, FloatMode.Deterministic)]
    public void OnUpdate(ref SystemState state)
    {
        Config config = SystemAPI.GetSingleton<Config>();
        SpatialDatabaseSingleton spatialDatabaseSingleton = SystemAPI.GetSingleton<SpatialDatabaseSingleton>();

        TestDetectionJob detectionJob = new TestDetectionJob
        {
            DeltaTime = SystemAPI.Time.DeltaTime,
            LocalToWorldLookup = SystemAPI.GetComponentLookup<LocalToWorld>(true),
            HealthLookup = SystemAPI.GetComponentLookup<Health>(true),
            CachedSpatialDatabase = new CachedSpatialDatabaseRO
            {
                SpatialDatabaseEntity = spatialDatabaseSingleton.TargetableSpatialDatabase,
                SpatialDatabaseLookup = SystemAPI.GetComponentLookup<SpatialDatabase>(true),
                CellsBufferLookup = SystemAPI.GetBufferLookup<SpatialDatabaseCell>(true),
                ElementsBufferLookup = SystemAPI.GetBufferLookup<SpatialDatabaseElement>(true),
            },
        };
        state.Dependency = detectionJob.ScheduleParallel(state.Dependency);
    }

    [BurstCompile]
    public void OnDestroy(ref SystemState state)
    {
    }


    [BurstCompile(FloatPrecision.High, FloatMode.Deterministic)]
    [WithOptions(EntityQueryOptions.IgnoreComponentEnabledState)]
    [WithAbsent(typeof(Hologram))]
    public partial struct TestDetectionJob : IJobEntity, IJobEntityChunkBeginEnd
    {
        public float DeltaTime;
        public CachedSpatialDatabaseRO CachedSpatialDatabase;
        [ReadOnly] public ComponentLookup<LocalToWorld> LocalToWorldLookup;
        [ReadOnly] public ComponentLookup<Health> HealthLookup;

        public void Execute(Entity entity,
            in LocalTransform transform,
            in ActorType type,
            ref TargetDetection targetDetection,
            ref ActorFaction towerFaction,
            EnabledRefRW<ExecuteAttack> attack,
            in Tower tower,
            ref AttackCooldown attackCooldown,
            ref AttackRange attackRange)
        {
            TowerData data = tower.TowerData.Value;

            // Attack cooldown always counts down.
            targetDetection.DetectionTimer = math.max(0f, targetDetection.DetectionTimer-DeltaTime);
            attackCooldown.AttackTimer = math.max(0f,attackCooldown.AttackTimer - DeltaTime);
            if (targetDetection.SelectionType == UnitSelectionType.AllInRange)
            {
                targetDetection.CurrentTarget = Entity.Null;
                if (attackCooldown.AttackTimer <= 0f)
                {
                    attack.ValueRW = true;
                    attackCooldown.AttackTimer = data.AttackDelay;
                }
                return;
            }
            if (targetDetection.DetectionTimer <= 0f)
            {
                UnitQueryCollector collector = new UnitQueryCollector(querierEntity: entity, querierPosition:transform.Position,querierTeam: (byte)towerFaction.Value,
                    detectionRange:attackRange.Range, unitSelectionType: (byte)targetDetection.SelectionType, healthLookup:HealthLookup);

                SpatialDatabase.QueryAABBCellProximityOrder(
                    in CachedSpatialDatabase._SpatialDatabase,
                    in CachedSpatialDatabase._SpatialDatabaseCells,
                    in CachedSpatialDatabase._SpatialDatabaseElements,
                    transform.Position,
                    new float3(attackRange.Range),
                    ref collector);
                
                targetDetection.CurrentTarget = collector.ClosestEnemy.Entity;
                targetDetection.DetectionTimer = data.DetectionInterval;
            }

            if (targetDetection.CurrentTarget != Entity.Null && attackCooldown.AttackTimer <= 0f)
            {
                attack.ValueRW = true;
                attackCooldown.AttackTimer = data.AttackDelay;
            }
        }

        public bool OnChunkBegin(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask,
            in v128 chunkEnabledMask)
        {
            CachedSpatialDatabase.CacheData();
            return true;
        }

        public void OnChunkEnd(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask,
            in v128 chunkEnabledMask,
            bool chunkWasExecuted)
        {
        }
    }
}
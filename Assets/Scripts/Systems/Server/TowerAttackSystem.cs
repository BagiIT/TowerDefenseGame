using System.Net.Mail;
using Unity.Burst;
using Unity.Burst.Intrinsics;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Netcode;
using Unity.Transforms;
using Unity.VisualScripting;
using UnityEngine;

[UpdateAfter(typeof(TestDetectionSystem))]
[UpdateBefore(typeof(DeathSystem))]
[WorldSystemFilter(WorldSystemFilterFlags.ServerSimulation)]
partial struct TowerAttackSystem : ISystem
{
    private EntityQuery _spatialDatabasesQuery;
    
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<GameIsSimulating>();
        
        _spatialDatabasesQuery = SystemAPI.QueryBuilder()
            .WithAll<SpatialDatabase, SpatialDatabaseCell, SpatialDatabaseElement>().Build();
        state.RequireForUpdate<SpatialDatabaseSingleton>();
        state.RequireForUpdate(_spatialDatabasesQuery);
        
        state.RequireForUpdate<VFXBulletRequestEntry>();
        state.RequireForUpdate<EndSimulationEntityCommandBufferSystem.Singleton>();
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        SpatialDatabaseSingleton spatialDatabaseSingleton = SystemAPI.GetSingleton<SpatialDatabaseSingleton>();
        var vfxBulletSingletonBuffer = SystemAPI.GetSingletonBuffer<VFXBulletRequestEntry>();
        vfxBulletSingletonBuffer.Clear();
        var ecb = SystemAPI.GetSingleton<EndSimulationEntityCommandBufferSystem.Singleton>().CreateCommandBuffer(state.WorldUnmanaged);
        var projectileJob = new ProjectileTowerAttackJob
        {
            DeltaTime = SystemAPI.Time.DeltaTime,
            Manager = vfxBulletSingletonBuffer,
            LocalToWorldLookup = SystemAPI.GetComponentLookup<LocalTransform>(true),
            HealthLookup =  SystemAPI.GetComponentLookup<Health>(false),
            ECB = ecb
        };
        
        var vfxElectricalSingletonBuffer = SystemAPI.GetSingletonBuffer<VFXElectricalRequestEntry>();
        vfxBulletSingletonBuffer.Clear();
        var aoeJob = new AoeTowerAttackJob
        {
            Manager = vfxElectricalSingletonBuffer,
            CachedSpatialDatabase = new CachedSpatialDatabaseRO
            {
                SpatialDatabaseEntity = spatialDatabaseSingleton.TargetableSpatialDatabase,
                SpatialDatabaseLookup = SystemAPI.GetComponentLookup<SpatialDatabase>(true),
                CellsBufferLookup = SystemAPI.GetBufferLookup<SpatialDatabaseCell>(true),
                ElementsBufferLookup = SystemAPI.GetBufferLookup<SpatialDatabaseElement>(true),
            },
            HealthLookup = SystemAPI.GetComponentLookup<Health>(),
            ECB = ecb
        };
        var projectileHandle = projectileJob.Schedule(state.Dependency);
        state.Dependency = aoeJob.Schedule(projectileHandle);
    }

    [BurstCompile]
    public void OnDestroy(ref SystemState state)
    {
        
    }
    
    [BurstCompile(FloatPrecision.High,FloatMode.Deterministic)]
    [WithAll(typeof(ExecuteAttack))]
    public partial struct AoeTowerAttackJob : IJobEntity, IJobEntityChunkBeginEnd
    {
        public DynamicBuffer<VFXElectricalRequestEntry> Manager;
        public CachedSpatialDatabaseRO CachedSpatialDatabase;
        public ComponentLookup<Health> HealthLookup;
        public EntityCommandBuffer ECB;
        
        private void Execute(
            [ChunkIndexInQuery] int sortKey, 
            Entity towerEntity, 
            in LocalTransform spawnPoint, 
            in Tower tower,
            in TargetDetection detection,
            in AOE_Attack AoeAttack,
            in AttackRange attackRange,
            in GhostOwner networkId,
            in ActorFaction towerFaction,
            EnabledRefRW<ExecuteAttack> executeAttack)
        {
            TowerData towerData = tower.TowerData.Value;
            executeAttack.ValueRW = false;

            if (detection.CurrentTarget != Entity.Null)
            {
                var collector = new AoeQueryCollector(towerEntity, spawnPoint.Position, (byte)towerFaction.Value,
                    attackRange.Range);
                SpatialDatabase.QueryAABBCellProximityOrder(
                    in CachedSpatialDatabase._SpatialDatabase,
                    in CachedSpatialDatabase._SpatialDatabaseCells,
                    in CachedSpatialDatabase._SpatialDatabaseElements,
                    spawnPoint.Position,
                    new float3(attackRange.Range),
                    ref collector);
                
                
                for (int i = 0; i < collector.EnemiesInRange.Length; i++)
                {
                    //apply damage to entity 
                    Entity unti =  collector.EnemiesInRange[i];
                    var targetHealth = HealthLookup[unti];
                    float damage = towerData.AttackDamage * AoeAttack.DamageMultiplier;
                    targetHealth.CurrentHealth = math.clamp(targetHealth.CurrentHealth - damage, 0f, targetHealth.MaxHealth);
                    targetHealth.LastDeltDamageBy = networkId.NetworkId;
                    HealthLookup[unti] = targetHealth;
                }
                
                
                //do the vfx request
                Manager.Add(new VFXElectricalRequestEntry()
                {
                    Position = spawnPoint.Position,
                    Scale = attackRange.Range
                });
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
    
    
    [BurstCompile(FloatPrecision.High,FloatMode.Deterministic)]
    [WithAll(typeof(ExecuteAttack))]
    public partial struct ProjectileTowerAttackJob : IJobEntity
    {
        public float DeltaTime;
        [ReadOnly]
        public ComponentLookup<LocalTransform> LocalToWorldLookup;
        
        public DynamicBuffer<VFXBulletRequestEntry> Manager;
        
        public ComponentLookup<Health> HealthLookup;
        public EntityCommandBuffer ECB;
        public void Execute(
            [ChunkIndexInQuery] int sortKey, 
            Entity towerEntity, 
            in LocalTransform spawnPoint, 
            in Tower tower,
            in TargetDetection detection,
            in DirectAttack pattack,
            in GhostOwner networkId,
            EnabledRefRW<ExecuteAttack> executeAttack)
        {
            if (!LocalToWorldLookup.TryGetComponent(detection.CurrentTarget, out LocalTransform targetTransform))
            {
                return;
            }
            
            TowerData towerData = tower.TowerData.Value;
            executeAttack.ValueRW = false;

            if (detection.CurrentTarget != Entity.Null &&
                HealthLookup.TryGetComponent(detection.CurrentTarget, out Health targetHealth))
            {

                Manager.Add(new VFXBulletRequestEntry()
                {
                    Start = spawnPoint.Position + math.up(),
                    End = targetTransform.Position+ math.up() + (targetTransform.Forward() * 0.2f),
                    Colour = new Vector3(120,120,0)
                });
                
                
                float damage = towerData.AttackDamage * pattack.DamageMultiplier;
                targetHealth.CurrentHealth = math.clamp(targetHealth.CurrentHealth - damage, 0f, targetHealth.MaxHealth);
                targetHealth.LastDeltDamageBy = networkId.NetworkId;
                HealthLookup[detection.CurrentTarget] = targetHealth;
            }
        }
    }
}




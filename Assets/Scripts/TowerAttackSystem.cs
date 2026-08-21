using System.Net.Mail;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using Unity.VisualScripting;
using UnityEngine;

[UpdateAfter(typeof(TestDetectionSystem))]
[UpdateBefore(typeof(DeathSystem))]
partial struct TowerAttackSystem : ISystem
{
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<EndSimulationEntityCommandBufferSystem.Singleton>();
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        var ecb = SystemAPI.GetSingleton<EndSimulationEntityCommandBufferSystem.Singleton>().CreateCommandBuffer(state.WorldUnmanaged);
        var projectileJob = new ProjectileTowerAttackJob
        {
            DeltaTime = SystemAPI.Time.DeltaTime,
            LocalToWorldLookup = SystemAPI.GetComponentLookup<LocalToWorld>(true),
            HealthLookup =  SystemAPI.GetComponentLookup<Health>(false),
            ECB = ecb
        };
        
        state.Dependency = projectileJob.Schedule(state.Dependency);
    }

    [BurstCompile]
    public void OnDestroy(ref SystemState state)
    {
        
    }
    
    
    //[BurstCompile(FloatPrecision.High,FloatMode.Deterministic)]
    [WithAll(typeof(ExecuteAttack))]
    public partial struct ProjectileTowerAttackJob : IJobEntity
    {
        public float DeltaTime;
        [ReadOnly]
        public ComponentLookup<LocalToWorld> LocalToWorldLookup;
        
        public ComponentLookup<Health> HealthLookup;
        public EntityCommandBuffer ECB;
        public void Execute(
            [ChunkIndexInQuery] int sortKey, 
            Entity towerEntity, 
            in LocalToWorld spawnPoint, 
            in Tower tower,
            in TargetDetection detection,
            in ProjectileAttack pattack,
            EnabledRefRW<ExecuteAttack> executeAttack)
        {
            if (!LocalToWorldLookup.TryGetComponent(detection.CurrentTarget, out LocalToWorld targetTransform))
            {
                return;
            }
            
            TowerData towerData = tower.TowerData.Value;
            executeAttack.ValueRW = false;
            
            if (detection.CurrentTarget != Entity.Null && HealthLookup.TryGetComponent(detection.CurrentTarget, out Health targetHealth))
            {
                float damage = towerData.AttackDamage * pattack.DamageMultiplier;
                targetHealth.CurrentHealth = math.clamp(targetHealth.CurrentHealth - damage, 0f, targetHealth.MaxHealth);
                HealthLookup[detection.CurrentTarget] = targetHealth;
            }
        }
    }
}




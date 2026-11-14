using System.Net.Mail;
using Unity.Burst;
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
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<GameIsSimulating>();
        state.RequireForUpdate<VFXBulletRequestEnty>();
        state.RequireForUpdate<EndSimulationEntityCommandBufferSystem.Singleton>();
    }

    //[BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        var vfxBulletSingletonBuffer = SystemAPI.GetSingletonBuffer<VFXBulletRequestEnty>();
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
        
        state.Dependency = projectileJob.Schedule(state.Dependency);
    }

    [BurstCompile]
    public void OnDestroy(ref SystemState state)
    {
        
    }
    
    
    [BurstCompile(FloatPrecision.High,FloatMode.Deterministic)]
    [WithAll(typeof(ExecuteAttack))]
    public partial struct ProjectileTowerAttackJob : IJobEntity
    {
        public float DeltaTime;
        [ReadOnly]
        public ComponentLookup<LocalTransform> LocalToWorldLookup;
        
        public DynamicBuffer<VFXBulletRequestEnty> Manager;
        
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

                Manager.Add(new VFXBulletRequestEnty()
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




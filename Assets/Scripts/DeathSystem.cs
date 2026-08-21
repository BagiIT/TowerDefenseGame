using TMPro;
using Unity.Burst;
using Unity.Burst.Intrinsics;
using Unity.Entities;
using Unity.Transforms;
using UnityEngine;

[BurstCompile]
[UpdateInGroup(typeof(SimulationSystemGroup), OrderLast = true)]
[UpdateBefore(typeof(FinishInitializeSystem))]
[UpdateAfter(typeof(LateSimulationSystemGroup))]
[UpdateBefore(typeof(EndSimulationEntityCommandBufferSystem))]
partial struct DeathSystem : ISystem
{
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<GameIsSimulating>();
        state.RequireForUpdate<BeginSimulationEntityCommandBufferSystem.Singleton>();
    }

    //[BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        /*UnitDeathJob unitDeathJob = new UnitDeathJob
        {

        };
        state.Dependency = unitDeathJob.Schedule(state.Dependency);
*/
        FinalizedDeathJob finalizedDeathJob = new FinalizedDeathJob
        {
            ECB = SystemAPI.GetSingleton<BeginSimulationEntityCommandBufferSystem.Singleton>()
                .CreateCommandBuffer(state.WorldUnmanaged).AsParallelWriter(),
        };
        state.Dependency = finalizedDeathJob.ScheduleParallel(state.Dependency);
    }
    
    [BurstCompile(FloatPrecision.High,FloatMode.Deterministic)]
    public partial struct UnitDeathJob : IJobEntity
    {
        public void Execute(Entity entity, in LocalTransform transform, in Tower tower, in Health health)
        {
            if (health.IsDead)
            {
                //vfx
                
                //other stuff.
            }
        }
    }
    
    [BurstCompile(FloatPrecision.High,FloatMode.Deterministic)]
    public partial struct FinalizedDeathJob : IJobEntity, IJobEntityChunkBeginEnd
    {
        public EntityCommandBuffer.ParallelWriter ECB;
        private int _chunkIndex;

        public void Execute(Entity entity,in Health health)
        {
            if (health.IsDead)
            {
                ECB.DestroyEntity(_chunkIndex, entity);
            }
        }
        public bool OnChunkBegin(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in v128 chunkEnabledMask)
        {
            _chunkIndex = unfilteredChunkIndex;
            return true;
        }

        public void OnChunkEnd(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in v128 chunkEnabledMask,
            bool chunkWasExecuted)
        {
        }
    }
}




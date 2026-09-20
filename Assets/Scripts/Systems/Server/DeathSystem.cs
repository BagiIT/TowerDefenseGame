using Unity.Burst;
using Unity.Burst.Intrinsics;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;

[BurstCompile]
[UpdateInGroup(typeof(SimulationSystemGroup), OrderLast = true)]
[UpdateBefore(typeof(FinishInitializeSystem))]
[UpdateAfter(typeof(LateSimulationSystemGroup))]
[UpdateBefore(typeof(EndSimulationEntityCommandBufferSystem))]
[WorldSystemFilter(WorldSystemFilterFlags.ServerSimulation)]
partial struct DeathSystem : ISystem
{
    private float _chunkScore;

    private EntityQuery _playerQ;
    
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        _playerQ = SystemAPI.QueryBuilder().WithAll<PlayerCurrency, PlayerTag>().Build();
        state.RequireForUpdate<GameIsSimulating>();
        state.RequireForUpdate<PlayerCurrency>();
        state.RequireForUpdate<VFXExplosionSingleton>();
        state.RequireForUpdate<BeginSimulationEntityCommandBufferSystem.Singleton>();
    }

    //[BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        VFXExplosionSingleton vfxExplosionSingleton = SystemAPI.GetSingletonRW<VFXExplosionSingleton>().ValueRW;
        //Entity playerEntity = _playerQ.GetSingletonEntity();
        
        UnitDeathJob unitDeathJob = new UnitDeathJob
        {
            //PlayerEntity =  playerEntity,
            ExplosionsManager = vfxExplosionSingleton.Manager,
            CurrencyLookup = SystemAPI.GetComponentLookup<PlayerCurrency>(false),
            ECB = SystemAPI.GetSingleton<BeginSimulationEntityCommandBufferSystem.Singleton>().CreateCommandBuffer(state.WorldUnmanaged)
        };
        state.Dependency = unitDeathJob.Schedule(state.Dependency);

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
        //public Entity PlayerEntity;
        public ComponentLookup<PlayerCurrency> CurrencyLookup;

        public VFXManager<VFXExplosionRequest> ExplosionsManager;
        
        public EntityCommandBuffer ECB;
        public void Execute(Entity entity, in LocalTransform transform, in Unit unit, in Health health)
        {
            if (health.IsDead)
            {
                {
                    ExplosionsManager.AddRequest(new VFXExplosionRequest
                    {
                        Position = transform.Position,
                        Scale = 1f
                    }); 
                }
                //PlayerCurrency currency = CurrencyLookup[PlayerEntity];
                //currency.Value += unit.UnitData.Value.KillScore;
                //CurrencyLookup[PlayerEntity] = currency;
                
                //vfx

                //other stuff.

                //add to score
            }
        }
    }
    
    [BurstCompile(FloatPrecision.High,FloatMode.Deterministic)]
    [WithAbsent(typeof(PlayerTag))]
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




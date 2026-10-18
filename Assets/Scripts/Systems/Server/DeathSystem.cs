using System.ComponentModel;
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
        state.RequireForUpdate<GameIsSimulating>();
        state.RequireForUpdate<ActiveWaveData>();
        _playerQ = SystemAPI.QueryBuilder().WithAll<PlayerCurrency, PlayerTag>().Build();
        state.RequireForUpdate<PlayerCurrency>();
        state.RequireForUpdate<VFXExplosionRequestEnty>();
        state.RequireForUpdate<BeginSimulationEntityCommandBufferSystem.Singleton>();
    }

    //[BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        var vfxExplosionSingleton = SystemAPI.GetSingletonBuffer<VFXExplosionRequestEnty>();
        vfxExplosionSingleton.Clear();
        //Entity playerEntity = _playerQ.GetSingletonEntity();
        var clientsMap = SystemAPI.GetSingletonBuffer<ClientsMap>();
        UnitDeathJob unitDeathJob = new UnitDeathJob
        {
            //PlayerEntity =  playerEntity,
            ExplosionsManager = vfxExplosionSingleton,
            ClientsMap =  clientsMap,
            CurrencyLookup = SystemAPI.GetComponentLookup<PlayerCurrency>(false),
            WaveManager = SystemAPI.GetSingletonEntity<ActiveWaveData>(),
            ActiveLookup = SystemAPI.GetComponentLookup<ActiveWaveData>(false),
            FactionLookup = SystemAPI.GetComponentLookup<ActorFaction>(),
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
    
    //[BurstCompile(FloatPrecision.High,FloatMode.Deterministic)]
    public partial struct UnitDeathJob : IJobEntity
    {
        //public Entity PlayerEntity;
        public ComponentLookup<PlayerCurrency> CurrencyLookup;
        public ComponentLookup<ActiveWaveData> ActiveLookup;
        public ComponentLookup<ActorFaction> FactionLookup;
        
        [ReadOnly(true)]
        public DynamicBuffer<ClientsMap> ClientsMap;
        
        public DynamicBuffer<VFXExplosionRequestEnty> ExplosionsManager;

        public Entity WaveManager;
        
        public EntityCommandBuffer ECB;
        public void Execute(
            Entity entity, 
            in LocalTransform transform, 
            in Unit unit, 
            in Health health)
        {
            if (health.IsDead)
            {
                //vfx
                {
                    ExplosionsManager.Add(new VFXExplosionRequestEnty
                    {
                        Position = transform.Position,
                        Scale = 1f
                    }); 
                }
                
                int killerNetworkId = health.LastDeltDamageBy;
                if(killerNetworkId == -1)
                    return;
                
                if (killerNetworkId >= ClientsMap.Length)
                    return;
                
                Entity killerPlayerEntity = ClientsMap[killerNetworkId].PlayerEntity;
                if (killerPlayerEntity == Entity.Null)
                    return;
                if (!CurrencyLookup.HasComponent(killerPlayerEntity))
                    return;
                
                
                //other stuff.
                var wave = ActiveLookup[WaveManager];
                Debug.Log(FactionLookup[killerPlayerEntity].Value);
                switch (FactionLookup[killerPlayerEntity].Value)
                {
                    case Faction.PlayerA:
                        wave.PlayerAEnemyLeft--;
                        break;
                    case Faction.PlayerB:
                        wave.PlayerBEnemyLeft--;
                        break;
                }
                ActiveLookup[WaveManager] = wave;
                
                //add to score
                PlayerCurrency currency = CurrencyLookup[killerPlayerEntity];
                currency.Value += unit.UnitData.Value.KillScore;
                CurrencyLookup[killerPlayerEntity] = currency;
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




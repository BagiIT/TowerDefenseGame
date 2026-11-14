using Unity.Burst;
using Unity.Entities;

[BurstCompile]
[UpdateInGroup(typeof(SimulationSystemGroup),OrderFirst = true)]
[UpdateBefore(typeof(EndSimulationEntityCommandBufferSystem))]
[WorldSystemFilter(WorldSystemFilterFlags.ServerSimulation)]
public partial struct FinishInitializeSystem : ISystem
{
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<GameIsSimulating>();
    }

    public void OnUpdate(ref SystemState state)
    {
        FinishInitializeJob job = new FinishInitializeJob();
        state.Dependency = job.ScheduleParallel(state.Dependency);
    }
    
    [BurstCompile(FloatPrecision.High, FloatMode.Deterministic)]
    [WithAll(typeof(Initialize))]
    public partial struct FinishInitializeJob : IJobEntity
    {
        private void Execute(EnabledRefRW<Initialize> initialized)
        {
            initialized.ValueRW = false;
        }
    }
}

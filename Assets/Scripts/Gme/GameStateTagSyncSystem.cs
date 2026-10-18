using Unity.Burst;
using Unity.Entities;

[WorldSystemFilter(WorldSystemFilterFlags.ServerSimulation | WorldSystemFilterFlags.ClientSimulation)]
[BurstCompile]
public partial struct GameStateSyncSystem : ISystem
{
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<GameStateTag>();
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        var em = state.EntityManager;
        Entity game = SystemAPI.GetSingletonEntity<GameStateTag>();

        // GameReady
        bool ready = em.IsComponentEnabled<GameReadyTag>(game);
        bool hasReady = em.HasComponent<GameReady>(game);

        if (ready && !hasReady)
            em.AddComponent<GameReady>(game);
        else if (!ready && hasReady)
            em.RemoveComponent<GameReady>(game);

        // GameIsSimulating
        bool simulating = em.IsComponentEnabled<GameIsSimulatingTag>(game);

        bool hasSimulating = em.HasComponent<GameIsSimulating>(game);

        if (simulating && !hasSimulating)
            em.AddComponent<GameIsSimulating>(game);
        else if (!simulating && hasSimulating)
            em.RemoveComponent<GameIsSimulating>(game);
    }
}
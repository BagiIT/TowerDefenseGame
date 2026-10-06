using Unity.Burst;
using Unity.Entities;
using Unity.Transforms;
using UnityEngine;

[UpdateInGroup(typeof(SimulationSystemGroup))]
[UpdateAfter(typeof(TransformSystemGroup))]
[WorldSystemFilter(WorldSystemFilterFlags.ClientSimulation)]
public partial struct ClientVFXRequester : ISystem
{

    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<GameIsSimulating>();
        state.RequireForUpdate<VFXBulletRequestEnty>();
        state.RequireForUpdate<VFXExplosionRequestEnty>();
        state.RequireForUpdate<VFXBulletSingleton>();

    }

    //[BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        if (!SystemAPI.TryGetSingletonRW(out RefRW<VFXBulletSingleton> bulletManager))
            return;
        if (!SystemAPI.TryGetSingletonBuffer(out DynamicBuffer<VFXBulletRequestEnty> bulletBuffer))
            return;
        
        for (int i = 0; i < bulletBuffer.Length; i++)
        {
            var request = bulletBuffer.ElementAt(i);
            bulletManager.ValueRW.Manager.AddRequest(new VFXBulletRequest
            {
                Start = request.Start,
                End = request.End,
                Color = request.Colour
            });
        }
        bulletBuffer.Clear();
        
        if (!SystemAPI.TryGetSingletonRW(out RefRW<VFXExplosionSingleton> explosionManager))
            return;
        if (!SystemAPI.TryGetSingletonBuffer(out DynamicBuffer<VFXExplosionRequestEnty> explosionBuffer))
            return;
        
        for (int i = 0; i < explosionBuffer.Length; i++)
        {
            var request = explosionBuffer.ElementAt(i);
            explosionManager.ValueRW.Manager.AddRequest(new VFXExplosionRequest()
            {
                Position = request.Position,
                Scale = request.Scale
            });
        }
        explosionBuffer.Clear();

    }

    [BurstCompile]
    public void OnDestroy(ref SystemState state)
    {

    }
}
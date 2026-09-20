using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;

[UpdateAfter(typeof(Player_BuilderSystem))]
[UpdateBefore(typeof(TransformSystemGroup))]
[WorldSystemFilter(WorldSystemFilterFlags.ClientSimulation)]

partial struct MouseSyncSystem : ISystem
{
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<PlayerAction>();
        state.RequireForUpdate<Config>();
        state.RequireForUpdate<PlayerMouseData>();
    }
    
    public void OnUpdate(ref SystemState state)
    {
        Config config = SystemAPI.GetSingleton<Config>();
        PlayerMouseData pData = SystemAPI.GetSingleton<PlayerMouseData>();
        PlayerAction playerAction = SystemAPI.GetSingleton<PlayerAction>();
        if(playerAction.ActiveHologram == Entity.Null || pData.IsValid == false)
            return;
        LocalTransform transform = state.EntityManager.GetComponentData<LocalTransform>(playerAction.ActiveHologram);
        
        float3 targetPosition = new float3((pData.TileCoord.x + 0.5f) * config.GridCellSize, pData.MousePosition.y,
            (pData.TileCoord.y + 0.5f) * config.GridCellSize);
        float t = math.saturate(SystemAPI.Time.DeltaTime * 30f);
        transform.Position = math.lerp(transform.Position, targetPosition, t);
        
        state.EntityManager.SetComponentData(playerAction.ActiveHologram, transform);
    }

    [BurstCompile]
    public void OnDestroy(ref SystemState state)
    {
        
    }
}

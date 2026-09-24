using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;

using Unity.Transforms;
using UnityEngine;

[UpdateAfter(typeof(PlayerBuildSystem))]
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
        foreach (var (playerTag, pData, playerAction,pinput) in SystemAPI
                     .Query<PlayerTag, RefRO<PlayerMouseData>, RefRO<PlayerAction>,RefRO<PlayerInpuData>>().WithAll<Unity.Netcode.GhostOwnerIsLocal>())
        {
            Config config = SystemAPI.GetSingleton<Config>();
            if (playerAction.ValueRO.ActiveHologram == Entity.Null || pData.ValueRO.IsValid == false)
                return;
            LocalTransform transform =
                state.EntityManager.GetComponentData<LocalTransform>(playerAction.ValueRO.ActiveHologram);
            float3 targetPosition;
            if (pinput.ValueRO.SnapToGridHold == 1)
            {
                targetPosition = new float3((pData.ValueRO.TileCoord.x + 0.5f) * config.GridCellSize, pData.ValueRO.MousePosition.y,
                    (pData.ValueRO.TileCoord.y + 0.5f) * config.GridCellSize);
            }
            else
            {
                targetPosition = pData.ValueRO.MouseToWorld;
            }
            
            float t = math.saturate(SystemAPI.Time.DeltaTime * 30f);
            transform.Position = math.lerp(transform.Position, targetPosition, t);
            
            
            state.EntityManager.SetComponentData(playerAction.ValueRO.ActiveHologram, transform);
        }
    }

    [BurstCompile]
    public void OnDestroy(ref SystemState state)
    {
        
    }
}

using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;
using UnityEngine.Rendering.Universal;

[UpdateAfter(typeof(PlayerBuildSystem))]
[UpdateBefore(typeof(TransformSystemGroup))]
[WorldSystemFilter(WorldSystemFilterFlags.ClientSimulation)]
partial class MouseSyncSystem : SystemBase
{
    private float hoverTime;
    private float HoverTimeRequired;

    
    private Entity CurrentHoverEntity;
    private Entity PendingHoverEntity;

    private DecalProjector DecalProjector;

    private float3 targetSize;


    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<PlayerAction>();
        state.RequireForUpdate<Config>();
        state.RequireForUpdate<PlayerMouseData>();

        hoverTime = 0f;
        HoverTimeRequired = 1.5f;

        CurrentHoverEntity = Entity.Null;
        PendingHoverEntity = Entity.Null;

        DecalProjector = null;
        targetSize = float3.zero;
    }


    protected override void OnUpdate()
    {
        foreach (var (playerTag, pData, playerAction, pinput) in
                 SystemAPI.Query<
                     PlayerTag,
                     RefRO<PlayerMouseData>,
                     RefRO<PlayerAction>,
                     RefRO<PlayerInpuData>>()
                 .WithAll<Unity.Netcode.GhostOwnerIsLocal>())
        {
            Config config = SystemAPI.GetSingleton<Config>();
            
            if (playerAction.ValueRO.Action == (byte)PlayerActionList.Build)
            {
                if (pData.ValueRO.IsValid)
                {
                    if (playerAction.ValueRO.ActiveHologram == Entity.Null)
                        continue;

                    LocalTransform transform = EntityManager.GetComponentData<LocalTransform>(playerAction.ValueRO.ActiveHologram);
                    
                    float3 targetPosition;
                    if (pinput.ValueRO.SnapToGridHold == 1)
                    {
                        targetPosition = new float3(
                            (pData.ValueRO.TileCoord.x + 0.5f) * config.GridCellSize, 
                            pData.ValueRO.MousePosition.y, 
                            (pData.ValueRO.TileCoord.y + 0.5f) * config.GridCellSize
                        );
                    }
                    else
                    {
                        targetPosition = pData.ValueRO.MouseToWorld;
                    }

                    float t = math.saturate(SystemAPI.Time.DeltaTime * 30f);
                    transform.Position = math.lerp(transform.Position, targetPosition,t);
                    EntityManager.SetComponentData(playerAction.ValueRO.ActiveHologram, transform);
                }

                HideCurrentRange();
                continue;
            }
            if (playerAction.ValueRO.Action == (byte)PlayerActionList.None)
            {
                UpdateHoverRange(pData.ValueRO);
            }
        }
    }
    private void UpdateHoverRange(PlayerMouseData mouseData)
    {
        Entity hoverEntity = Entity.Null;
        if (mouseData.IsValid)
        {
            hoverEntity = mouseData.HoverEntity;
        }

        if (hoverEntity != CurrentHoverEntity)
        {
            PendingHoverEntity = hoverEntity;
            hoverTime = 0f;

            if (DecalProjector != null)
            {
                SetRangeVisual(ref DecalProjector, float3.zero);
                
                if (math.lengthsq(DecalProjector.size) > 0.001f)
                {
                    return;
                }
                
                DecalProjector.size = Vector3.zero;
                DecalProjector = null;
            }
            
            CurrentHoverEntity = PendingHoverEntity;
            PendingHoverEntity = Entity.Null;
            targetSize = float3.zero;
        }

        if (CurrentHoverEntity == Entity.Null)
        {
            hoverTime = 0f;

            if (DecalProjector != null)
            {
                SetRangeVisual(ref DecalProjector, float3.zero);

                if (math.lengthsq(DecalProjector.size) <= 0.001f)
                {
                    DecalProjector.size = Vector3.zero;
                    DecalProjector = null;
                }
            }
            return;
        }
        
        if (!EntityManager.Exists(CurrentHoverEntity))
        {
            hoverTime = 0f;
            HideCurrentRange();
            CurrentHoverEntity = Entity.Null;
            return;
        }
        
        if (!SystemAPI.TryGetComponent<RangeVisualEntity>(CurrentHoverEntity, out var projectorEntity) || !EntityManager.HasComponent<Tower>(CurrentHoverEntity) || projectorEntity.Value == Entity.Null || !EntityManager.Exists(projectorEntity.Value) || !EntityManager.HasComponent<
                CompanionComponent<DecalProjector>>(projectorEntity.Value))
        {
            hoverTime = 0f;
            HideCurrentRange();
            return;
        }
        
        var decalp = EntityManager.GetComponentDataRW<CompanionComponent<DecalProjector>>(projectorEntity.Value).ValueRW.CompanionRef.Value;

        if (decalp == null)
        {
            hoverTime = 0f;
            HideCurrentRange();
            return;
        }

        DecalProjector = decalp;
        var data = EntityManager.GetComponentData<Tower>(CurrentHoverEntity).TowerData.Value;

        targetSize = new float3((data.AttackRange * 2f),(data.AttackRange * 2f),1f);
        hoverTime += SystemAPI.Time.DeltaTime;
        
        if (hoverTime < HoverTimeRequired)
        {
            SetRangeVisual(ref DecalProjector, float3.zero);
            return;
        }
        
        SetRangeVisual(ref DecalProjector, targetSize);
    }
    
    private void HideCurrentRange()
    {
        
        if (DecalProjector == null)
            return;
        Debug.Log(DecalProjector.size);
        SetRangeVisual(ref DecalProjector, float3.zero);
        if (math.lengthsq(DecalProjector.size) <= 0.001f)
        {
            DecalProjector.size = Vector3.zero;
            DecalProjector = null;
        }
        
        
    }

    private void SetRangeVisual(ref DecalProjector projector, float3 size)
    {
        if (projector == null)
            return;

        float delta = math.saturate(SystemAPI.Time.DeltaTime * 30f);

        float3 result = math.lerp(
            (float3)projector.size,
            size,
            delta
        );

        if (math.lengthsq(size) < 0.001f &&
            math.lengthsq(result) < 0.001f)
        {
            result = float3.zero;
        }

        projector.size = (Vector3)result;
    }


    [BurstCompile]
    public void OnDestroy(ref SystemState state)
    {
    }
}
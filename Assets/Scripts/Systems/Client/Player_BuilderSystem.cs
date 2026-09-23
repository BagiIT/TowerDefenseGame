using System.Resources;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

using Unity.Rendering;
using Unity.Transforms;
using UnityEngine;
using UnityEngine.EventSystems;

[WorldSystemFilter(WorldSystemFilterFlags.ClientSimulation)]
partial struct Player_BuilderSystem : ISystem
{
    private Entity hologram;
    private int Id;
    
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<PlayerCurrency>();
        
        hologram =  Entity.Null;
        state.RequireForUpdate<GameIsSimulating>();
        state.RequireForUpdate<PlayerInpuData>();
        state.RequireForUpdate<Config>();
        state.RequireForUpdate<PlayerTag>();
        state.RequireForUpdate<PlayerAction>();
        state.RequireForUpdate<PlayerMouseData>();
    }

    public void OnUpdate(ref SystemState state)
    {
        var ecb = new EntityCommandBuffer(Allocator.Temp);
        foreach (var (tag,action, mouseData, playerInput, playerCurrency, entity) in SystemAPI
                     .Query<PlayerTag, RefRW<PlayerAction>, RefRW<PlayerMouseData>, RefRW<PlayerInpuData>,
                         RefRW<PlayerCurrency>>().WithAll<Unity.Netcode.GhostOwnerIsLocal>().WithEntityAccess())
        {
            Config config = SystemAPI.GetSingleton<Config>();


            /*PlayerAction action = SystemAPI.GetSingleton<PlayerAction>();
            PlayerMouseData mouseData = SystemAPI.GetSingleton<PlayerMouseData>();
            PlayerInpuData playerInput = SystemAPI.GetSingleton<PlayerInpuData>();
            Entity _player = SystemAPI.GetSingletonEntity<PlayerTag>();
            PlayerCurrency playerCurrency = SystemAPI.GetSingleton<PlayerCurrency>();*/
            if (action.ValueRO.Action == (byte)PlayerActionList.None)
            {
                if (action.ValueRO.ActiveHologram != Entity.Null)
                {
                    //mby clean up if needed
                    CleanUp(ecb, action);
                }

                return;
            }

            if (action.ValueRO.Action == (byte)PlayerActionList.Build)
            {
                if (action.ValueRO.ActiveHologram == Entity.Null)
                {
                    //nothing there make it exists
                    float3 targetPosition = new float3((mouseData.ValueRO.TileCoord.x + 0.5f) * config.GridCellSize,
                        mouseData.ValueRO.MousePosition.y,
                        (mouseData.ValueRO.TileCoord.y + 0.5f) * config.GridCellSize);
                    MakeHologram(ref state, ecb, action, entity, targetPosition);
                }

                //somehing there
                if (Id != action.ValueRO.SelectedBuildingIndex)
                {
                    //diffrent request no mode chainge.
                    CleanUp(ecb, action);
                    float3 targetPosition = new float3((mouseData.ValueRO.TileCoord.x + 0.5f) * config.GridCellSize,
                        mouseData.ValueRO.MousePosition.y,
                        (mouseData.ValueRO.TileCoord.y + 0.5f) * config.GridCellSize);
                    MakeHologram(ref state,ecb, action, entity, targetPosition);
                }

                if (!mouseData.ValueRO.IsValid)
                {
                    //Hide
                    HideHologram(state.EntityManager, hologram);
                }
                else
                {
                    //sHOW
                    ShowHologram(state.EntityManager, hologram);
                }

                /*
                if (playerInput.ValueRO.LeftMouseButtonPressed)
                {
                    if (!SystemAPI.TryGetComponent(hologram, out Tower tower))
                        return;

                    TowerData data = tower.TowerData.Value;
                    if ((playerCurrency.ValueRO.Value - data.ResourcesCost) < 0)
                        return;

                    playerCurrency.ValueRW.Value -= data.ResourcesCost;
                    action.ValueRW.ActiveHologram = Entity.Null;
                    ecb.RemoveComponent<Hologram>(hologram);
                    hologram = Entity.Null;

                }*/
            }

            if (action.ValueRO.Action == (byte)PlayerActionList.Remove)
            {
                if (action.ValueRO.ActiveHologram != Entity.Null)
                    CleanUp(ecb, action);
/*
                if (mouseData.ValueRO.IsValid && mouseData.ValueRO.HoverEntity != Entity.Null)
                {
                    if (playerInput.ValueRO.LeftMouseButtonPressed)
                    {
                        if (!SystemAPI.TryGetComponent(mouseData.ValueRO.HoverEntity, out Health health))
                            return;
                        health.CurrentHealth = 0;
                        SystemAPI.SetComponent(mouseData.ValueRO.HoverEntity, health);
                    }
                }*/
            }
        }
        ecb.Playback(state.EntityManager);
    }


    private void CleanUp(EntityCommandBuffer ecb, RefRW<PlayerAction> playerAction)
    {
        playerAction.ValueRW.ActiveHologram = Entity.Null;
        ecb.DestroyEntity(hologram);
    }

    private void MakeHologram(ref SystemState state,EntityCommandBuffer ecb, RefRW<PlayerAction> action, Entity player,float3 initPosition)
    {
        var catalog = state.EntityManager.GetBuffer<PlayerBuildCatalogEntry>(player);
                
        hologram = state.EntityManager.Instantiate(catalog.ElementAt(action.ValueRO.SelectedBuildingIndex).PrefabHologram);
        Id = action.ValueRO.SelectedBuildingIndex;
        action.ValueRW.ActiveHologram = hologram;

        LocalTransform transform = state.EntityManager.GetComponentData<LocalTransform>(hologram);
        transform.Position = initPosition;
        ecb.SetComponent(hologram,transform);
        
        ecb.AddComponent(hologram, new Hologram());
    }

    private void HideHologram(EntityManager entityManager, Entity hologram)
    {
        var lel = entityManager.GetBuffer<LinkedEntityGroup>(hologram);
        foreach (var child in lel)
        {
            if (entityManager.HasComponent<MaterialMeshInfo>(child.Value))
            {
                entityManager.SetComponentEnabled<MaterialMeshInfo>(child.Value, false);
            }
        }
    }

    private void ShowHologram(EntityManager entityManager, Entity hologram)
    {
        var lel = entityManager.GetBuffer<LinkedEntityGroup>(hologram);
        foreach (var child in lel)
        {
            if (entityManager.HasComponent<MaterialMeshInfo>(child.Value))
            {
                entityManager.SetComponentEnabled<MaterialMeshInfo>(child.Value, true);
            }
        }
    }
}

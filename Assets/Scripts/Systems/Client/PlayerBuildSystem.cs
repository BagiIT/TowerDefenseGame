using System.Resources;
using TMPro;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Netcode;
using Unity.Rendering;
using Unity.Transforms;
using UnityEngine;
using UnityEngine.Rendering.Universal;

[WorldSystemFilter(WorldSystemFilterFlags.ClientSimulation)]
public partial struct PlayerBuildSystem : ISystem
{
    private Entity hologram;
    private Entity _currentSelectedEntity;
    private int CurrentCatalogIndex;
    
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<GameIsSimulating>();
        hologram =  Entity.Null;
        _currentSelectedEntity = Entity.Null;
        CurrentCatalogIndex = -1;
    }
    
    public void OnUpdate(ref SystemState state)
    {
        
        var ecb = new EntityCommandBuffer(Allocator.Temp);
        foreach (var (tag,mouseData,paction,pinputData, entity) in SystemAPI.Query<PlayerTag,RefRW<PlayerMouseData>,RefRW<PlayerAction>,RefRW<PlayerInpuData>>().WithAll<GhostOwnerIsLocal>().WithEntityAccess())
        {
            if (!mouseData.ValueRO.IsValid)
            {
                //Try CleanUp or Hide
                if (CurrentCatalogIndex != -1 || hologram != Entity.Null)
                {
                    //hide
                    HideHologram(state.EntityManager, hologram);
                }
                else
                {
                    CleanUp(ecb,paction);
                }


                if (pinputData.ValueRO.LeftMouseButtonPressed.IsSet && _currentSelectedEntity != Entity.Null && !UIInputState.PointerOverClickable)
                {
                    Debug.Log(UIInputState.PointerOverClickable + " mdsamkdkm " + UIInputState.PointerOverEnemy + " DSOADOSK");
                    if (mouseData.ValueRO.HoverEntity == Entity.Null)
                    {
                        //no hover entity click
                        ClearSelecetedEntity(ref state);
                        break;
                    }
                }

                continue;
            }
            
            if ((PlayerActionList)paction.ValueRO.Action != PlayerActionList.None &&
                _currentSelectedEntity != Entity.Null)
            {
                ClearSelecetedEntity(ref state);
            }

            switch ((PlayerActionList)paction.ValueRO.Action)
            {
                case PlayerActionList.None:
                    CleanUp(ecb, paction);
                    if (pinputData.ValueRO.LeftMouseButtonPressed.IsSet)
                    {
                        if (_currentSelectedEntity != mouseData.ValueRO.HoverEntity)
                        {
                            //check if the new hover can be selected
                            if(state.EntityManager.HasComponent<Selected>(mouseData.ValueRO.HoverEntity))
                            {
                                ToggleSelectedEntity(ref state, mouseData.ValueRO.HoverEntity);
                                break;
                            }
                        }
                    }
                    break;
                case  PlayerActionList.Build:
                    float3 targetPos = new float3((mouseData.ValueRO.TileCoord.x), mouseData.ValueRO.MousePosition.y,
                        mouseData.ValueRO.TileCoord.y);
                    if (hologram != Entity.Null)
                    {
                        if(paction.ValueRO.SelectedBuildingIndex == CurrentCatalogIndex)
                        {
                            ShowHologram(state.EntityManager, hologram);
                        }
                        else
                        {
                            CleanUp(ecb, paction);
                            //ecb.Playback(state.EntityManager);
                            MakeHologram(ref state, ecb, paction,entity,targetPos);
                        }


                        if (pinputData.ValueRO.LeftMouseButtonPressed.IsSet)
                        {
                            var req = ecb.CreateEntity();
                            //Send rpc to server to try and build entity
                            var buildPos = state.EntityManager.GetComponentData<LocalTransform>(hologram).Position;
                            var clientBuildRequestRpc = new ClientBuildRequestRpc();
                            clientBuildRequestRpc.BuildingIndex = CurrentCatalogIndex;
                            clientBuildRequestRpc.BuildPosition = buildPos;
                            
                            ecb.AddComponent(req, clientBuildRequestRpc);
                            ecb.AddComponent(req, new SendRpcCommandRequest());
                        }
                    }
                    else
                    {
                        //no hologram need to spawn it
                        MakeHologram(ref state, ecb, paction, entity, targetPos);
                    }
                    
                    break;
                case PlayerActionList.Remove:
                    CleanUp(ecb, paction);
                    if (pinputData.ValueRO.LeftMouseButtonPressed.IsSet && mouseData.ValueRO.HoverEntity != Entity.Null)
                    {
                        Debug.Log($"Player remove case with none empty hover entity");
                        var req = ecb.CreateEntity();
                        var clientRemoveRequestRpc = new ClientRemoveRequestRpc();
                        clientRemoveRequestRpc.EntityToRemove = mouseData.ValueRO.HoverEntity;
                        ecb.AddComponent(req, clientRemoveRequestRpc);
                        ecb.AddComponent(req, new SendRpcCommandRequest());
                        pinputData.ValueRW.LeftMouseButtonPressed = default;
                    }
                    break;
            }
        }

        foreach (var (req, entity) in SystemAPI.Query<RefRO<CleareSelectedEvent>>().WithEntityAccess())
        {
            ClearSelecetedEntity(ref state);
            ecb.DestroyEntity(entity);
        }
        ecb.Playback(state.EntityManager);
    }

    [BurstCompile]
    public void OnDestroy(ref SystemState state)
    {

    }

    private void CleanUp(EntityCommandBuffer ecb, RefRW<PlayerAction> playerAction)
    {
        playerAction.ValueRW.ActiveHologram = Entity.Null;
        if (hologram != Entity.Null) {
            ecb.DestroyEntity(hologram);
            hologram = Entity.Null; 
        }
        CurrentCatalogIndex = -1;
    }

    private void HandleCleanUp(ref SystemState state, EntityCommandBuffer ecb, Entity Hologram,
        RefRW<PlayerAction> playerAction)
    {
        if(CurrentCatalogIndex != -1)
        {
            HideHologram(state.EntityManager, hologram);
        }
        else
        {
            CleanUp(ecb, playerAction);
        }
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

            if (entityManager.HasComponent<CompanionComponent<DecalProjector>>(child.Value))
            {
                entityManager.GetComponentData<CompanionComponent<DecalProjector>>(child.Value).CompanionRef.Value.size = Vector3.zero;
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
    private void MakeHologram(ref SystemState state,EntityCommandBuffer ecb, RefRW<PlayerAction> action, Entity player,float3 initPosition)
    {
        var catalog = state.EntityManager.GetBuffer<BuildCatalogEntry>(player);
                
        hologram = ecb.Instantiate(catalog.ElementAt(action.ValueRO.SelectedBuildingIndex).PrefabHologram);
        action.ValueRW.ActiveHologram = hologram;
        CurrentCatalogIndex = action.ValueRW.SelectedBuildingIndex;
        
        ecb.SetComponent(hologram,LocalTransform.FromPosition(initPosition));
        ecb.AddComponent(hologram, new Hologram());
    }

    private void ToggleSelectedEntity(ref SystemState state, Entity newTargert)
    {
        if(_currentSelectedEntity != Entity.Null)
            state.EntityManager.SetComponentEnabled<Selected>(_currentSelectedEntity,false);
        state.EntityManager.SetComponentEnabled<Selected>(newTargert, true);
        _currentSelectedEntity = newTargert;
    }

    private void ClearSelecetedEntity(ref SystemState state)
    {
        if(_currentSelectedEntity != Entity.Null)
            state.EntityManager.SetComponentEnabled<Selected>(_currentSelectedEntity,false);
        _currentSelectedEntity =  Entity.Null;
    }
}
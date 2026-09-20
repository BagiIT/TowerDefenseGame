using Unity.Burst;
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
        Config config = SystemAPI.GetSingleton<Config>();
        PlayerAction action = SystemAPI.GetSingleton<PlayerAction>();
        PlayerMouseData mouseData = SystemAPI.GetSingleton<PlayerMouseData>();
        PlayerInpuData playerInput = SystemAPI.GetSingleton<PlayerInpuData>();
        Entity _player = SystemAPI.GetSingletonEntity<PlayerTag>();
        PlayerCurrency playerCurrency = SystemAPI.GetSingleton<PlayerCurrency>();
        if (action.Action == (byte)PlayerActionList.None)
        {
            if (action.ActiveHologram != Entity.Null)
            {
                //mby clean up if needed
                CleanUp(state.EntityManager, action, _player);
            }
            
            return;
        }

        if (action.Action == (byte)PlayerActionList.Build)
        {
            if (action.ActiveHologram == Entity.Null)
            {
                //nothing there make it exists
                float3 targetPosition = new float3((mouseData.TileCoord.x + 0.5f) * config.GridCellSize, mouseData.MousePosition.y,
                    (mouseData.TileCoord.y + 0.5f) * config.GridCellSize);
                MakeHologram(state.EntityManager, action,_player,targetPosition);
            }
            //somehing there
            if (Id != action.SelectedBuildingIndex)
            {
                //diffrent request no mode chainge.
                CleanUp(state.EntityManager, action, _player);
                float3 targetPosition = new float3((mouseData.TileCoord.x + 0.5f) * config.GridCellSize, mouseData.MousePosition.y,
                    (mouseData.TileCoord.y + 0.5f) * config.GridCellSize);
                MakeHologram(state.EntityManager, action,_player,targetPosition);
            }

            if (!mouseData.IsValid)
            {
                //Hide
                HideHologram(state.EntityManager,hologram);
            }
            else
            {
                //sHOW
                ShowHologram(state.EntityManager,hologram);
            }
            if (playerInput.LeftMouseButtonPressed)
            {
                if(!SystemAPI.TryGetComponent(hologram, out Tower tower))
                    return;
                
                TowerData data = tower.TowerData.Value;
                if((playerCurrency.Value - data.ResourcesCost) < 0)
                    return;
                
                playerCurrency.Value -= data.ResourcesCost;
                SystemAPI.SetComponent(_player, playerCurrency);
                action.ActiveHologram = Entity.Null;
                state.EntityManager.SetComponentData(_player,action);
                state.EntityManager.RemoveComponent<Hologram>(hologram);
                hologram = Entity.Null;
                
            }
        }

        if (action.Action == (byte)PlayerActionList.Remove)
        {
            if(action.ActiveHologram != Entity.Null)
                CleanUp(state.EntityManager, action, _player);
                
            if (mouseData.IsValid && mouseData.HoverEntity != Entity.Null)
            {
                if (playerInput.LeftMouseButtonPressed)
                {
                    if(!SystemAPI.TryGetComponent(mouseData.HoverEntity, out Health health))
                        return;
                    health.CurrentHealth = 0;
                    SystemAPI.SetComponent(mouseData.HoverEntity, health);
                }
            }
        }
    }


    private void CleanUp(EntityManager entityManager, PlayerAction playerAction, Entity player)
    {
        playerAction.ActiveHologram = Entity.Null;
        entityManager.SetComponentData(player,playerAction);
        entityManager.DestroyEntity(hologram);
        hologram = Entity.Null;
    }

    private void MakeHologram(EntityManager entityManager, PlayerAction action, Entity player,float3 initPosition)
    {
        var catalog = entityManager.GetBuffer<PlayerBuildCatalogEntry>(player);
                
        hologram = entityManager.Instantiate(catalog.ElementAt(action.SelectedBuildingIndex).Prefab);
        Id = action.SelectedBuildingIndex;
        action.ActiveHologram = hologram;
        entityManager.SetComponentData(player, action);

        LocalTransform transform = entityManager.GetComponentData<LocalTransform>(hologram);
        transform.Position = initPosition;
        entityManager.SetComponentData(hologram,transform);
        
        entityManager.AddComponentData(hologram, new Hologram());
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

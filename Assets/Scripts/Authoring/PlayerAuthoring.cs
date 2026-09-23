using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

[System.Serializable]
public struct BuildingCatalogItem
{
    public int BuildingId;
    public GameObject Prefab;
    public bool IsUnlocked;
}


class PlayerAuthoring : MonoBehaviour
{
    public BuildingDatabase database;
}

class PlayerAuthoringBaker : Baker<PlayerAuthoring>
{
    public override void Bake(PlayerAuthoring authoring)
    {
        var e = GetEntity(TransformUsageFlags.Dynamic);
        
        var entries = authoring.database.Buildings;
        var inv = AddBuffer<PlayerBuildCatalogEntry>(e);
        for (int i = 0; i < entries.Length; i++)
        {
            inv.Add(new PlayerBuildCatalogEntry
            {
                Prefab = GetEntity(entries[i].Prefab,TransformUsageFlags.Dynamic),
                PrefabHologram =  GetEntity(entries[i].PrefabHologram,TransformUsageFlags.Dynamic),
                IsUnlocked = (byte)(entries[i].IsUnlocked ? 1 : 0),
                BuildingId = entries[i].Definition.Id,
            });
        }
        
        AddComponent(e, new PlayerHover
        {
            HoverEntity = Entity.Null,
        });
        AddComponent(e, new PlayerAction
        {
            Action = 0,
            SelectedBuildingIndex = -1
        });
        AddComponent(e,new PlayerInpuData());
        AddComponent(e, new PlayerCurrency
        {
            Value = 10f
        });
        AddComponent(e, new PlayerTag());
        
        AddComponent(e, new PlayerMouseData
        {
            HoverEntity = Entity.Null,
            IsValid = false,
            MousePosition = float2.zero,
            MouseToWorld = float3.zero,
            TileCoord = int2.zero
        });
    }
}

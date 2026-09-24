using Unity.Entities;
using UnityEngine;

public class ServerBuildDatabaseAuthoring : MonoBehaviour
{
    public BuildingDatabase buildingDatabase;
    private class ServerBuildDatabaseAuthoringBaker : Baker<ServerBuildDatabaseAuthoring>
    {
        public override void Bake(ServerBuildDatabaseAuthoring authoring)
        {
            var e = GetEntity(TransformUsageFlags.None);
            var entries = authoring.buildingDatabase.Buildings;
            var inv = AddBuffer<BuildCatalogEntry>(e);
            for (int i = 0; i < entries.Length; i++)
            {
                inv.Add(new BuildCatalogEntry
                {
                    Prefab = GetEntity(entries[i].Prefab,TransformUsageFlags.Dynamic),
                    PrefabHologram =  GetEntity(entries[i].PrefabHologram,TransformUsageFlags.Dynamic),
                    IsUnlocked = 1,
                    BuildingId = entries[i].Definition.Id,
                });
            }
        }
    }
}
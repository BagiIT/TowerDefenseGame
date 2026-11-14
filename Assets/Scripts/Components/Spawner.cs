using Unity.Entities;
using Unity.Mathematics;

public struct Spawner : IComponentData
{
    public Entity PlayerPrefab;
    public Entity UnitPrefab;
    public Entity TowwerPrefab;

    public float3 UnitSpawnPoint;
    public float3 TowerSpawnPoint;

    public int UnitSpawnNumber;
    public int TowerSpawnNumber;
}

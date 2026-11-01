using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

class SpawnerAuthoring : MonoBehaviour
{
    public GameObject UnitPrefab;
    public GameObject TowerPrefab;
    public GameObject PlayerPrefab;
    
    public int UnitNumber;
    public int TowerNumber;

    public Transform TowerSpawnPoint;
}

class SpawnerAuthoringBaker : Baker<SpawnerAuthoring>
{
    public override void Bake(SpawnerAuthoring authoring)
    {
        Entity entity = GetEntity(TransformUsageFlags.None);

        AddComponent(entity, new Spawner
        {
            PlayerPrefab = GetEntity(authoring.PlayerPrefab,TransformUsageFlags.Dynamic),
            UnitPrefab = GetEntity(authoring.UnitPrefab, TransformUsageFlags.Dynamic),
            TowwerPrefab = GetEntity(authoring.TowerPrefab, TransformUsageFlags.Dynamic),
            UnitSpawnNumber = authoring.UnitNumber,
            TowerSpawnNumber = authoring.TowerNumber,
            TowerSpawnPoint = authoring.TowerSpawnPoint.position,
            UnitSpawnPoint = authoring.gameObject.transform.position
        });
        AddComponent(entity, new GameSceneReady());
    }
}

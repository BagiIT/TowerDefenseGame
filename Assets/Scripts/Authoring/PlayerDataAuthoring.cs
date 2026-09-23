using Unity.Entities;
using UnityEngine;

public class PlayerDataAuthoring : MonoBehaviour
{
    public BuildingDatabase database;
    
}
class PlayerDataAuthoringBaker : Baker<PlayerDataAuthoring>
{
    public override void Bake(PlayerDataAuthoring authoring)
    {
    }
}

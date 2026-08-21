using Unity.Entities;
using UnityEngine;

public struct PlayerTag : IComponentData{}

public struct PlayerHover : IComponentData
{
    public Entity HoverEntity;
}


class PlayerAuthoring : MonoBehaviour
{
    
}

class PlayerAuthoringBaker : Baker<PlayerAuthoring>
{
    public override void Bake(PlayerAuthoring authoring)
    {
        var e = GetEntity(TransformUsageFlags.None);
        AddComponent(e, new PlayerTag());
        AddComponent(e, new PlayerHover
        {
            HoverEntity = Entity.Null,
        });
    }
}

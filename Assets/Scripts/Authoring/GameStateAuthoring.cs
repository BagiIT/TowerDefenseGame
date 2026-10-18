using Unity.Entities;
using UnityEngine;

class GameStateAuthoring : MonoBehaviour
{
    
}

class GameStateAuthoringBaker : Baker<GameStateAuthoring>
{
    public override void Bake(GameStateAuthoring authoring)
    {
        var e = GetEntity(TransformUsageFlags.None);
        AddComponent(e, new GameStateTag());
        AddComponent(e,new GameIsSimulatingTag());
        AddComponent(e, new GameReadyTag());
        SetComponentEnabled<GameIsSimulatingTag>(e,false);
        SetComponentEnabled<GameReadyTag>(e,false);
    }
}

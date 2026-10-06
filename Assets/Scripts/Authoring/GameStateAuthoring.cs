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
        AddComponent(e,new GameIsSimulating());
        AddComponent(e, new GameReady());
        SetComponentEnabled<GameIsSimulating>(e,false);
        SetComponentEnabled<GameReady>(e,false);
        
    }
}

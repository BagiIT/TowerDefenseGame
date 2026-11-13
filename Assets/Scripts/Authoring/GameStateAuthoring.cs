using Unity.Entities;
using UnityEngine;

class GameStateAuthoring : MonoBehaviour
{
    public float ReturnToLobbySeconds;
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
        
        AddComponent(e, new MatchState
        {
            ReturnToMenuSeconds = authoring.ReturnToLobbySeconds,
            Phase = GamePhase.Waiting,
            WinningPlayerId = -1
        });
    }
}

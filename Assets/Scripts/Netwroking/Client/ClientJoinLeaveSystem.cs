using Unity.Collections;
using Unity.Entities;
using Unity.NetCode;
using UnityEngine;

[WorldSystemFilter(WorldSystemFilterFlags.ClientSimulation | WorldSystemFilterFlags.ThinClientSimulation)]
public partial struct ClientRequestJoinSystem : ISystem
{
    public void OnCreate(ref SystemState state)
    {
        var builder = new EntityQueryBuilder(Allocator.Temp)
            .WithAll<NetworkId>()
            .WithNone<NetworkStreamInGame>();
        state.RequireForUpdate(state.GetEntityQuery(builder));
    }

    public void OnUpdate(ref SystemState state)
    {
        var commandBuffer = new EntityCommandBuffer(Allocator.Temp);
        foreach (var (id, entity) in SystemAPI.Query<RefRO<NetworkId>>().WithEntityAccess()
                     .WithNone<NetworkStreamInGame>())
        {
            commandBuffer.AddComponent<NetworkStreamInGame>(entity);
            var req = commandBuffer.CreateEntity();
            var playerName = GameSettings.Instance.PlayerName;
            
            var clientJoinRequestRpc = new ClientJoinRequestRpc();
            clientJoinRequestRpc.PlayerName.CopyFromTruncated(playerName);
#if UNITY_EDITOR
            Debug.Log($"PlayerUsernames that i client sent a rpc request {clientJoinRequestRpc.PlayerName} from {GameSettings.Instance.PlayerName}");
#endif
            commandBuffer.AddComponent(req, clientJoinRequestRpc);
            commandBuffer.AddComponent(req, new SendRpcCommandRequest { TargetConnection = entity });
        }

        commandBuffer.Playback(state.EntityManager);
    }
}
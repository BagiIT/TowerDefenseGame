using Unity.Collections;
using Unity.Entities;

using UnityEngine;

[WorldSystemFilter(WorldSystemFilterFlags.ClientSimulation | WorldSystemFilterFlags.ThinClientSimulation)]
public partial struct ClientRequestJoinSystem : ISystem
{
    public void OnCreate(ref SystemState state)
    {
        var builder = new EntityQueryBuilder(Allocator.Temp)
            .WithAll<Unity.Netcode.NetworkId>()
            .WithNone<Unity.Netcode.NetworkStreamInGame>();
        UnityEngine.Debug.Log($"[GoInGame] OnCreate in {state.WorldUnmanaged.Name}");
        state.RequireForUpdate(state.GetEntityQuery(builder));
        state.RequireForUpdate<GameSceneReady>();
        
    }

    public void OnUpdate(ref SystemState state)
    {
        var commandBuffer = new EntityCommandBuffer(Allocator.Temp);
        foreach (var (id, entity) in SystemAPI.Query<RefRO<Unity.Netcode.NetworkId>>().WithEntityAccess()
                     .WithNone<Unity.Netcode.NetworkStreamInGame>())
        {
            commandBuffer.AddComponent<Unity.Netcode.NetworkStreamInGame>(entity);
            var req = commandBuffer.CreateEntity();
            
            //Cant store in player prefas from the viewModel.
            var playerName = PlayerPrefs.GetString("PlayerName");
            Debug.Log("Seding rpc with name " + playerName);
            var clientJoinRequestRpc = new ClientJoinRequestRpc();
            clientJoinRequestRpc.PlayerName.CopyFromTruncated(playerName);
#if UNITY_EDITOR
            Debug.Log($"PlayerUsernames that i client sent a rpc request {clientJoinRequestRpc.PlayerName}");
#endif
            commandBuffer.AddComponent(req, clientJoinRequestRpc);
            commandBuffer.AddComponent(req, new Unity.Netcode.SendRpcCommandRequest { TargetConnection = entity });
        }

        commandBuffer.Playback(state.EntityManager);
    }
}
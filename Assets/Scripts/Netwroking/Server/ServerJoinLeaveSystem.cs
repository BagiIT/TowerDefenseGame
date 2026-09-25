using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

using Unity.Transforms;
using Random = UnityEngine.Random;

[WorldSystemFilter(WorldSystemFilterFlags.ServerSimulation)]
public partial struct ServerJoinLeaveSystem : ISystem
{
    private ComponentLookup<Unity.Netcode.NetworkId> networkIdFromEntity;
    
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.Enabled = false;
        state.RequireForUpdate<Spawner>();
        var builder = new EntityQueryBuilder(Allocator.Temp)
            .WithAll<ClientJoinRequestRpc>()
            .WithAll<Unity.Netcode.ReceiveRpcCommandRequest>();
        state.RequireForUpdate(state.GetEntityQuery(builder));
        networkIdFromEntity = state.GetComponentLookup<Unity.Netcode.NetworkId>(true);
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        state.Enabled = false;
        var prefab = SystemAPI.GetSingleton<Spawner>().PlayerPrefab;
        var ecb = new EntityCommandBuffer(Allocator.Temp);
        networkIdFromEntity.Update(ref state);

        foreach (var (request,reqSrc, reqEntity) in SystemAPI.Query<RefRO<ClientJoinRequestRpc>,RefRO<Unity.Netcode.ReceiveRpcCommandRequest>>().WithEntityAccess())
        {
            ecb.AddComponent<Unity.Netcode.NetworkStreamInGame>(reqSrc.ValueRO.SourceConnection); 
            var networkId = networkIdFromEntity[reqSrc.ValueRO.SourceConnection];

            var player = ecb.Instantiate(prefab);
            ecb.SetComponent(player, LocalTransform.FromPosition(new float3(Random.Range(-10,+10),0,0)));
            ecb.SetComponent(player, new Unity.Netcode.GhostOwner { NetworkId = networkId.Value });
            //ecb.SetComponent(player, new PlayerName{ Name = request.ValueRO.PlayerName});
            ecb.AppendToBuffer(reqSrc.ValueRO.SourceConnection, new LinkedEntityGroup { Value = player });
            
            ecb.DestroyEntity(reqEntity);
        }
        ecb.Playback(state.EntityManager);
    }

    [BurstCompile]
    public void OnDestroy(ref SystemState state)
    {

    }
}
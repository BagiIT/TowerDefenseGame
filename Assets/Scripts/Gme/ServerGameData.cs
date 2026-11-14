using Unity.Collections;
using Unity.Entities;
using Unity.Netcode;

public struct JoinedClient : IComponentData
{
    public Entity PlayerEntity;
    public FixedString64Bytes PlayerName;
}

public struct ClientsMap : IBufferElementData
{
    public Entity ConnectionEntity;
    public Entity PlayerEntity;
    public NetworkId OwnerNetworkId;
}
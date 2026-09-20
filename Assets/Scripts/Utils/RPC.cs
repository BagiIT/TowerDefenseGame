
using Unity.Collections;
using Unity.NetCode;

public struct ClientJoinRequestRpc : IRpcCommand
{
    public FixedString64Bytes PlayerName;
}
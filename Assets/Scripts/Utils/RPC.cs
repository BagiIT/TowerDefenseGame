
using Unity.Collections;


public struct ClientJoinRequestRpc : Unity.Netcode.IRpcCommand
{
    public FixedString64Bytes PlayerName;
}

using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Netcode;


public struct ClientJoinRequestRpc : Unity.Netcode.IRpcCommand
{
    public FixedString64Bytes PlayerName;
}

public struct ClientBuildRequestRpc : IRpcCommand
{
    public int BuildingIndex;
    public float3 BuildPosition;
    public quaternion BuildRotation;
}

public struct ClientRemoveRequestRpc : IRpcCommand
{
    public Entity EntityToRemove;
}

public struct ClientUpgradeRequestRpc : IRpcCommand
{
    public int IsPathA;
    public Entity TowerEntity;
}

public struct ServerWinnerAnounmentRpc : IRpcCommand
{
    public int WinnerNetworkId;
}

public struct ChangeTargetingModeRpc : IRpcCommand
{
    public int UnitId;
    public byte Mode;
}
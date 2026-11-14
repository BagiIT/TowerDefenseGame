using Unity.Entities;
using Unity.Mathematics;

public struct PathData : IComponentData
{
    public byte FactionPath;
}

public struct PathWaypoint : IBufferElementData
{
    public float3 Position;
}

public struct PathFollower : IComponentData
{
    public int NextWaypointIndex;
    public byte IsComplete;
}



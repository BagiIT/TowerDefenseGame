using Unity.Entities;
using Unity.Mathematics;

public struct PathWaypoint : IBufferElementData
{
    public float3 Position;
}

public struct PathFollower : IComponentData
{
    public int NextWaypointIndex;
    public byte IsComplete;
}



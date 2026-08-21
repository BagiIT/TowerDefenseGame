using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

[BurstCompile]
[UpdateInGroup(typeof(SimulationSystemGroup))]
public partial struct WaypointFollowSystem : ISystem
{
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<PathWaypoint>();
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        // This assumes exactly one entity contains the waypoint buffer.
        Entity pathEntity = SystemAPI.GetSingletonEntity<PathWaypoint>();
        var job = new FollowWaypointsJob
        {
            DeltaTime = SystemAPI.Time.DeltaTime,
            PathEntity = pathEntity,
            WaypointLookup = SystemAPI.GetBufferLookup<PathWaypoint>(true)
        };
        
        state.Dependency = job.ScheduleParallel(state.Dependency);
    }

    [BurstCompile]
    public partial struct FollowWaypointsJob : IJobEntity
    {

        public float DeltaTime;
        public Entity PathEntity;
        [ReadOnly] public BufferLookup<PathWaypoint> WaypointLookup;
        public void Execute(Entity entity ,ref LocalTransform transform, ref PathFollower pathFollower, in Unit unit)
        {
            if (pathFollower.IsComplete != 0)
            {
                return;
            }
            if (!WaypointLookup.TryGetBuffer(
                    PathEntity,
                    out DynamicBuffer<PathWaypoint> waypoints) ||
                waypoints.Length == 0)
            {
                return;
            }

            UnitData data = unit.UnitData.Value;
            
            float remainingMovement = data.MaxSpeed * DeltaTime;
            while (remainingMovement > 0f && pathFollower.NextWaypointIndex < waypoints.Length)
            {
                float3 targetPosition = waypoints[pathFollower.NextWaypointIndex].Position;
                float3 toTarget = targetPosition - transform.Position;
                float distance = math.length(toTarget);

                if (distance <= 0.001f)
                {
                    transform.Position = targetPosition;
                    pathFollower.NextWaypointIndex++;
                    continue;
                }

                float3 direction = toTarget / distance;
                
                transform.Rotation = quaternion.LookRotationSafe(direction,math.up());

                if (remainingMovement < distance)
                {
                    transform.Position += direction * remainingMovement;
                    remainingMovement =0f;
                }
                else
                {
                    transform.Position = targetPosition;
                    remainingMovement -= distance;
                    pathFollower.NextWaypointIndex++;
                }
            }

            if (pathFollower.NextWaypointIndex >= waypoints.Length)
            {
                pathFollower.IsComplete = 1;
            }
        }
    }
}
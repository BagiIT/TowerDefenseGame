using System.IO;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;

[BurstCompile]
[UpdateInGroup(typeof(SimulationSystemGroup))]
[WorldSystemFilter(WorldSystemFilterFlags.ServerSimulation)]
public partial struct WaypointFollowSystem : ISystem
{
    private Entity PathAEntity;
    private Entity PathBEntity;
    
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<PathWaypoint>();
        state.RequireForUpdate<GameIsSimulating>();
    }

    //[BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        if (PathAEntity == Entity.Null || PathBEntity == Entity.Null)
        {
            foreach (var (path,entity) in SystemAPI.Query<RefRO<PathData>>().WithEntityAccess())
            {
                switch ((Faction)path.ValueRO.FactionPath)
                {
                    case Faction.PlayerA:
                        PathAEntity = entity;
                        break;

                    case Faction.PlayerB:
                        PathBEntity = entity;
                        break;
                }
            }
        }
        // This assumes exactly one entity contains the waypoint buffer.
        var job = new FollowWaypointsJob
        {
            DeltaTime = SystemAPI.Time.DeltaTime,
            PathAEntity = PathAEntity,
            PathBEntity = PathBEntity,
            PathData = SystemAPI.GetComponentLookup<PathData>(true),
            WaypointLookup = SystemAPI.GetBufferLookup<PathWaypoint>(true)
        };
        
        state.Dependency = job.ScheduleParallel(state.Dependency);
    }

    //[BurstCompile]
    public partial struct FollowWaypointsJob : IJobEntity
    {
        public float DeltaTime;
     
        public Entity PathAEntity;
        public Entity PathBEntity;
        private Entity PathEntity;
        
        [ReadOnly] public ComponentLookup<PathData> PathData;
        [ReadOnly] public BufferLookup<PathWaypoint> WaypointLookup;
        public void Execute(Entity entity ,ref LocalTransform transform, ref PathFollower pathFollower, in Unit unit, in ActorFaction aFaction)
        {
            if (pathFollower.IsComplete != 0)
            {
                return;
            }

            switch ((Faction)aFaction.Value)
            {
                case  Faction.PlayerA:
                    PathEntity = PathAEntity;
                    break;
                case Faction.PlayerB:
                    PathEntity = PathBEntity;
                    break;
            }
            //Debug.Log($"Faction {(Faction)aFaction.Value} for unti {entity} is Path {PathEntity}");
            if (PathEntity == Entity.Null)
            {
                return;
            }
            if (!WaypointLookup.TryGetBuffer(PathEntity, out DynamicBuffer<PathWaypoint> waypoints) ||
                waypoints.Length == 0)
            {
                return;
            }

            UnitData data = unit.UnitData.Value;
            
            float remainingMovement = data.MaxSpeed * unit.MaxSpeedMultiplier * DeltaTime;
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
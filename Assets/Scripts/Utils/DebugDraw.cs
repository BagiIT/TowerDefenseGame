using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

using Unity.Transforms;
using Unity.VisualScripting;
using UnityEngine;

public class SpatialDatabaseDebug : MonoBehaviour
{
    [Header("Spatial Database")]
    public bool DebugSpatialDatabase = true;
    public Color SpatialDatabaseBoundsColor = Color.cyan;
    public Color SpatialDatabaseCellsColor = Color.cyan;
    public Color SpatialDatabaseOccupiedCellsColor = Color.cyan;
    public int DebugSpatialDatabaseIndex;
    public bool DebugSpatialDatabaseCells = true;
    
    [Header("TowerRange")]
    public bool DebugTowerRange = true;
    public Color TowerRangeColor = Color.green;
    public GameObject tower;
    
    [Header("PathPoints")]
    public bool DebugPathPoints = true;
    public Color PathPointsColor = Color.green;
    public TempPointAuthoring PathManager;

    private void OnDrawGizmos()
    {
        var world = ServerWorld;
        if (world == null || !world.IsCreated)
            return;
        EntityManager entityManager = world.EntityManager;

        entityManager.CompleteAllTrackedJobs();

        HandleDebugSpatialDatabase(entityManager);
        HandleDebugTower(entityManager);
        HandlePathPoints();
    }
    
    private World ServerWorld
    {
        get
        {
            foreach (var world in World.All)
            {
                if (Unity.Netcode.ClientServerWorldExtensions.IsServer(world))
                    return world;
            }

            return null;
        }
    }

    private void HandlePathPoints()
    {
        if(!DebugPathPoints)
            return;
        Gizmos.color = PathPointsColor;
        for (int i = 0; i < PathManager.Waypoints.Length; i++)
        {
            var point =  PathManager.Waypoints[i].position;
            Gizmos.DrawWireSphere(point, 0.2f);
        }
    }


    private void HandleDebugTower(EntityManager entityManager)
    {
        if(!DebugTowerRange)
            return;

        EntityQuery towers = new EntityQueryBuilder(Allocator.Temp).WithAll<Tower>().Build(entityManager);
        if(towers.CalculateEntityCount() <= 0)
            return;

        NativeArray<Entity> towerEntities = towers.ToEntityArray(Allocator.Temp);
        for (int i = 0; i < towerEntities.Length; i++)
        {
            var position = entityManager.GetComponentData<LocalToWorld>(towerEntities[i]).Position;
            var tower = entityManager.GetComponentData<Tower>(towerEntities[i]);
            var detecte = entityManager.GetComponentData<TargetDetection>(towerEntities[i]);
            Gizmos.color = TowerRangeColor;
            Gizmos.DrawWireSphere(position, tower.TowerData.Value.DetectionRange);
            Gizmos.color = Color.darkOrange;
            Gizmos.DrawWireSphere(position, tower.TowerData.Value.AttackRange);
            if (detecte.CurrentTarget != Entity.Null)
            {
                Gizmos.color = Color.blue;
                if (entityManager.HasComponent<LocalToWorld>(detecte.CurrentTarget))
                {
                    Gizmos.DrawCube(entityManager.GetComponentData<LocalToWorld>(detecte.CurrentTarget).Position,
                        Vector3.one);
                }
            }
        }
    }
    
    
    

    private void HandleDebugSpatialDatabase(EntityManager entityManager)
    {
        if (!DebugSpatialDatabase)
            return;

        EntityQuery spatialDatabaseQuery =
            new EntityQueryBuilder(Allocator.Temp)
                .WithAll<SpatialDatabase>()
                .Build(entityManager);

        if (spatialDatabaseQuery.CalculateEntityCount() <= 0)
            return;

        NativeArray<Entity> spatialDatabaseEntities =
            spatialDatabaseQuery.ToEntityArray(Allocator.Temp);

        NativeArray<SpatialDatabase> spatialDatabases =
            spatialDatabaseQuery.ToComponentDataArray<SpatialDatabase>(Allocator.Temp);

        if (DebugSpatialDatabaseIndex >= 0 &&
            DebugSpatialDatabaseIndex < spatialDatabases.Length)
        {
            Entity spatialDatabaseEntity =
                spatialDatabaseEntities[DebugSpatialDatabaseIndex];

            SpatialDatabase spatialDatabase =
                spatialDatabases[DebugSpatialDatabaseIndex];

            DynamicBuffer<SpatialDatabaseCell> cellsBuffer =
                entityManager.GetBuffer<SpatialDatabaseCell>(
                    spatialDatabaseEntity);

            DynamicBuffer<SpatialDatabaseElement> elementsBuffer =
                entityManager.GetBuffer<SpatialDatabaseElement>(
                    spatialDatabaseEntity);

            // Draw grid cells
            if (DebugSpatialDatabaseCells)
            {
                int3 maxCoords = new int3
                {
                    x = spatialDatabase.Grid.CellCountPerDimension.x,
                    y = spatialDatabase.Grid.CellCountPerDimension.y,
                    z = spatialDatabase.Grid.CellCountPerDimension.z,
                };

                float3 cellSize3 =
                    new float3(spatialDatabase.Grid.CellSize);

                float3 minCenter =
                    spatialDatabase.Grid.BoundsMin +
                    (spatialDatabase.Grid.CellSize * 0.5f);

                for (int y = 0; y < maxCoords.y; y++)
                {
                    for (int z = 0; z < maxCoords.z; z++)
                    {
                        for (int x = 0; x < maxCoords.x; x++)
                        {
                            float3 cellCenter =
                                minCenter + new float3
                                {
                                    x = x * spatialDatabase.Grid.CellSize,
                                    y = y * spatialDatabase.Grid.CellSize,
                                    z = z * spatialDatabase.Grid.CellSize,
                                };

                            Gizmos.color =
                                SpatialDatabaseCellsColor;

                            Gizmos.DrawWireCube(
                                cellCenter,
                                cellSize3);

                            int3 cellCoords =
                                new int3(x, y, z);

                            int cellIndex =
                                UniformOriginGrid.GetCellIndexFromCoords(
                                    in spatialDatabase.Grid,
                                    cellCoords);

                            if (cellsBuffer[cellIndex]
                                .GetValidElementsCount() > 0)
                            {
                                Gizmos.color =
                                    SpatialDatabaseOccupiedCellsColor;

                                Gizmos.DrawCube(
                                    cellCenter,
                                    cellSize3);
                            }
                        }
                    }
                }
            }

            // Draw bounds
            Gizmos.color =
                SpatialDatabaseBoundsColor;

            Gizmos.DrawWireCube(
                default,
                new float3(spatialDatabase.Grid.HalfExtents) * 2f);
        }

        spatialDatabaseEntities.Dispose();
        spatialDatabases.Dispose();
    }
}
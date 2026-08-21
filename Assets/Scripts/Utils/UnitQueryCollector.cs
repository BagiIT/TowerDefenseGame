using System.Runtime.CompilerServices;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

public struct UnitQueryCollector : ISpatialQueryCollector
{
    public Entity QuerierEntity;
    public float3 QuerierPosition;
    public byte QuerierTeam;

    public SpatialDatabaseElement ClosestEnemy;
    public float ClosestEnemyDistanceSq;

    public UnitQueryCollector(Entity querierEntity, float3 querierPosition, int querierTeam,float detectionRange)
    {
        QuerierEntity = querierEntity;
        QuerierPosition = querierPosition;
        QuerierTeam = (byte)querierTeam;

        ClosestEnemy = default;
        ClosestEnemyDistanceSq = detectionRange * detectionRange;
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void OnVisitCell(in SpatialDatabaseCell cell, in UnsafeList<SpatialDatabaseElement> elements, out bool shouldEarlyExit)
    {
        shouldEarlyExit = false;
        

        for (int i = cell.StartIndex; i < cell.StartIndex + cell.GetValidElementsCount(); i++)
        {
            SpatialDatabaseElement element = elements[i];

            if (element.Entity == QuerierEntity)
                continue;

            if (element.Team == QuerierTeam)
                continue;

            float distanceSq =
                math.distancesq(
                    QuerierPosition,
                    element.Position);

            if (distanceSq > ClosestEnemyDistanceSq)
                continue;

            ClosestEnemy = element;
            ClosestEnemyDistanceSq = distanceSq;
        }
    }
}

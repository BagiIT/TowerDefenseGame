using System.Runtime.CompilerServices; using Unity.Collections; using Unity.Collections.LowLevel.Unsafe; using Unity.Entities; using Unity.Mathematics; using UnityEngine;

public struct UnitQueryCollector : ISpatialQueryCollector
{
    public Entity QuerierEntity;
    public float3 QuerierPosition;
    public byte QuerierTeam;
    public byte UnitSelectionType;
    public SpatialDatabaseElement ClosestEnemy;
    public float ClosestEnemyDistanceSq;

    public UnitQueryCollector(Entity querierEntity, float3 querierPosition, int querierTeam, float detectionRange,
        byte unitSelectionType)
    {
        QuerierEntity = querierEntity;
        QuerierPosition = querierPosition;
        QuerierTeam = (byte)querierTeam;
        UnitSelectionType = unitSelectionType;
        ClosestEnemy = default;
        ClosestEnemyDistanceSq = detectionRange * detectionRange;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void OnVisitCell(in SpatialDatabaseCell cell, in UnsafeList<SpatialDatabaseElement> elements,
        out bool shouldEarlyExit)
    {
        shouldEarlyExit = false;
        for (int i = cell.StartIndex; i < cell.StartIndex + cell.GetValidElementsCount(); i++)
        {
            SpatialDatabaseElement element = elements[i];
            if (element.Team == QuerierTeam && element.Team >=2)
            {
                float distSq = math.distancesq(QuerierPosition, element.Position);
                if (distSq < ClosestEnemyDistanceSq)
                {
                    if (element.Entity.Index != QuerierEntity.Index)
                    {
                        ClosestEnemy = element;
                        ClosestEnemyDistanceSq = distSq;
                        shouldEarlyExit = true;
                        break;
                    }
                }
            }
        }
    }
}
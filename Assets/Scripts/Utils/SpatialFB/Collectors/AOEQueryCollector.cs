using System.Runtime.CompilerServices; 
using Unity.Collections; 
using Unity.Collections.LowLevel.Unsafe; 
using Unity.Entities; 
using Unity.Mathematics; 
using UnityEngine;

public struct AoeQueryCollector : ISpatialQueryCollector
{
    public Entity QuerierEntity;
    public float3 QuerierPosition;
    public byte QuerierTeam;
    
    public FixedList4096Bytes<Entity> EnemiesInRange;
    public bool Overflow;

    public int Counter;

    private readonly float _attackRangeSq;
    
    public AoeQueryCollector(Entity querierEntity, float3 querierPosition, int querierTeam, float _attackRange)
    {
        QuerierEntity = querierEntity;
        QuerierPosition = querierPosition;
        QuerierTeam = (byte)querierTeam;

        EnemiesInRange = default;
        Overflow = false;
        Counter = 0;
        _attackRangeSq = _attackRange * _attackRange;
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void OnVisitCell(in SpatialDatabaseCell cell, in UnsafeList<SpatialDatabaseElement> elements, out bool shouldEarlyExit)
    {
        shouldEarlyExit = false;

        for (int i = cell.StartIndex; i < cell.StartIndex + cell.GetValidElementsCount(); i++)
        {
            Counter++;
            SpatialDatabaseElement element = elements[i];
            
            if (element.Team == QuerierTeam && element.Team >= 2)
            {
                float disSq = math.distancesq(QuerierPosition, element.Position);
                if (disSq < _attackRangeSq)
                {
                    if (element.Entity.Index != QuerierEntity.Index)
                    {
                        if (EnemiesInRange.Length == EnemiesInRange.Capacity)
                        {
                            Overflow = true;
                            shouldEarlyExit = true;
                            return;
                        }
                        EnemiesInRange.Add(element.Entity);
                    }
                }
            }
        }
    }
}

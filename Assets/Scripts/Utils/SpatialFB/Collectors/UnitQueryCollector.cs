using System.Runtime.CompilerServices; 
using Unity.Collections; 
using Unity.Collections.LowLevel.Unsafe; 
using Unity.Entities; 
using Unity.Mathematics; 
using UnityEngine;

public struct UnitQueryCollector : ISpatialQueryCollector
{
    public Entity QuerierEntity;
    public float3 QuerierPosition;
    public byte QuerierTeam;
    public byte UnitSelectionType;
    public SpatialDatabaseElement ClosestEnemy;
    public float ClosestEnemyDistanceSq;
    
    private readonly float _detectionRangeSq;
    private float _lowestHealth;
    private readonly ComponentLookup<Health> _healthLookup;

    public UnitQueryCollector(Entity querierEntity, float3 querierPosition, int querierTeam, float detectionRange,
        byte unitSelectionType, ComponentLookup<Health> healthLookup)
    {
        QuerierEntity = querierEntity;
        QuerierPosition = querierPosition;
        QuerierTeam = (byte)querierTeam;
        UnitSelectionType = unitSelectionType;
        ClosestEnemy = default;
        _detectionRangeSq = detectionRange * detectionRange;
        
        ClosestEnemyDistanceSq = unitSelectionType == 2 ? -1f : _detectionRangeSq;
        _lowestHealth = float.PositiveInfinity;
        _healthLookup = healthLookup;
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

                if (distSq < _detectionRangeSq)
                {
                    if (element.Entity.Index != QuerierEntity.Index)
                    {
                        switch (UnitSelectionType)
                        {
                            case 1: //Closest first
                                if (distSq < ClosestEnemyDistanceSq)
                                {
                                    ClosestEnemy = element;
                                    ClosestEnemyDistanceSq = distSq;
                                }
                                break;
                            case 2: //Furthest first
                                if (distSq > ClosestEnemyDistanceSq)
                                {
                                    ClosestEnemy = element;
                                    ClosestEnemyDistanceSq = distSq;
                                }
                                break;
                            case 3: //first one
                                ClosestEnemy = element;
                                ClosestEnemyDistanceSq = distSq;
                                shouldEarlyExit = true;
                                break;
                            case 4: //lowestHealth
                                if (_healthLookup.TryGetComponent(element.Entity, out Health health))
                                {
                                    if (health.CurrentHealth > 0f && health.CurrentHealth < _lowestHealth)
                                    {
                                        ClosestEnemy = element;
                                        ClosestEnemyDistanceSq = distSq;
                                        _lowestHealth = health.CurrentHealth;
                                    }
                                }
                                break;
                            case 5: //all in range handled in the attack system
                                //here same as first one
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
}
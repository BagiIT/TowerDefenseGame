using System;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

[Serializable]
public struct TowerData
{
    [Header("General")] 
    public float DetectionRange;
    public float AttackRange;
    public float AttackDelay;
    public float AttackDamage;
    public float DotProdThresholdForTargetInSight;
    public float DetectionInterval;
    
    public UnitSelectionType SelectionType;
    
    
    public int ProjectilesPerShoot;
    
    [Header("Construction")]
    public float ResourcesCost;
    public float BuildTime;
    
    [Header("VFX")] 
    public float tempValue;
    
    

    public static TowerData Default()
    {
        return new TowerData
        {
            DetectionRange = 4f,
            AttackRange = 2f,
            AttackDelay = 1f,
            AttackDamage = 1f,
            DotProdThresholdForTargetInSight = 0.5f,
            DetectionInterval = 1f,
            
            ProjectilesPerShoot = 1,
            
            SelectionType = UnitSelectionType.None,
            ResourcesCost = 1f,
            BuildTime = 1f,
            
            tempValue = 1f
        };
    }
}

[System.Serializable]
public class TowerDataObject : IBlobAuthoring<TowerData>
{
    public TowerData Data = TowerData.Default();
    public void BakeToBlobData(ref TowerData data, ref BlobBuilder builder)
    {
        data = Data;
    }
}

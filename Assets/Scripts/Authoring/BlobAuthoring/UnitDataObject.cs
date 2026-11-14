using System;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

[Serializable]
public struct UnitData
{
    [Header("General Movement")]
    public float MaxSpeed;
    public float Acceleration;
    
    
    
    [Header("Construction")] 
    public float Value;
    public float3 ResourcesCost;
    public float BuildTime;
    public float KillScore;

    [Header("VFX")] 
    public float tempValue;

    public static UnitData Default()
    {
        return new UnitData
        {
            Value = 1f,

            MaxSpeed = 2f,
            Acceleration = 1f,
            ResourcesCost = new float3(1f, 1f, 1f),
            BuildTime = 1f,
            KillScore = 1f,

            tempValue = 0f
        };
    }
}

[System.Serializable]
public class UnitDataObject : IBlobAuthoring<UnitData>
{
    public UnitData Data = UnitData.Default();
    
    public void BakeToBlobData(ref UnitData data, ref BlobBuilder builder)
    {
        data = Data;
    }
}

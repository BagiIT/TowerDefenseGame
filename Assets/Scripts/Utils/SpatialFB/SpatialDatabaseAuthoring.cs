using System;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

class SpatialDatabaseAuthoring : MonoBehaviour
{
    public float3 HalfExtents = 100f;
    public int Subdivisions = 3;
    public int InitialCellOpacity = 256;

    public bool DebugCells = false;
}

class SpatialDatabaseAuthoringBaker : Baker<SpatialDatabaseAuthoring>
{
    public override void Bake(SpatialDatabaseAuthoring authoring)
    {
        Entity entity = GetEntity(TransformUsageFlags.None);

        SpatialDatabase spatialDatabase = new SpatialDatabase();
        DynamicBuffer<SpatialDatabaseCell> cellsBuffer = AddBuffer<SpatialDatabaseCell>(entity);
        DynamicBuffer<SpatialDatabaseElement> elementsBuffer = AddBuffer<SpatialDatabaseElement>(entity);
        
        SpatialDatabase.Initialize(authoring.HalfExtents,authoring.Subdivisions,authoring.InitialCellOpacity,ref spatialDatabase, ref cellsBuffer,ref elementsBuffer);
        AddComponent(entity, spatialDatabase);
    }
}

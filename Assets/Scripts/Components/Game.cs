using Unity.Entities;
using Unity.Mathematics;
using Unity.Netcode;

public struct SpatialDatabaseSingleton : IComponentData
{
    public Entity TargetableSpatialDatabase;
}

public struct BuildCatalogEntry : IBufferElementData
{
    public int BuildingId;
    public Entity Prefab;
    public Entity PrefabHologram;
    public byte IsUnlocked;
}
[InternalBufferCapacity(64)]
public struct VFXBulletRequestEnty : IBufferElementData
{
    [GhostField] public float3 Start;
    [GhostField] public float3 End;
    [GhostField] public float3 Colour;
}
[InternalBufferCapacity(64)]
public struct VFXExplosionRequestEnty : IBufferElementData
{
    [GhostField] public float3 Position;
    [GhostField] public float Scale;
}



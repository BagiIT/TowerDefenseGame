using Unity.Entities;

public struct ActorType : IComponentData
{
    public byte Type;
    
    // Ships
    public const byte Turret = 0;
    public const byte Enemy = 1;
}

public struct Targetable : IComponentData
{ }

public struct EntityName : IComponentData
{
    public BlobAssetReference<EntityNameBlobData> NameData;
}

public struct EntityNameBlobData
{
    public BlobString Name;
}

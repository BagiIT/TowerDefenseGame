using Unity.Entities;
using Unity.Netcode;

public enum Faction : byte
{
    None,
    Server,
    PlayerA,
    PlayerB,
}

public struct ActorFaction : IComponentData
{
    [GhostField] public Faction Value;
}

public struct ActorType : IComponentData
{
    public byte Type;
    
    // Ships
    public const byte Turret = 0;
    public const byte Enemy = 1;
}

public struct RangeVisualEntity : IComponentData
{
    public Entity Value;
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

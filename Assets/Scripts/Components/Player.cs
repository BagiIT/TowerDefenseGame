using Unity.Entities;
using Unity.Mathematics;
using Unity.Netcode;

public struct PlayerTag : IComponentData{}

public struct PlayerHover : IComponentData
{
    public Entity HoverEntity;
}

public struct PlayerInpuData : IInputComponentData
{
    public InputEvent LeftMouseButtonPressed;
    public bool LeftMouseButtonHold;
    public InputEvent RightMouseButtonPressed;
    public bool RightMouseButtonHold;
}

public struct PlayerAction : IComponentData
{
    public byte Action;
    public int SelectedBuildingIndex;
    public Entity ActiveHologram;
}

public struct PlayerCurrency : IComponentData
{
    public float Value;
}

public struct PlayerBuildCatalogEntry : IBufferElementData
{
    public int BuildingId;
    public Entity Prefab;
    public Entity PrefabHologram;
    public byte IsUnlocked;
}

public struct PlayerMouseData : IComponentData
{
    public bool IsValid;
    public float2 MousePosition;
    public float3 MouseToWorld;

    public int2 TileCoord;
    
    public Entity HoverEntity;
    
}


public enum PlayerActionList : byte
{
    None = 0,
    Build = 1,
    Remove = 2,
    Upgrade = 3,
}


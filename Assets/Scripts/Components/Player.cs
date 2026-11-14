using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Netcode;

public struct PlayerTag : IComponentData{}

public struct PlayerInpuData : IInputComponentData
{
    public InputEvent LeftMouseButtonPressed;
    public bool LeftMouseButtonHold;
    public InputEvent RightMouseButtonPressed;
    public bool RightMouseButtonHold;

    public byte SnapToGridHold;
}

public struct PlayerAction : IComponentData
{
    public byte Action;
    public int SelectedBuildingIndex;
    public Entity ActiveHologram;
}

public struct PlayerCurrency : IComponentData
{
   [GhostField]public float Value;
}

public struct PlayerMouseData : IComponentData
{
    public bool IsValid;
    public float2 MousePosition;
    public float3 MouseToWorld;

    public int2 TileCoord;
    
    public Entity HoverEntity;
    
}

public struct PlayerName : IComponentData
{
    [GhostField] public FixedString64Bytes Name;
}


public enum PlayerActionList : byte
{
    None = 0,
    Build = 1,
    Remove = 2,
    Upgrade = 3,
}


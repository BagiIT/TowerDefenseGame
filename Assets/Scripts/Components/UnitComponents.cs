using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Netcode;

public enum UnitSelectionType : byte
{
    None = 0,
    Closest = 1,
    Furthest = 2,
    FirstInRange =3,
    LowestHealth = 4,
    AllInRange = 5,
}


public struct Unit : IComponentData
{
    public float3 Velocity;
    
    public Entity NavigationTargetEntity;
    public float3 NavigationTargetPosition;
    public float NavigationTargetRadius;

    public Entity TargetPlayerEntity;
    
    public float MaxSpeedMultiplier;
    
    public BlobAssetReference<UnitData> UnitData;
}

public struct TargetDetection : IComponentData
{
    public Entity CurrentTarget;
    public UnitSelectionType SelectionType; //0 - closest, 1- furtherst, 2- first in range, 3 - lowest health... 
    public float DetectionTimer;
}

public struct AttackCooldown : IComponentData
{
    public float AttackTimer;
}

public struct AttackRange : IComponentData
{
    [GhostField] public float RangeMultiplier;
    [GhostField]public float Range;
}

public struct Tower : IComponentData
{
    public BlobAssetReference<TowerData> TowerData;
}

public struct TowerUpgrade : IComponentData
{
    public BlobAssetReference<TowerUpgradeData> TowerUpgradeData;
}

public struct TowerUpgradeStats : IComponentData
{
    [GhostField]public int PathAIndex;
    [GhostField]public int PathBIndex;
}

public struct DirectAttack : IComponentData
{
    [GhostField]public float DamageMultiplier;
}
public struct ProjectileAttack : IComponentData
{
    public Entity ProjectilePrefab;
    [GhostField]public float ProjectilesPerShotMultiplier;
    [GhostField]public float ProjectileSpeedMultiplier;
    [GhostField]public float DamageMultiplier;
}

public struct AOE_Attack : IComponentData
{
    [GhostField]public float DamageMultiplier;
    public float Radius;
}

public struct Attacker : IComponentData
{
    public float AttackTimer;
    public float DetectionTimer;
    public byte TargetIsTower;
    [GhostField]public float DamageMultiplier;
    
}

public struct Hologram : IComponentData{}



public struct ExecuteAttack : IComponentData, IEnableableComponent
{ }
public struct Initialize : IComponentData, IEnableableComponent
{ }

public struct Selected : IComponentData ,IEnableableComponent{}

using Unity.Entities;
using Unity.Mathematics;

public struct Unit : IComponentData
{
    public float3 Velocity;
    
    public Entity NavigationTargetEntity;
    public float3 NavigationTargetPosition;
    public float NavigationTargetRadius;

    public float MaxSpeedMultiplier;
    
    public BlobAssetReference<UnitData> UnitData;
}

public struct TargetDetection : IComponentData
{
    public Entity CurrentTarget;
    public byte UnitSelectionType; //0 - closest, 1- furtherst, 2- first in range, 3 - lowest health... 
    
    public float DetectionTimer;
}

public struct AttackCooldown : IComponentData
{
    public float AttackTimer;
}

public struct Tower : IComponentData
{
    public BlobAssetReference<TowerData> TowerData;
}

public struct ProjectileAttack : IComponentData
{
    public Entity ProjectilePrefab;
    public float ProjectilesPerShotMultiplier;
    public float ProjectileSpeedMultiplier;
    public float DamageMultiplier;
}

public struct Attacker : IComponentData
{
    public float AttackTimer;
    public float DetectionTimer;
    public byte TargetIsTower;
    public float DamageMultiplier;
    
}



public struct ExecuteAttack : IComponentData, IEnableableComponent
{ }
public struct Initialize : IComponentData, IEnableableComponent
{ }

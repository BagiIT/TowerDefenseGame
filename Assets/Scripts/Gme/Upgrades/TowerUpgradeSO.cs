using System;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;

[CreateAssetMenu(menuName = "Tower/Upgrades/Tower Upgrade SO", fileName = "TowerUpgradeSO")]
public class TowerUpgradeSO : ScriptableObject
{
    public string Name;
    public float ResourceCost;

    public TowerUpgradeEffectData Effects;
}

[Serializable]
public struct TowerUpgradeEffectData
{
    public float DamageBonus;
    public float RnageBonus;
    public float AttackSpeedBonus;
}

public struct TowerUpgradeDefinition
{
    public FixedString64Bytes Name;
    public float ResourceCost;
    public TowerUpgradeEffectData Effects;
}

public struct TowerUpgradeData
{
    public BlobArray<TowerUpgradeDefinition> PathA;
    public BlobArray<TowerUpgradeDefinition> PathB;
}

[Serializable]
public class TowerUpgradeDataObj : IBlobAuthoring<TowerUpgradeData>
{
    
    public TowerUpgradeSO[] PathA;
    public TowerUpgradeSO[] PathB;

    public void BakeToBlobData(
        ref TowerUpgradeData data,
        ref BlobBuilder builder)
    {
        BakePath(PathA, ref data.PathA, ref builder);
        BakePath(PathB, ref data.PathB, ref builder);
    }

    private static void BakePath(
        TowerUpgradeSO[] source,
        ref BlobArray<TowerUpgradeDefinition> destination,
        ref BlobBuilder builder)
    {
        int count = source?.Length ?? 0;
        var entries = builder.Allocate(ref destination, count);

        for (int i = 0; i < count; i++)
        {
            var upgrade = source[i];

            if (upgrade == null)
                throw new InvalidOperationException($"Upgrade slot {i} is empty.");

            entries[i] = new TowerUpgradeDefinition
            {
                Name =  upgrade.Name,
                ResourceCost = upgrade.ResourceCost,
                Effects = upgrade.Effects
            };
        }
    }
}

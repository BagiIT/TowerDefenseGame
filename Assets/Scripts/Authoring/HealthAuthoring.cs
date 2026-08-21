using Unity.Entities;
using UnityEngine;

public struct Health : IComponentData
{
    public float MaxHealth;
    public float CurrentHealth;
    public bool IsDead => CurrentHealth <= 0;
}
class HealthAuthoring : MonoBehaviour
{
    public float Health;
}

class HealthAuthoringBaker : Baker<HealthAuthoring>
{
    public override void Bake(HealthAuthoring authoring)
    {
        var e = GetEntity(TransformUsageFlags.None);
        AddComponent(e, new Health{MaxHealth = authoring.Health,CurrentHealth = authoring.Health});
    }
}

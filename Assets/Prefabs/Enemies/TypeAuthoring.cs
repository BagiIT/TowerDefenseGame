using Unity.Entities;
using UnityEngine;
using UnityEngine.PlayerLoop;

class TypeAuthoring : MonoBehaviour
{
    public bool IsTargetableByAttacks = true;
}

class TypeAuthoringBaker : Baker<TypeAuthoring>
{
    public override void Bake(TypeAuthoring authoring)
    {
        byte actorType = 0;

        if (authoring.gameObject.GetComponent<TowerAuthoring>() != null)
        {
            actorType = ActorType.Turret;
        }
        else
        {
            actorType = ActorType.Enemy;
        }
        
        Entity e =GetEntity(TransformUsageFlags.None);
        AddComponent(e, new ActorType
        {
            Type = actorType,
        });
        if (authoring.IsTargetableByAttacks)
        {
            AddComponent(e,new Targetable());
        }
    }
}

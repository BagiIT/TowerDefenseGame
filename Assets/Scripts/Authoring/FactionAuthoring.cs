using Unity.Entities;
using UnityEngine;

class FactionAuthoring : MonoBehaviour
{
    public Faction Faction;
}

class FactionAuthoringBaker : Baker<FactionAuthoring>
{
    public override void Bake(FactionAuthoring authoring)
    {
        Entity e = GetEntity(TransformUsageFlags.Dynamic);
        AddComponent(e, new ActorFaction
        {
            Value =  authoring.Faction
        });
    }
}

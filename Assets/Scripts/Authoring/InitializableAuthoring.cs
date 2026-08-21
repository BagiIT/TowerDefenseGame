using Unity.Entities;
using UnityEngine;

public class InitializableAuthoring : MonoBehaviour
{
    class Baker : Baker<InitializableAuthoring>
    {
        public override void Bake(InitializableAuthoring authoring)
        {
            Entity entity = GetEntity(TransformUsageFlags.None);
            AddComponent(entity, new Initialize());
            SetComponentEnabled<Initialize>(entity, true);
        }
    }
}
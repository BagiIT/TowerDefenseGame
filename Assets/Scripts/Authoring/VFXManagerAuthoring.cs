using Unity.Entities;
using UnityEngine;

public class VFXManagerAuthoring : MonoBehaviour
{
    class VFXBaker : Baker<VFXManagerAuthoring>
    {
        public override void Bake(VFXManagerAuthoring authoring)
        {
            var e = GetEntity(TransformUsageFlags.None);
            AddBuffer<VFXBulletRequestEntry>(e);
            AddBuffer<VFXExplosionRequestEntry>(e);
            AddBuffer<VFXElectricalRequestEntry>(e);
        }
    }
}

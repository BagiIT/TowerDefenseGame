using Unity.Entities;
using UnityEngine;

public class EnemyPathAuthoring : MonoBehaviour
{
    class Baker : Baker<EnemyPathAuthoring>
    {
        public override void Bake(EnemyPathAuthoring authoring)
        {
            Entity entity = GetEntity(authoring, TransformUsageFlags.Dynamic);
            
            AddComponent(entity,new PathFollower
            {
                NextWaypointIndex = 0,
                IsComplete = 0
            });
        }
    }
}
    
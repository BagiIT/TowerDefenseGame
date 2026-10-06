using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

public class TempPointAuthoring : MonoBehaviour
{
    public Transform[] Waypoints;
    public Faction FactionPath;
}

class TempPointAuthoringBaker : Baker<TempPointAuthoring>
{
    public override void Bake(TempPointAuthoring authoring)
    {
        var e = GetEntity(TransformUsageFlags.None);
        AddComponent(e, new PathData
        {
            FactionPath = (byte)authoring.FactionPath,
            
        });
        var path = AddBuffer<PathWaypoint>(e);
        for (int i = 0; i < authoring.Waypoints.Length; i++)
        {
            path.Add(new PathWaypoint
            {
                Position = authoring.Waypoints[i].position
            });
        }
    }
}

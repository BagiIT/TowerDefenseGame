using Unity.Entities;
using Unity.Netcode;
using Unity.Physics;
using Unity.Physics.Systems;
using UnityEngine;

[WorldSystemFilter(WorldSystemFilterFlags.ServerSimulation)]
public partial struct ServerSystem : ISystem
{
    public void OnCreate(ref SystemState state)
    {
    }

    public void OnUpdate(ref SystemState state)
    {
        
    }
}
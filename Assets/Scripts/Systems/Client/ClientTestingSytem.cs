using Unity.Burst;
using Unity.Entities;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Samples.HelloNetcode.Systems.Client
{
    [WorldSystemFilter(WorldSystemFilterFlags.ClientSimulation)]
    public partial struct ClientTestingSytem : ISystem
    {
        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            /*
            foreach (var (trag, companionComponent) in SystemAPI.Query<Tower,DynamicBuffer<LinkedEntityGroup>>())
            {
                foreach (var child in companionComponent)
                {
                    if (state.EntityManager.HasComponent<CompanionComponent<DecalProjector>>(child.Value))
                    {
                        var proj = state.EntityManager.GetComponentDataRW<CompanionComponent<DecalProjector>>(child.Value);
                        proj.ValueRW.CompanionRef.Value.size = new Vector3(UnityEngine.Random.Range(1f, 100f),UnityEngine.Random.Range(1f, 100f), 1f
                            );
                        break;
                    }
                }
            }*/
        }

        [BurstCompile]
        public void OnDestroy(ref SystemState state)
        {

        }
    }
}
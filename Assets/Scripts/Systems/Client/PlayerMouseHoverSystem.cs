using Unity.Entities;
using Unity.Mathematics;
using Unity.Netcode;
using Unity.Physics;
using UnityEngine;
using UnityEngine.InputSystem;


[WorldSystemFilter(WorldSystemFilterFlags.ClientSimulation)]
[UpdateInGroup(typeof(SimulationSystemGroup))]
public partial class PlayerMouseHoverSystem : SystemBase
{
    private Entity _lastHitEntity;
    private Camera cam;
    
    
    public void OnCreate(ref SystemState state)
    {
        _lastHitEntity = Entity.Null;
        RequireForUpdate<Config>();
        RequireForUpdate<GameIsSimulating>();
    }

    protected override void OnUpdate()
    {
        if(Mouse.current == null)
            return;
        
        foreach (var (playerTag, playerMouseData, playerInpuData, playerAction, entity) in
                 SystemAPI.Query<RefRO<PlayerTag>, RefRW<PlayerMouseData>, RefRW<PlayerInpuData>, RefRW<PlayerAction>>()
                     .WithAll<Unity.Netcode.GhostOwnerIsLocal>().WithEntityAccess())
        {
            if(cam == null)
                cam = Camera.main;
            
            Config config = SystemAPI.GetSingleton<Config>();
            PhysicsWorldSingleton ph = SystemAPI.GetSingleton<PhysicsWorldSingleton>();
            
            UnityEngine.Ray screenRay = cam.ScreenPointToRay(Mouse.current.position.ReadValue());
            bool pointerBlocked = UIInputState.PointerOverClickable;

            uint layer;
            if (playerAction.ValueRO.Action == (byte)PlayerActionList.Build)
            {
                layer = config.BuildSurfaceLayers;
            }
            else if (playerAction.ValueRO.Action == (byte)PlayerActionList.Remove)
            {
                layer = config.RemoveHoverLayers;
            }
            else
            {
                layer = config.MouseHoverLayers;
            }
                
            
            RaycastInput input = new RaycastInput
            {
                Start = screenRay.origin,
                End = screenRay.origin + screenRay.direction * 1000f,
                Filter = new CollisionFilter
                {
                    BelongsTo = ~0u,
                    CollidesWith = layer,
                    GroupIndex = 0
                }
                //Filter = CollisionFilter.Default
            };
            
            if (!pointerBlocked && ph.CollisionWorld.CastRay(input, out Unity.Physics.RaycastHit hit))
            {
                float3 worldPos = hit.Position;
                Entity hitEntity = hit.Entity;

                float localX = worldPos.x / config.GridCellSize;
                float localZ = worldPos.z / config.GridCellSize;

                int tileX = Mathf.FloorToInt(localX);
                int tileZ = Mathf.FloorToInt(localZ);

                playerMouseData.ValueRW.IsValid = true;
                playerMouseData.ValueRW.MouseToWorld = worldPos;
                playerMouseData.ValueRW.TileCoord = new int2(tileX, tileZ);
                playerMouseData.ValueRW.HoverEntity = hitEntity;
                return;
            }
            else
            {
                EntityManager.SetComponentData(entity, new PlayerMouseData());
                return;
            }
        }
    }
}
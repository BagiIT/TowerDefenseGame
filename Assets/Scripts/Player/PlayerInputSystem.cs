using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Netcode;
using Unity.Physics;
using UnityEngine;
using UnityEngine.InputSystem;

[WorldSystemFilter(WorldSystemFilterFlags.ClientSimulation)]
[UpdateInGroup(typeof(GhostInputSystemGroup))]
public partial class PlayerInputSystem : SystemBase
{
    private Entity _lastHitEntity;
    private Camera cam;
    
    private PlayerHover  _playerHover;
    private Entity _player;

    public InputSystem_Actions Input;
    
    protected override void OnCreate()
    {
        _lastHitEntity = Entity.Null;
        RequireForUpdate<Config>();
        RequireForUpdate<GameIsSimulating>();
        base.OnCreate();
    }

    protected override void OnStartRunning()
    {
        foreach (var playerTag in SystemAPI.Query<PlayerTag>().WithAll<Unity.Netcode.GhostOwnerIsLocal>())
        {
            cam = Camera.main;

            foreach (var (tag, hover, e) in SystemAPI.Query<RefRO<PlayerTag>, PlayerHover>().WithEntityAccess())
            {
                _playerHover = hover;
                _player = e;
                break;
            }

            //input setup
            Input = new InputSystem_Actions();
            Input.Enable();
            Input.Player.Enable();


            //other game stuff
            Application.targetFrameRate = 72;

            Events.OnButtonClick += OnUiButtonClick;
        }
        base.OnStartRunning();
    }
    protected override void OnStopRunning()
    {
        Events.OnButtonClick -= OnUiButtonClick;
    }

    private void OnUiButtonClick(int obj)
    {
        foreach (var (tag,action) in SystemAPI.Query<PlayerTag,RefRW<PlayerAction>>().WithAll<Unity.Netcode.GhostOwnerIsLocal>())
        {
            if (action.ValueRW.SelectedBuildingIndex == obj)
                return;
            action.ValueRW.Action = (byte)PlayerActionList.Build;
            action.ValueRW.SelectedBuildingIndex = obj;
        }
    }

    protected override void OnUpdate()
    {
        foreach (var (playerTag,playerMouseData,playerInpuData,playerAction,entity) in 
                 SystemAPI.Query<RefRO<PlayerTag>,RefRW<PlayerMouseData>,RefRW<PlayerInpuData>,RefRW<PlayerAction>>().WithAll<Unity.Netcode.GhostOwnerIsLocal>().WithEntityAccess())
        {
            if (cam == null)
                return;

            Config config = SystemAPI.GetSingleton<Config>();
            PhysicsWorldSingleton ph = SystemAPI.GetSingleton<PhysicsWorldSingleton>();

            UnityEngine.Ray screenRay = cam.ScreenPointToRay(Mouse.current.position.ReadValue());

            bool pointerBlocked = UIInputState.PointerOverClickable;

            PlayerMouseData hover = new PlayerMouseData
            {
                IsValid = false,
                MousePosition = float2.zero,
                MouseToWorld = float3.zero,
                TileCoord = int2.zero,
            };

            RaycastInput input = new RaycastInput
            {
                Start = screenRay.origin,
                End = screenRay.origin + screenRay.direction * 1000f,
                Filter = new CollisionFilter
                {
                    BelongsTo = ~0u,
                    CollidesWith = config.MouseHoverLayers,
                    GroupIndex = 0
                }
            };

            if (!pointerBlocked && ph.CastRay(input, out Unity.Physics.RaycastHit hit))
            {
                float3 worldPos = hit.Position;
                Entity hitEntity = hit.Entity;

                float localX = worldPos.x / config.GridCellSize;
                float localZ = worldPos.z / config.GridCellSize;

                int tileX = Mathf.FloorToInt(localX);
                int tileZ = Mathf.FloorToInt(localZ);

                hover.IsValid = true;
                hover.MouseToWorld = worldPos;
                hover.TileCoord = new int2(tileX, tileZ);
                hover.HoverEntity = hitEntity;
            }

            EntityManager.SetComponentData(entity, hover);

            bool isLeftMouseButtonHold = Mouse.current.leftButton.isPressed;
            bool isRightMouseButtonHold = Mouse.current.rightButton.isPressed;

            if(Mouse.current.leftButton.wasPressedThisFrame)
                playerInpuData.ValueRW.LeftMouseButtonPressed.Set();
            if(Mouse.current.rightButton.wasPressedThisFrame)
                playerInpuData.ValueRW.RightMouseButtonPressed.Set();

            playerInpuData.ValueRW.LeftMouseButtonHold = isLeftMouseButtonHold;
            playerInpuData.ValueRW.RightMouseButtonHold = isRightMouseButtonHold;
            

            if (Keyboard.current.digit1Key.wasPressedThisFrame)
            {
                if (playerAction.ValueRO.Action != (byte)PlayerActionList.None)
                {
                    playerAction.ValueRW.Action = (byte)PlayerActionList.None;
                    playerAction.ValueRW.SelectedBuildingIndex = -1;
                    return;
                }
            }

            if (Keyboard.current.xKey.wasPressedThisFrame)
            {
                playerAction.ValueRW.Action = (byte)PlayerActionList.None;
                playerAction.ValueRW.SelectedBuildingIndex = -1;
                playerAction.ValueRW.Action = (byte)PlayerActionList.Remove;
            }

            if (Keyboard.current.xKey.wasPressedThisFrame)
            {
                VFXBulletSingleton vfxBulletSingletonSingleton = SystemAPI.GetSingletonRW<VFXBulletSingleton>().ValueRW;

                vfxBulletSingletonSingleton.Manager.AddRequest(new VFXBulletRequest
                {
                    Start = Vector3.zero,
                    End = Vector3.zero + Vector3.forward * 10f,
                    Color = new Vector3(120, 120, 0)
                });
            }
        }
    }
}
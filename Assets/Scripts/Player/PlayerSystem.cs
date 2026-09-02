using System.Xml;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

partial class PlayerSystem : SystemBase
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

        if (!SystemAPI.HasSingleton<PlayerMouseData>())
        {
            Entity e = EntityManager.CreateEntity(typeof(PlayerMouseData));
            EntityManager.SetName(e, "PlayerMouseData");
        }
    }

    protected override void OnStartRunning()
    {
        cam = Camera.main;
        
        foreach (var (tag, hover,e) in SystemAPI.Query<RefRO<PlayerTag>, PlayerHover>().WithEntityAccess())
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
        Application.targetFrameRate = 60;
        Cursor.lockState = CursorLockMode.Confined;
        Cursor.visible = true;

        Events.OnButtonClick += OnUiButtonClick;

        base.OnStartRunning();
    }

    protected override void OnStopRunning()
    {
        Events.OnButtonClick -= OnUiButtonClick;
    }

    private void OnUiButtonClick(int obj)
    {
        var action = SystemAPI.GetSingletonRW<PlayerAction>();
        if(action.ValueRW.SelectedBuildingIndex == obj)
            return;
        action.ValueRW.Action = (byte)PlayerActionList.Build;
        action.ValueRW.SelectedBuildingIndex = obj;
    }

    protected override void OnUpdate()
    {
        if(cam == null)
            return;
        
        Config config = SystemAPI.GetSingleton<Config>();
        Entity hoverEntity = SystemAPI.GetSingletonEntity<PlayerMouseData>();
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
        
        EntityManager.SetComponentData(hoverEntity, hover);
        
        bool isLeftMouseButtonPressed = Mouse.current.leftButton.wasPressedThisFrame;
        bool isLeftMouseButtonHold = Mouse.current.leftButton.isPressed;
        bool isRightMouseButtonPressed = Mouse.current.rightButton.wasPressedThisFrame;
        bool isRightMouseButtonHold = Mouse.current.rightButton.isPressed;
        
        SystemAPI.SetSingleton<PlayerInpuData>(new PlayerInpuData
        {
            LeftMouseButtonHold = isLeftMouseButtonHold,
            RightMouseButtonHold = isRightMouseButtonHold,
            LeftMouseButtonPressed = isLeftMouseButtonPressed,
            RightMouseButtonPressed = isRightMouseButtonPressed,
        });
        
        if (Keyboard.current.digit1Key.wasPressedThisFrame)
        {
            var action = SystemAPI.GetSingletonRW<PlayerAction>();
            if (action.ValueRO.Action != (byte)PlayerActionList.None)
            {
                action.ValueRW.Action = (byte)PlayerActionList.None;
                action.ValueRW.SelectedBuildingIndex = -1;
                return;
            }
        }

        if (Keyboard.current.xKey.wasPressedThisFrame)
        {
            var action = SystemAPI.GetSingletonRW<PlayerAction>();
            action.ValueRW.Action = (byte)PlayerActionList.None;
            action.ValueRW.SelectedBuildingIndex = -1;
            action.ValueRW.Action = (byte)PlayerActionList.Remove;
        }

        if (Keyboard.current.xKey.wasPressedThisFrame)
        {
            VFXBulletSingleton vfxBulletSingletonSingleton = SystemAPI.GetSingletonRW<VFXBulletSingleton>().ValueRW;
        
            vfxBulletSingletonSingleton.Manager.AddRequest(new VFXBulletRequest
            {
                Start = Vector3.zero,
                End = Vector3.zero + Vector3.forward*10f,
                Color = new Vector3(120,120,0)
            });
        }
        
    }
}

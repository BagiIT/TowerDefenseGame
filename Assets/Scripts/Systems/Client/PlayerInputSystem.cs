using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Netcode;
using Unity.Physics;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;

[WorldSystemFilter(WorldSystemFilterFlags.ClientSimulation)]
[UpdateInGroup(typeof(GhostInputSystemGroup))]
public partial class PlayerInputSystem : SystemBase
{
    public InputSystem_Actions Input;
    
    protected override void OnCreate()
    {
        RequireForUpdate<Config>();
        RequireForUpdate<GameIsSimulating>();
        base.OnCreate();
    }

    protected override void OnStartRunning()
    {
        foreach (var playerTag in SystemAPI.Query<PlayerTag>().WithAll<Unity.Netcode.GhostOwnerIsLocal>())
        {
            //input setup
            Input = new InputSystem_Actions();
            Input.Enable();
            Input.Player.Enable();

            Events.OnButtonClick += OnUiButtonClick;
        }
        base.OnStartRunning();
    }
    protected override void OnStopRunning()
    {
        Events.OnButtonClick -= OnUiButtonClick;
    }

    protected override void OnDestroy()
    {
        if (Input != null)
        {

            Input.Disable();
            Input.Dispose();
        }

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
            bool isLeftMouseButtonHold = Mouse.current.leftButton.isPressed;
            bool isRightMouseButtonHold = Mouse.current.rightButton.isPressed;

            if(Mouse.current.leftButton.wasPressedThisFrame)
            {
                playerInpuData.ValueRW.LeftMouseButtonPressed.Set();
            }
            else
            {
                playerInpuData.ValueRW.LeftMouseButtonPressed = default;
            }
            if (Mouse.current.rightButton.wasPressedThisFrame)
            {
                playerInpuData.ValueRW.RightMouseButtonPressed.Set();
            }
            else
            {
                playerInpuData.ValueRW.RightMouseButtonPressed = default;
            }

            if (Keyboard.current.leftShiftKey.isPressed)
            {
                playerInpuData.ValueRW.SnapToGridHold = 1;
            }
            else
            {
                playerInpuData.ValueRW.SnapToGridHold = 0;
            }
                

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
                var vfxBulletSingletonSingleton = SystemAPI.GetSingletonRW<VFXExplosionSingleton>().ValueRW;
                Debug.Log(vfxBulletSingletonSingleton + " adding to it");
                vfxBulletSingletonSingleton.Manager.AddRequest(new VFXExplosionRequest
                {
                    Scale = 1f,
                    Position = Vector3.zero
                });
            }
        }
    }
}
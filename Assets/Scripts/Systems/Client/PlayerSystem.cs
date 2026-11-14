using System.Xml;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Netcode;
using Unity.Physics;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

[WorldSystemFilter(WorldSystemFilterFlags.ClientSimulation)]
partial class PlayerSystem : SystemBase
{
    
    protected override void OnCreate()
    {
        
    }

    protected override void OnStartRunning()
    {
        Application.targetFrameRate = 72;
        base.OnStartRunning();
    }

    protected override void OnUpdate()
    {
        foreach (var (tag,paction,inputData,entity) in SystemAPI.Query<PlayerTag,RefRW<PlayerAction>,RefRW<PlayerInpuData>>().WithAll<GhostOwnerIsLocal>().WithEntityAccess())
        {
            if (inputData.ValueRO.RightMouseButtonPressed.IsSet)
            {
                paction.ValueRW.Action = (byte)PlayerActionList.None;
                paction.ValueRW.SelectedBuildingIndex = -1;
                inputData.ValueRW.RightMouseButtonPressed = default;
            }
        }
    }
}

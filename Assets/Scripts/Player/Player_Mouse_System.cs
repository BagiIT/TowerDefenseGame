using System.Xml;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using UnityEngine;
using UnityEngine.InputSystem;


partial class Player_Mouse_System : SystemBase
{
    private Entity _lastHitEntity;
    private Camera cam;
    
    private PlayerHover  _playerHover;
    private Entity _player;
    
    protected override void OnCreate()
    {
        _lastHitEntity = Entity.Null;
    }

    protected override void OnStartRunning()
    {
        cam = Camera.main;

        foreach (var (tag, hover,e) in SystemAPI.Query<RefRO<PlayerTag>, PlayerHover>().WithEntityAccess())
        {
            _playerHover = hover;
            _player = e;
            return;
        }
        base.OnStartRunning();
    }

    protected override void OnUpdate()
    {
        
        PhysicsWorldSingleton ph = SystemAPI.GetSingleton<PhysicsWorldSingleton>();
        UnityEngine.Ray screenRay = cam.ScreenPointToRay(Mouse.current.position.ReadValue());

        RaycastInput input = new RaycastInput
        {
            Start = screenRay.origin,
            End = screenRay.origin + screenRay.direction * 1000f,
            Filter = new CollisionFilter
            {
                BelongsTo = ~0u,
                CollidesWith = 1u << 6,
                GroupIndex = 0
            }
        };
        
        if (ph.CastRay(input, out Unity.Physics.RaycastHit hit))
        {
            //Debug.Log(hit.Entity);
            if (_lastHitEntity != hit.Entity)
            {
                //hit new thing switch
                _lastHitEntity = hit.Entity;
                _playerHover.HoverEntity = _lastHitEntity;
            }
            EntityManager.SetComponentData(_player, _playerHover);
            // hiting the same thing do nothing
            return;
        }
        _lastHitEntity = Entity.Null;
        _playerHover.HoverEntity = _lastHitEntity;
        EntityManager.SetComponentData(_player, _playerHover);
    }
}

using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Netcode;
using Unity.Transforms;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;


[WorldSystemFilter(WorldSystemFilterFlags.ClientSimulation)]
[UpdateInGroup(typeof(PresentationSystemGroup))]
public partial class PlayerUISyncSystem : SystemBase
{
    private Entity _prevSelected = Entity.Null;
    private Entity _playerEntity = Entity.Null;
    private Entity _towerEntity = Entity.Null;

    protected override void OnStartRunning()
    {
        Events.OnUpgradeButtonClick += OnUpgradeClicked;
        Events.OnMatchStateChanged += OnMatchStateChainged;
    }

    

    protected override void OnStopRunning()
    {
        Events.OnUpgradeButtonClick -= OnUpgradeClicked;
        Events.OnMatchStateChanged -= OnMatchStateChainged;
    }

    protected override void OnUpdate()
    {
        var ui = PlayerUIBootstrap.Instance;
        if(ui == null)
            return;
        
        foreach (var (tag,health,currency,faction,playerName,entity) in SystemAPI.Query<PlayerTag,RefRO<Health>,RefRO<PlayerCurrency>,RefRO<ActorFaction>,RefRO<PlayerName>>().WithEntityAccess())
        {
            _playerEntity = entity;
            
            if(!ui.TryGetData(World,entity, out PlayerUISO data))
                continue;
            
            string uhealth = health.ValueRO.CurrentHealth.ToString();

            if (data.PlayerHealth != uhealth)
                data.SetHealth(health.ValueRO.CurrentHealth, health.ValueRO.MaxHealth);

            if (data.PlayerName != playerName.ValueRO.Name.ToString())
            {
                data.PlayerName = playerName.ValueRO.Name.ToString();
            }
            data.PlayerCurency = currency.ValueRO.Value.ToString();
        }
        Entity currentSelected = Entity.Null;

        foreach (var (selectedTag, type,transform,nameBlob, entity) in SystemAPI.Query<Selected, ActorType, RefRO<LocalToWorld>,RefRO<EntityName>>().WithEntityAccess())
        {
            currentSelected = entity;

            if (entity != _prevSelected)
            {
                
                ui._selectedEntityInfoData.UIDirty = true;
            }

            
            Vector3 screenPos = Camera.main.WorldToScreenPoint(transform.ValueRO.Position);
            if (screenPos.z > 0)
            {
                ui.SelectedEntityInfoCardSo.Position = RuntimePanelUtils.ScreenToPanel(ui.InfoCardRoot.panel,
                    new Vector2(screenPos.x, Screen.height - screenPos.y));
                ui.SelectedEntityInfoCardSo.Show = true;
            }
            else
            {
                ui.SelectedEntityInfoCardSo.Show = false;
            }

            if (ui.SelectedEntityInfoCardSo.UIDirty)
            {
                //set new selected entities data
                ui.SelectedEntityInfoCardSo.EntityName = nameBlob.ValueRO.NameData.Value.Name.ToString();
                if (SystemAPI.TryGetComponent(entity, out Tower tower))
                {
                    //tower entity
                    var baseData = tower.TowerData;
                    _towerEntity = entity;

                    if (EntityManager.HasComponent<AttackRange>(entity))
                    {
                        var ar = EntityManager.GetComponentData<AttackRange>(entity);
                        ui._selectedEntityInfoData.SetRange(ar.Range);
                    }
                    
                    if (EntityManager.HasComponent<TowerUpgradeStats>(entity) && EntityManager.HasComponent<TowerUpgrade>(entity))
                    {
                        var us = EntityManager.GetComponentData<TowerUpgradeStats>(entity);
                        var tu = EntityManager.GetComponentData<TowerUpgrade>(entity);
                        
                        ref var upgrades = ref tu.TowerUpgradeData.Value;
                        var card = ui.SelectedEntityInfoCardSo;
                        
                        int nextA = us.PathAIndex + 1;
                        int nextB = us.PathBIndex + 1;
                        
                        Debug.Log($"NextA {nextA} nextB {nextB} lenght A {upgrades.PathA.Length} lenght B {upgrades.PathB.Length}" );
                        
                        card.PathACurrentUpgradeCount = nextA;
                        card.PathBCurrentUpgradeCount = nextB;
                        
                        card.PathAUpgradeCount = upgrades.PathA.Length;
                        card.PathBUpgradeCount = upgrades.PathB.Length;
                        
                        if (nextA >= 0 && nextA < upgrades.PathA.Length)
                        {
                            ref var upA = ref upgrades.PathA[nextA];
                            card.UpgradeAName = upA.Name.ToString();
                            card.SetCostA(upA.ResourceCost);
                        }
                        else
                        {
                            card.ResetA();
                            card.UpgradeAName = "Maxed";
                            // Hide/disable upgrade A's button and cost display.
                        }

                        if (nextB >= 0 && nextB < upgrades.PathB.Length)
                        {
                            ref var upB = ref upgrades.PathB[nextB];
                            card.UpgradeBName = upB.Name.ToString();
                            card.SetCostB(upB.ResourceCost);
                        }
                        else
                        {
                            card.ResetB();
                            card.UpgradeBName = "Maxed";
                            // Hide/disable upgrade B's button and cost display.
                        }
                        
                        /*
                        ui.SelectedEntityInfoCardSo.PathACurrentUpgradeCount = us.PathAIndex + 1;
                        ui.SelectedEntityInfoCardSo.PathBCurrentUpgradeCount = us.PathBIndex + 1;
                        ui.SelectedEntityInfoCardSo.PathAUpgradeCount = tu.TowerUpgradeData.Value.PathA.Length;
                        ui.SelectedEntityInfoCardSo.PathBUpgradeCount = tu.TowerUpgradeData.Value.PathB.Length;

                        var upA = tu.TowerUpgradeData.Value.PathA[us.PathAIndex +1 ];
                        ui.SelectedEntityInfoCardSo.UpgradeAName = upA.Name.ToString();
                        ui.SelectedEntityInfoCardSo.SetCostA(upA.ResourceCost);
                        
                        var upB = tu.TowerUpgradeData.Value.PathB[us.PathBIndex+1];
                        ui.SelectedEntityInfoCardSo.UpgradeBName = upB.Name.ToString();
                        ui.SelectedEntityInfoCardSo.SetCostB(upB.ResourceCost);*/
                    }
                    
                    if (EntityManager.HasComponent<DirectAttack>(entity))
                    {
                        var da = EntityManager.GetComponentData<DirectAttack>(entity);
                        ui.SelectedEntityInfoCardSo.SetDamage(baseData.Value.AttackDamage * da.DamageMultiplier);
                    }
                }
            }
           
            
            break;
        }
        
        if (currentSelected == Entity.Null)
        {
            ui.SelectedEntityInfoCardSo.Show = false;
            ui.RemoveClass(ui.InfoCardRoot, ui.PanelInfoBlockClass);
        }

        if (_prevSelected != currentSelected)
        {
            ui.SelectedEntityInfoCardSo.Show = true;
            ui.AddClass(ui.InfoCardRoot, ui.PanelInfoBlockClass);
            _prevSelected = currentSelected;
        }


        if (ui.SelectedEntityInfoCardSo.UiClose)
        {
            ui.SelectedEntityInfoCardSo.UiClose = false;
            EntityManager.CreateEntity(typeof(CleareSelectedEvent));
            ui.SelectedEntityInfoCardSo.Show = false;
            ui.RemoveClass(ui.InfoCardRoot, ui.PanelInfoBlockClass);
        }
    }
    
    private void OnUpgradeClicked(byte IsASide)
    {
        if(_playerEntity == Entity.Null || _towerEntity == Entity.Null)
            return;

        var req = new RequestUpgradeEvent
        {
            IsPathA = IsASide,
            playerEntity = _playerEntity,
            towerEntity = _towerEntity
        };

        var e = EntityManager.CreateEntity();
        EntityManager.AddComponentData(e, req);
    }
    
    private void OnMatchStateChainged(bool winner)
    {
        var ui = PlayerUIBootstrap.Instance;
        if(ui == null)
            return;
        ui.MatchResaultsData.Show = true;
        if (winner)
        {
            ui.MatchResaultsData.SetMatchState(MatchResaults.Winner);
        }
        else
        {
            ui.MatchResaultsData.SetMatchState(MatchResaults.Loser);
        }
    }
}
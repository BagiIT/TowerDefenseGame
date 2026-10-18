using Unity.Burst;
using Unity.Entities;
using Unity.Netcode;
using Unity.VisualScripting;
using UnityEngine;


[WorldSystemFilter(WorldSystemFilterFlags.ClientSimulation)]
[UpdateInGroup(typeof(PresentationSystemGroup))]
public partial class PlayerUISyncSystem : SystemBase
{
    protected override void OnUpdate()
    {
        var ui = PlayerUIBootstrap.Instance;
        if(ui == null)
            return;
        
        foreach (var (tag,health,currency,faction,playerName,entity) in SystemAPI.Query<PlayerTag,RefRO<Health>,RefRO<PlayerCurrency>,RefRO<ActorFaction>,RefRO<PlayerName>>().WithEntityAccess())
        {
            if(!ui.TryGetData(World,entity, out PlayerUISO data))
                continue;
            
            string uhealth = health.ValueRO.CurrentHealth.ToString();

            if (data.PlayerHealth != uhealth)
                data.SetHealth(health.ValueRO.CurrentHealth, health.ValueRO.MaxHealth);

            if (data.PlayerName != playerName.ValueRO.Name.ToString())
            {
                Debug.Log("Setting name TO : " + playerName.ValueRO.Name);
                data.PlayerName = playerName.ValueRO.Name.ToString();
            }
                
            
            
            data.PlayerCurency = currency.ValueRO.Value.ToString();
        }
    }
}
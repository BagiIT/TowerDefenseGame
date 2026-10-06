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
        foreach (var (tag,health,currency,entity) in SystemAPI.Query<PlayerTag,RefRO<Health>,RefRO<PlayerCurrency>>().WithAll<GhostOwnerIsLocal>().WithEntityAccess())
        {
            GameUIState.Instance.PlayerCurency = currency.ValueRO.Value.ToString();
            GameUIState.Instance.PlayerHealth = health.ValueRO.CurrentHealth.ToString();
        }
    }
}
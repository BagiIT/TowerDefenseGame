using Unity.Burst;
using Unity.Entities;
using Unity.Netcode;
using UnityEngine;


[WorldSystemFilter(WorldSystemFilterFlags.ClientSimulation)]
[UpdateInGroup(typeof(PresentationSystemGroup))]
public partial class PlayerUISyncSystem : SystemBase
{
    protected override void OnUpdate()
    {
        foreach (var (tag,health,currency,entity) in SystemAPI.Query<PlayerTag,RefRO<Health>,RefRO<PlayerCurrency>>().WithAll<GhostOwnerIsLocal>().WithEntityAccess())
        {
            GameSettings.Instance.PlayerCurency = currency.ValueRO.Value.ToString();
        }
    }
}
using System;
using Unity.Entities;
using Unity.Scripting.LifecycleManagement;

public static class UIInputState
{
    [AutoStaticsCleanup] public static bool PointerOverClickable;
    [AutoStaticsCleanup] public static bool PointerOverEnemy;
}

public static class Events
{
    public static Action<int> OnButtonClick;
    public static Action<byte> OnUpgradeButtonClick;
    public static Action<bool> OnMatchStateChanged;
}

public struct CleareSelectedEvent : IComponentData{}

public struct RequestUpgradeEvent : IComponentData
{
    public Entity playerEntity;
    public Entity towerEntity;
    public byte IsPathA;
}

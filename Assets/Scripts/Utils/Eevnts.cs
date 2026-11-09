using System;
using Unity.Entities;
using Unity.Scripting.LifecycleManagement;

public static partial class UIInputState
{
    [AutoStaticsCleanup] public static bool PointerOverClickable;
    [AutoStaticsCleanup] public static bool PointerOverEnemy;
}

public static class Events
{
    public static Action<int> OnButtonClick;
}

public struct CleareSelectedEvent : IComponentData{}

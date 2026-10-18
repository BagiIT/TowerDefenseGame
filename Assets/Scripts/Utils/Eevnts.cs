using System;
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

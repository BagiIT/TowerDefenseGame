using System;
using Unity.Scripting.LifecycleManagement;

public static partial class UIInputState
{
    [AutoStaticsCleanup] public static bool PointerOverClickable;
}

public static class Events
{
    public static Action<int> OnButtonClick;
}

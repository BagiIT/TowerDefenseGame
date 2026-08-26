using UnityEngine;

public static class GameUtil
{
    public static uint BakeLayerMask(LayerMask mask)
    {
        return unchecked((uint)mask.value);
    }
}
    
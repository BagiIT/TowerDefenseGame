using System;
using System.Runtime.CompilerServices;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Entities;
using UnityEngine;
using Random = Unity.Mathematics.Random;

public struct FixedRandom : IComponentData
{
    public Random Random;
}

public static class NetcodeConnectionBridge
{
    static bool _pending;
    static int _networkId;


    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetState() { _pending = false; }

    public static void RaiseClientDisconnected(int networkId)
    {
        _networkId = networkId;
        _pending = true;
    }

    public static bool TryConsume(out int networkId)
    {
        networkId = _networkId;
        var had = _pending;
        _pending = false;
        return had;
    }
    
    
}

public static class GameUtil
{
    public static uint BakeLayerMask(LayerMask mask)
    {
        return unchecked((uint)mask.value);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Random GetDeterministicRandom(int v)
    {
        return Random.CreateFromIndex(GetUniqueUIntFromInt(v));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Random GetDeterministicRandom(int vA, int vB)
    {
        return Random.CreateFromIndex(GetUniqueUIntFromInt(vA) + GetUniqueUIntFromInt(vB));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Random GetDeterministicRandom(int vA, uint vB)
    {
        return Random.CreateFromIndex(GetUniqueUIntFromInt(vA) + vB);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Random GetDeterministicRandom(int vA, int vB, int vC)
    {
        return Random.CreateFromIndex(GetUniqueUIntFromInt(vA) + GetUniqueUIntFromInt(vB) + GetUniqueUIntFromInt(vC));
    }
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static uint GetUniqueUIntFromInt(int val)
    {
        return UnsafeUtility.As<int, uint>(ref val);
    }
    
    public static bool IsServerPlatform => Application.platform == RuntimePlatform.LinuxServer
                                           || Application.platform == RuntimePlatform.WindowsServer
                                           || Application.platform == RuntimePlatform.OSXServer;
}
    
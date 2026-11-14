using System.Runtime.InteropServices;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Scripting.LifecycleManagement;
using Unity.Transforms;
using UnityEngine;
using UnityEngine.VFX;

[VFXType(VFXTypeAttribute.Usage.GraphicsBuffer)]
public struct VFXBulletRequest
{
    public Vector3 Start;
    public Vector3 End;
    public Vector3 Color;
}

[VFXType(VFXTypeAttribute.Usage.GraphicsBuffer)]
public struct VFXExplosionRequest
{
    public Vector3 Position;
    public float Scale;
}

[VFXType(VFXTypeAttribute.Usage.GraphicsBuffer)]
public struct VFXSpawnToDataRequest
{
    public int IndexInData;
}


[AutoStaticsCleanup]
public static class VFXReferences
{
    public static VisualEffect BulletGraph;
    public static GraphicsBuffer BulletRequestBuffer;

    public static VisualEffect ExplosionsGraph;
    public static GraphicsBuffer ExplosionRequestsBuffer;
}

public interface IKillableVFX
{
    public void Kill();
}

public struct VFXManager<T> where T : unmanaged
{
    public NativeReference<int> RequestsCount;
    public NativeArray<T> Requests;
    
    public bool GraphIsInitialized { get; private set; }

    public VFXManager(int maxRequests, ref GraphicsBuffer graphicsBuffer)
    {
        RequestsCount = new NativeReference<int>(0, Allocator.Persistent);
        Requests = new NativeArray<T>(maxRequests, Allocator.Persistent);
        graphicsBuffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, maxRequests, Marshal.SizeOf(typeof(T)));
        GraphIsInitialized = false;
    }

    public void Dispose(ref GraphicsBuffer graphicsBuffer)
    {
        graphicsBuffer?.Dispose();
        if (RequestsCount.IsCreated)
        {
            RequestsCount.Dispose();
        }

        if (Requests.IsCreated)
        {
            Requests.Dispose();
        }
    }

    public void Update(
        VisualEffect vfxGraph, 
        ref GraphicsBuffer graphicsBuffer, 
        float deltaTimeMultiplier, 
        int spawnBatchId, 
        int requestsCountId, 
        int requestsBufferId)
    {
        if (vfxGraph != null && graphicsBuffer != null)
        {
            vfxGraph.playRate = deltaTimeMultiplier;
                
            if (!GraphIsInitialized)
            {
                vfxGraph.SetGraphicsBuffer(requestsBufferId, graphicsBuffer);
                GraphIsInitialized = true;
            }

            if (graphicsBuffer.IsValid())
            {
                graphicsBuffer.SetData(Requests, 0, 0, RequestsCount.Value);
                vfxGraph.SetInt(requestsCountId, math.min(RequestsCount.Value, Requests.Length));
                vfxGraph.SendEvent(spawnBatchId);
                RequestsCount.Value = 0;
            }
        }
    }

    public void AddRequest(T request)
    {
        if (RequestsCount.Value < Requests.Length)
        {
            Requests[RequestsCount.Value] = request;
            RequestsCount.Value++;
        }
    }
}

public struct VFXManagerParented<T> where T : unmanaged, IKillableVFX
{
    public NativeReference<int> RequestCount;
    public NativeArray<VFXSpawnToDataRequest> Requests;
    public NativeArray<T> Datas;

    public NativeQueue<int> FreeIndexes;
    
    public bool GraphIsInitialized { get; private set; }

    public VFXManagerParented(int maxCount, ref GraphicsBuffer requestsGraphicsBuffer, ref GraphicsBuffer datasGraphicsBuffer)
    {
        RequestCount = new NativeReference<int>(0, Allocator.Persistent);
        Requests = new NativeArray<VFXSpawnToDataRequest>(maxCount, Allocator.Persistent);
        Datas = new NativeArray<T>(maxCount, Allocator.Persistent);
        FreeIndexes = new NativeQueue<int>(Allocator.Persistent);

        requestsGraphicsBuffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, maxCount,
            Marshal.SizeOf(typeof(VFXSpawnToDataRequest)));
        datasGraphicsBuffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, maxCount, Marshal.SizeOf(typeof(T)));

        for (int i = 0; i < maxCount; i++)
        {
            FreeIndexes.Enqueue(i);
        }
        GraphIsInitialized = false;
    }
    public void Dispose(ref GraphicsBuffer requestsGraphicsBuffer, ref GraphicsBuffer datasGraphicsBuffer)
    {
        requestsGraphicsBuffer?.Dispose();
        datasGraphicsBuffer?.Dispose();
        if (RequestCount.IsCreated)
        {
            RequestCount.Dispose();
        }
        if (Requests.IsCreated)
        {
            Requests.Dispose();
        }
        if (Datas.IsCreated)
        {
            Datas.Dispose();
        }
        if (FreeIndexes.IsCreated)
        {
            FreeIndexes.Dispose();
        }
    }

    public void Update(VisualEffect vfxGraph, ref GraphicsBuffer requestsGraphicsBuffer,
        ref GraphicsBuffer datasGraphicsBuffer, float deltaTimeMultiplier, int spawnBatchId, int requestCountId,
        int requestsBufferId, int dataBufferId)
    {
        if (vfxGraph != null && requestsGraphicsBuffer != null && datasGraphicsBuffer != null)
        {
            vfxGraph.playRate = deltaTimeMultiplier;

            if (!GraphIsInitialized)
            {
                vfxGraph.SetGraphicsBuffer(requestsBufferId, requestsGraphicsBuffer);
                vfxGraph.SetGraphicsBuffer(dataBufferId, datasGraphicsBuffer);
                GraphIsInitialized = true;
            }
            
            if (requestsGraphicsBuffer.IsValid() && datasGraphicsBuffer.IsValid())
            {
                requestsGraphicsBuffer.SetData(Requests, 0, 0, RequestCount.Value);
                datasGraphicsBuffer.SetData(Datas);
                    
                vfxGraph.SetInt(requestCountId, math.min(RequestCount.Value, Requests.Length));
                vfxGraph.SendEvent(spawnBatchId);
                    
                RequestCount.Value = 0;
            }
        }
    }

    public int Create()
    {
        if (FreeIndexes.TryDequeue(out int index))
        {
            if (RequestCount.Value < Requests.Length)
            {
                Requests[RequestCount.Value] = new VFXSpawnToDataRequest
                {
                    IndexInData = index,
                };
                RequestCount.Value++;
            }

            return index;
        }

        return -1;
    }

    public void Kill(int index)
    {
        if (index >= 0 && index < Datas.Length)
        {
            T killData = default;
            killData.Kill();
            Datas[index] = killData;
            
            FreeIndexes.Enqueue(index);
        }
    }
}

public struct VFXBulletSingleton : IComponentData
{
    public VFXManager<VFXBulletRequest> Manager;
}

public struct VFXExplosionSingleton : IComponentData
{
    public VFXManager<VFXExplosionRequest> Manager;
}



[WorldSystemFilter(WorldSystemFilterFlags.ClientSimulation)]
[UpdateBefore(typeof(LateSimulationSystemGroup))]
[UpdateAfter(typeof(TransformSystemGroup))]
[UpdateAfter(typeof(ClientVFXRequester))]
public partial struct VFXSystem : ISystem
{
    private int _spawnBatchId;
    private int _requestsCountId;
    private int _requestsBufferId;
    private int _datasBufferId;

    private VFXManager<VFXBulletRequest> _bulletManager;
    private VFXManager<VFXExplosionRequest> _explosionsManager;
    
#if UNITY_ANDROID || UNITY_IOS
        public const int BulletsCapacity = 700;
        public const int ExplosionsCapacity = 700;
        public const int ThrustersCapacity = 50000;
#else
    public const int BulletsCapacity = 1000;
    public const int ExplosionsCapacity = 1000;
    public const int ThrustersCapacity = 100000;
#endif

    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<GameIsSimulating>();
        
        _spawnBatchId = Shader.PropertyToID("SpawnBatch");
        _requestsCountId = Shader.PropertyToID("SpawnRequestsCount");
        _requestsBufferId = Shader.PropertyToID("SpawnRequestsBuffer");
        _datasBufferId = Shader.PropertyToID("DatasBuffer");

        _bulletManager = new VFXManager<VFXBulletRequest>(BulletsCapacity, ref VFXReferences.BulletRequestBuffer);
        _explosionsManager = new VFXManager<VFXExplosionRequest>(ExplosionsCapacity, ref VFXReferences.ExplosionRequestsBuffer);

        state.EntityManager.AddComponentData(state.EntityManager.CreateEntity(), new VFXBulletSingleton
        {
            Manager = _bulletManager,
        });
        state.EntityManager.AddComponentData(state.EntityManager.CreateEntity(), new VFXExplosionSingleton
        {
            Manager = _explosionsManager,
        });
    }

    public void OnDestroy(ref SystemState state)
    {
        _bulletManager.Dispose(ref VFXReferences.BulletRequestBuffer);
        _explosionsManager.Dispose(ref VFXReferences.ExplosionRequestsBuffer);
    }

    public void OnUpdate(ref SystemState state)
    {
        SystemAPI.QueryBuilder().WithAll<VFXBulletSingleton>().Build().CompleteDependency();
        SystemAPI.QueryBuilder().WithAll<VFXExplosionSingleton>().Build().CompleteDependency();

        float rateRation = SystemAPI.Time.DeltaTime / Time.deltaTime;
        
        _bulletManager.Update(
            VFXReferences.BulletGraph,
            ref VFXReferences.BulletRequestBuffer,
            rateRation,
            _spawnBatchId,
            _requestsCountId,
            _requestsBufferId);
        
        _explosionsManager.Update(
            VFXReferences.ExplosionsGraph,
            ref VFXReferences.ExplosionRequestsBuffer,
            rateRation,
            _spawnBatchId,
            _requestsCountId,
            _requestsBufferId);
    }
}


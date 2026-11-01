using System;
using System.Collections;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Unity.Entities;
using Unity.Netcode;
using Unity.Scenes;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.SceneManagement;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

public struct GameSceneReady : IComponentData { }

public class SessionGameStarter : MonoBehaviour
{
    
    const string ReadyKey = "ready";
    const string ServerReadyKey = "serverReady";

    //public GameObject ui;
    public GameObject loadingUi;

    [SerializeField] string gameSceneName = "Game";
    [SerializeField] string subSceneName = "test";
    [SerializeField] string sessionType = "";
    [SerializeField] private float timeoutSeconds;
    [SerializeField] bool hideUiOnJoin = true;
    [SerializeField] bool showLoadingWhileStarting = false;

    ISession _session;
    private CancellationTokenSource cts;
    private DateTime backgroundedAt;
    [SerializeField]private bool ending;
    [SerializeField]private bool endedFlag;
    
    [SerializeField]bool _started;
    [SerializeField]bool _subscribed;
    [SerializeField]bool _readySent;
    [SerializeField]bool _readyInFlight;
    [SerializeField]bool _adding;
    [SerializeField]bool _starting;
    
    float _twoFingerTime;

    void Awake()
    {
        if (transform.parent != null) transform.SetParent(null);
        DontDestroyOnLoad(gameObject);

        if (loadingUi != null) loadingUi.SetActive(false);
    }
    
    void OnEnable()  => EnhancedTouchSupport.Enable();
    void OnDisable() => EnhancedTouchSupport.Disable();
    
    void OnNetcodeClientDisconnected(int networkId)
    {
        if (!_started || _session == null || ending) return;
        Debug.Log($"[Netcode] Client {networkId} disconnected. Ending match.");
        _ = EndMatch();
    }


    private void Update()
    {
        if(NetcodeConnectionBridge.TryConsume(out var networkId))
            OnNetcodeClientDisconnected(networkId);
        
        
        if (!endedFlag) return;
        endedFlag = false;


       
        //MatchEnded?.Invoke();
    }

    void RefreshLoading()
    {
        if (loadingUi != null) loadingUi.SetActive(_adding || _starting);
    }

    async void Start()
    {
        while (UnityServices.State != ServicesInitializationState.Initialized)
        {
            await Task.Yield();
            if (destroyCancellationToken.IsCancellationRequested) return;
        }

        var service = MultiplayerService.Instance;
        service.AddingSessionStarted += OnAddingSessionStarted;
        service.AddingSessionFailed += OnAddingSessionFailed;
        service.SessionAdded += OnSessionAdded;
        
        service.SessionRemoved += OnSessionRemoved;
        _subscribed = true;

        foreach (var existing in service.Sessions.Values)
        {
            if (!MatchesType(existing)) continue;
            Attach(existing);
            break;
        }
    }

    void OnDestroy()
    {
        Detach();

        if (_subscribed && UnityServices.State == ServicesInitializationState.Initialized)
        {
            var service = MultiplayerService.Instance;
            service.AddingSessionStarted -= OnAddingSessionStarted;
            service.AddingSessionFailed -= OnAddingSessionFailed;
            service.SessionAdded -= OnSessionAdded;
            service.SessionRemoved -= OnSessionRemoved;
        }
    }

    bool MatchesType(string type)
    {
        return string.IsNullOrEmpty(sessionType) || type == sessionType;
    }

    bool MatchesType(ISession session)
    {
        return MatchesType(session.Type);
    }

    void OnAddingSessionStarted(AddingSessionOptions options)
    {
        if (!MatchesType(options.Type)) return;

        _adding = true;
        RefreshLoading();
        StartCoroutine(AddingWatchdog());
    }

    IEnumerator AddingWatchdog()
    {
        float t = 0f;
        while (_adding)
        {
            t += Time.unscaledDeltaTime;
            if (t > timeoutSeconds)
            {
                Debug.LogWarning("Timed out waiting for the session to sync.");
                _adding = false;
                RefreshLoading();
                yield break;
            }
            yield return null;
        }
    }

    bool IsSynced()
    {
        if (_session == null || !_readySent) return false;

        var me = _session.CurrentPlayer.Id;
        foreach (var player in _session.Players)
        {
            if (player.Id == me) return true;
        }
        return false;
    }

    void OnAddingSessionFailed(AddingSessionOptions options, SessionException exception)
    {
        if (!MatchesType(options.Type)) return;

        Debug.LogWarning($"Adding session failed: {exception.Message}");
        _adding = false;
        RefreshLoading();
    }

    void OnSessionAdded(ISession session)
    {
        Debug.Log($"Session added: '{session.Name}' type '{session.Type}'");
        if (!MatchesType(session)) return;
        Attach(session);
    }

    void Attach(ISession session)
    {
        if (_session != null && _session.Id == session.Id) return;
        Debug.Log("Attaching called");
        Detach();
        _session = session;
        _readySent = false;
        _readyInFlight = false;
        ending = false;

        if (hideUiOnJoin && loadingUi != null) loadingUi.SetActive(false);

        _session.PlayerHasLeft += OnPlayerHasLeft;
        _session.Deleted += OnSessionGone;
        _session.RemovedFromSession += OnSessionGone;
        
        _session.PlayerJoined += OnPlayerJoined;
        _session.PlayerPropertiesChanged += Check;
        _session.Changed += Check;

        MarkReady();
        Check();
    }

    void Detach()
    {
        if (_session == null) return;

        Debug.Log("Detach called");
        _session.PlayerHasLeft -= OnPlayerHasLeft;
        _session.Deleted -= OnSessionGone;
        _session.RemovedFromSession -= OnSessionGone;
        
        _session.PlayerJoined -= OnPlayerJoined;
        _session.PlayerPropertiesChanged -= Check;
        
        _session.Changed -= Check;
        _session = null;
    }

    private void OnPlayerHasLeft(string playerId)
    {
        Debug.Log($"{_session} and {playerId == _session.CurrentPlayer?.Id} event");
        if (_session == null || playerId == _session.CurrentPlayer?.Id) return;
        Debug.Log("OnPlayerHasLeft calling for id " + playerId);
        _ = EndMatch();
    }

    private void OnSessionGone()
    {
        Detach();
        endedFlag = true;
    }

    async Task EndMatch()
    {
        if(ending || _session == null) return;
        ending = true;

        var s = _session;
        Detach();

        try
        {
            Debug.Log(s.IsHost + "debug is host ");
            if (s.IsHost)
            {

                await s.AsHost().DeleteAsync();
            }
            else
            { 
                await s.LeaveAsync();
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[Session] End match: {e.Message}");
        }
        finally
        {
            await SceneManager.LoadSceneAsync("MainMenu", LoadSceneMode.Single);
            endedFlag = true;
        }
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        #if UNITY_ANDROID || UNITY_IOS
            if(_session == null)return;

            if (pauseStatus)
            {
                backgroundedAt = DateTime.UtcNow;
                cts = new CancellationTokenSource();
                _ = BackgroundTimer(cts.Token);
            }
            else
            {
                cts?.Cancel();
                if ((DateTime.UtcNow - backgroundedAt).TotalSeconds >= timeoutSeconds)
                    _ = EndMatch();
            }
        
        #endif
    }

    async Task BackgroundTimer(CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(timeoutSeconds), cancellationToken).ConfigureAwait(false);
            await EndMatch();
        }catch(TaskCanceledException){}
    }

    private void OnApplicationQuit()
    {
        EndMatch();
    }

    void OnSessionRemoved(ISession session)
    {
        if (_session == null || _session.Id != session.Id) return;

        Detach();
        if (!_started && hideUiOnJoin && loadingUi != null) loadingUi.SetActive(true);
    }

    void OnPlayerJoined(string playerId)
    {
        Debug.Log($"Player joined: {playerId}");
        MarkReady();
        Check();
    }

    async void MarkReady()
    {
        if (_readySent || _readyInFlight || _session == null) return;

        var session = _session;
        _readyInFlight = true;

        try
        {
            session.CurrentPlayer.SetProperty(ReadyKey, new PlayerProperty("1", VisibilityPropertyOptions.Member));
            await session.SaveCurrentPlayerDataAsync();

            if (session != _session) return;
            _readySent = true;
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            return;
        }
        finally
        {
            _readyInFlight = false;
        }

        Check();
    }

    void Check()
    {
        Debug.Log(_session.PlayerCount);
        if (_adding && IsSynced())
        {
            Debug.Log("Synced with session, hiding loading UI.");
            _adding = false;
            RefreshLoading();
        }

        if (_started || _session == null || !_readySent) return;
        if (_session.PlayerCount < _session.MaxPlayers) return;
        
        var me = _session.CurrentPlayer.Id;
        foreach (var player in _session.Players)
        {
            if (player.Id == me) continue;
            if (!player.Properties.TryGetValue(ReadyKey, out var prop) || prop.Value != "1") return;
        }

        _started = true;
        StartCoroutine(Begin());
    }

    static bool WorldsReady(bool needServer)
    {
        bool client = false, server = false;
        foreach (var w in World.All)
        {
            if (!w.IsCreated || w.IsThinClient()) continue;
            if (w.IsClient()) client = true;
            if (w.IsServer()) server = true;
        }
        return client && (server || !needServer);
    }

    static bool IsServerReady(ISession session)
    {
        return session != null
            && session.Properties.TryGetValue(ServerReadyKey, out var prop)
            && prop.Value == "1";
    }

    static async void SetServerReady(ISession session, bool ready)
    {
        try
        {
            var host = session.AsHost();
            host.SetProperty(ServerReadyKey, new SessionProperty(ready ? "1" : "0", VisibilityPropertyOptions.Member));
            await host.SavePropertiesAsync();
        }
        catch (Exception e)
        {
            Debug.LogException(e);
        }
    }

    static void CreateReadyMarkers(HashSet<World> worlds)
    {
        foreach (var w in worlds)
        {
            if (!w.IsCreated) continue;
            var em = w.EntityManager;
            using var query = em.CreateEntityQuery(typeof(GameSceneReady));
            if (query.IsEmptyIgnoreFilter)
            {
                var e = em.CreateEntity(typeof(GameSceneReady));
                em.SetName(e, "GameSceneReady");
            }
        }
    }

    IEnumerator Begin()
    {
        _starting = showLoadingWhileStarting;
        RefreshLoading();
        yield return StartCoroutine(Run());
        _starting = false;
        RefreshLoading();
    }

    IEnumerator Run()
    {
        var session = _session;
        bool isHost = session != null && session.IsHost;

        if (isHost) SetServerReady(session, false);

        float waited = 0f;
        while (!WorldsReady(isHost))
        {
            waited += Time.unscaledDeltaTime;
            if (waited > timeoutSeconds)
            {
                Debug.LogError("Timed out waiting for the client/server worlds.");
                _started = false;
                yield break;
            }
            yield return null;
        }

        World local = null;
        foreach (var w in World.All)
        {
            if (w.Flags == WorldFlags.Game)
            {
                local = w;
                break;
            }
        }
        if (local != null && local.IsCreated) local.Dispose();

        var names = "";
        foreach (var w in World.All) names += w.Name + " ";
        Debug.Log("Loading game scene. Worlds: " + names);

        var op = SceneManager.LoadSceneAsync(gameSceneName, LoadSceneMode.Single);
        if (op == null)
        {
            Debug.LogError($"Scene '{gameSceneName}' could not be loaded.");
            _started = false;
            yield break;
        }
        while (!op.isDone) yield return null;
        yield return null;

        var all = FindObjectsByType<SubScene>();
        var chosen = new List<SubScene>();
        foreach (var s in all)
        {
            if (string.Equals(s.gameObject.name, subSceneName, StringComparison.OrdinalIgnoreCase))
                chosen.Add(s);
        }
        if (chosen.Count == 0) chosen.AddRange(all);
        if (chosen.Count == 0) Debug.LogError("No SubScene found in the game scene.");

        var handled = new HashSet<World>();
        var pending = new List<(World world, Entity scene)>();
        float elapsed = 0f;

        while (true)
        {
            foreach (var w in World.All)
            {
                if (!w.IsCreated || handled.Contains(w) || w.IsThinClient()) continue;
                if (!w.IsClient() && !w.IsServer()) continue;

                handled.Add(w);
                foreach (var s in chosen)
                    pending.Add((w, SceneSystem.LoadSceneAsync(w.Unmanaged, s.SceneGUID)));
            }

            bool done = handled.Count > 0 && pending.Count > 0;
            foreach (var (world, scene) in pending)
            {
                if (world.IsCreated && !SceneSystem.IsSceneLoaded(world.Unmanaged, scene))
                {
                    done = false;
                    break;
                }
            }

            if (done) break;

            elapsed += Time.unscaledDeltaTime;
            if (elapsed > timeoutSeconds)
            {
                Debug.LogError("Timed out waiting for the subscene to load in the client/server worlds.");
                _started = false;
                yield break;
            }

            yield return null;
        }

        bool hostsServer = false;
        foreach (var w in handled)
        {
            if (w.IsCreated && w.IsServer()) hostsServer = true;
        }

        if (hostsServer)
        {
            CreateReadyMarkers(handled);
            if (session != null) SetServerReady(session, true);
        }
        else
        {
            float waitedForServer = 0f;
            while (!IsServerReady(session))
            {
                waitedForServer += Time.unscaledDeltaTime;
                if (waitedForServer > timeoutSeconds)
                {
                    Debug.LogError("Timed out waiting for the host's server world to be ready.");
                    _started = false;
                    yield break;
                }
                yield return null;
            }

            CreateReadyMarkers(handled);
        }
    }
}
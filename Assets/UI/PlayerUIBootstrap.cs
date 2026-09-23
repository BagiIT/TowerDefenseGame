using System;
using TMPro;
using TMPro.EditorUtilities;
using Unity.Entities;
using Unity.NetCode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

[RequireComponent(typeof(PanelRenderer))]
public class PlayerUIBootstrap : MonoBehaviour
{
    [SerializeField] private VisualTreeAsset cardAsset;
    
    private VisualElement root;
    private VisualElement cardContainer;
    
    private World _world;
    private EntityManager  _entityManager;
    private EntityQuery _playerQuery;
    private Entity _player;


    private bool _uiReady;
    private bool _ecsReady;
    private bool _queryReady;
    private bool _refreshRequested = true;


    private uint _lastBufferRevision;
    private int uiVersion = 0;
    
    
    

    private void Awake()
    {
        GetComponent<PanelRenderer>().RegisterUIReloadCallback(OnUiReload);
    }

    private void OnDestroy()
    {
        GetComponent<PanelRenderer>().UnregisterUIReloadCallback(OnUiReload);
        
        if (_queryReady && _world != null && _world.IsCreated)
        {
            _playerQuery.Dispose();
        }


        _queryReady = false;
    }
    
    void Start()
    {
        TryInitializeECS();
        TryRefresh();
    }

    void Update()
    {
        if (!_ecsReady)
        {
            TryInitializeECS();
        }
        TryRefresh();
    }
    
    private void OnUiReload(PanelRenderer panelRenderer, VisualElement rootElement, int version)
    {
        if(uiVersion == version)
            return;
        
        uiVersion = version;
        
        cardContainer = rootElement.Q<VisualElement>("PlayerCardHolder");
        _uiReady = cardContainer != null;
        _refreshRequested = true;

        TryRefresh();
    }

    private void TryInitializeECS()
    {
        _world = World.DefaultGameObjectInjectionWorld;
        if(_world == null || !_world.IsCreated)
            return;
        
        _entityManager = _world.EntityManager;
        _playerQuery = _entityManager.CreateEntityQuery(ComponentType.ReadOnly<PlayerTag>());
        _queryReady = true;
        if(_playerQuery.CalculateEntityCount() != 1)
            return;
        
        _player = _playerQuery.GetSingletonEntity();
        _ecsReady = true;
        _refreshRequested = true;
    }
    private void TryRefresh()
    {
        if(!_uiReady || !_ecsReady ||  !_refreshRequested)  
            return;
        
        _refreshRequested = false;
        RebuildItems();
    }

    private void RebuildItems()
    {
       cardContainer.Clear();
       var db = Database.Instance.Buildings_DB.Buildings;
       var playerSlots = _entityManager.GetBuffer<PlayerBuildCatalogEntry>(_player,true);
       for (int i = 0; i < playerSlots.Length; i++)
       {
           var entry = playerSlots[i];
           var item = cardAsset.CloneTree();
           var label = item.Q<Label>("itemName");
           label.text = db[i].Definition.Name;
           item.userData = entry.BuildingId;
           cardContainer.Add(item);
           item.RegisterCallback<ClickEvent>(OnCardClicked);
           item.RegisterCallback<PointerEnterEvent>(_ =>
           {
               UIInputState.PointerOverClickable = true;
           });
           item.RegisterCallback<PointerLeaveEvent>(_ =>
           {
               UIInputState.PointerOverClickable = false;
           });

           
       }
    }

    private void OnCardClicked(ClickEvent evt)
    {
        if (evt.currentTarget is VisualElement element && element.userData is int id)
        {
            Events.OnButtonClick?.Invoke(id);
        }
    }
}


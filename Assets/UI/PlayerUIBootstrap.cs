
using TMPro;
using Unity.Collections;
using Unity.Entities;
using Unity.Netcode;
using Unity.NetCode;
using Unity.Properties;
using UnityEngine;
using UnityEngine.UIElements;

[RequireComponent(typeof(PanelRenderer))]
public class PlayerUIBootstrap : MonoBehaviour
{
    public static PlayerUIBootstrap Instance { get; private set; }

    [Header("UI")]
    [SerializeField] private VisualTreeAsset cardAsset;

    [Header("Player Data - Assigned in Inspector")]
    [SerializeField] private PlayerUISO leftData;
    [SerializeField] private PlayerUISO rightData;

    public PlayerUISO LeftData => leftData;
    public PlayerUISO RightData => rightData;

    public const string PanelBlockClass = "player-side-wrong-block";
    private const string PanelBaseClass = "player-side-wrong";
    
    public string PanelInfoBaseClass = "ui-card-info";
    public string PanelInfoBlockClass = "ui-card-info-show";
    
    
    private PanelRenderer _panelRenderer;

    private VisualElement _leftPanel;
    private VisualElement _rightPanel;
    public VisualElement EnemyPanel;
    private VisualElement _cardContainer;

    public VisualElement InfoCardRoot;

    private Button _leaveBtn;

    private Label _currencyLabel;
    private Label _factionLabel;

    private World _world;
    private EntityManager _entityManager;
    private EntityQuery _playerQuery;

    private Entity _player = Entity.Null;
    private Entity _leftEntity = Entity.Null;
    private Entity _rightEntity = Entity.Null;

    private PlayerUISO _boundCurrencyData;
    [SerializeField] public SelectedEntityInfoCardSO _selectedEntityInfoData;
    public SelectedEntityInfoCardSO SelectedEntityInfoCardSo => _selectedEntityInfoData;
    
    [SerializeField] public EndGameStateSO _matchResaultsData;
    public EndGameStateSO MatchResaultsData => _matchResaultsData;

    private bool _uiReady;
    private bool _queryReady;
    private bool _refreshRequested = true;

    private int _uiVersion = -1;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (leftData == null || rightData == null ||
            leftData == rightData)
        {
            Debug.LogError(
                "Assign two different PlayerUISO assets.",
                this);
            enabled = false;
            return;
        }

        // Clear existing data, don't create new SOs.
        leftData.ResetData();
        rightData.ResetData();

        _panelRenderer = GetComponent<PanelRenderer>();
        _panelRenderer.RegisterUIReloadCallback(OnUiReload);
        Debug.LogWarning("GotPaneLRenderer");
    }

    private void Update()
    {
        if (_world == null || !_world.IsCreated)
        {
            if (_queryReady)
                ResetECS();

            TryInitializeECS();
        }
        
        if (_queryReady)
            RefreshPlayers();

        if (_uiReady && _refreshRequested)
            RebuildItems();
    }
    
    private void OnUiReload(PanelRenderer renderer, VisualElement root, int version)
    {
        if (_uiVersion == version && _uiReady)
            return;

        _uiVersion = version;

        _matchResaultsData.Show = false;
        
        _cardContainer = root.Q<VisualElement>("PlayerCardHolder");
        _leftPanel = root.Q<VisualElement>("PlayerABlocker");
        _rightPanel = root.Q<VisualElement>("PlayerBBlocker");
        _currencyLabel = root.Q<Label>("PlayerCurrency");
        _factionLabel = root.Q<Label>("PlayerFaction");
        
        InfoCardRoot = root.Q<VisualElement>("SelectedInformationCard");
        InfoCardRoot.pickingMode = PickingMode.Ignore;
        
        _leaveBtn = root.Q<Button>("leaveBtn");
        
        _uiReady = true;
        _refreshRequested = true;

        _leaveBtn.clicked += () =>
        {
            var sessionManager = FindAnyObjectByType<SessionGameStarter>();
            if (sessionManager != null)
            {
                NetcodeConnectionBridge.RaiseClientDisconnected(_entityManager.GetComponentData<GhostOwner>(_player).NetworkId);
            }
            else
            {
                var em = _world.EntityManager;

                using var query = em.CreateEntityQuery(ComponentType.ReadWrite<NetworkStreamConnection>());

                if (!query.IsEmpty)
                {
                    var connection = query.GetSingletonEntity();
                    em.AddComponent<NetworkStreamRequestDisconnect>(connection);
                }
            }
        };

        AddMouseHover(_cardContainer);

        _cardContainer.style.display = DisplayStyle.Flex;

        // Fixed bindings: faction -> corresponding SO.
        BindSidePanel(_leftPanel, leftData);
        BindSidePanel(_rightPanel, rightData);

        SetupInfoPanel(InfoCardRoot);
        // A new visual tree needs its currency binding.
        _boundCurrencyData = null;
        
        
        
        RefreshPanelVisibility();
        RefreshLocalUI();
    }

    private void SetupInfoPanel(VisualElement infoCardRoot)
    {
        infoCardRoot.dataSource = _selectedEntityInfoData;
        infoCardRoot.style.display = DisplayStyle.None;
        Button closeBtn = infoCardRoot.Query<Button>("closeBtn");
        closeBtn.clicked += () =>
        {
            _selectedEntityInfoData.UiClose = true;
        };

        var infoCard = infoCardRoot.Q<VisualElement>("InfoCard");
        var upgradeCards = infoCardRoot.Q<VisualElement>("UpgradeCard");
        AddMouseHover(infoCard);
        AddMouseHover(upgradeCards);

        var pathAHolder = upgradeCards.Q<TemplateContainer>("PathAHolder");
        var pathBHolder = upgradeCards.Q<TemplateContainer>("PathBHolder");
 
        var pathABar = pathAHolder.Q<SegmentedBar>("UpgradeBar");
        var pathBBar = pathBHolder.Q<SegmentedBar>("UpgradeBar");
        
        var pathAButton = pathAHolder.Q<Button>("upgradeButton");
        var  pathBButton = pathBHolder.Q<Button>("upgradeButton");

        var AName = pathAHolder.Q<Label>("UpgradeNameLbl");
        var ACost = pathAHolder.Q<Label>("UpgradeCostLbl");
        
        var BName = pathBHolder.Q<Label>("UpgradeNameLbl");
        var BCost = pathBHolder.Q<Label>("UpgradeCostLbl");
        
        
        BindLabel(AName, nameof(_selectedEntityInfoData.UpgradeAName));
        BindLabel(ACost, nameof(_selectedEntityInfoData.UpgradeACost));
        
        BindLabel(BName,  nameof(_selectedEntityInfoData.UpgradeBName));
        BindLabel(BCost, nameof(_selectedEntityInfoData.UpgradeBCost));
        
        BindBarValue(pathABar, nameof(_selectedEntityInfoData.PathACurrentUpgradeCount));
        BindBarValue(pathBBar, nameof(_selectedEntityInfoData.PathBCurrentUpgradeCount));
        
        BindBarSegment(pathABar, nameof(_selectedEntityInfoData.PathAUpgradeCount));
        BindBarSegment(pathBBar, nameof(_selectedEntityInfoData.PathBUpgradeCount));
        
        BindBarButton(pathAButton, 1);
        BindBarButton(pathBButton, 0);
    }

    private static void BindSidePanel(VisualElement panel, PlayerUISO data)
    {
        if (panel == null)
            return;

        // Child labels inherit the SO from their panel.
        panel.dataSource = data;

        BindLabel(panel.Q<Label>("PlayerName"), nameof(data.PlayerName));
        BindLabel(panel.Q<Label>("PlayerHealth"), nameof(data.PlayerHealth));
    }

    private static void BindLabel(
        Label label,
        string propertyPath)
    {
        if (label == null)
            return;

        label.SetBinding("text", new DataBinding
        {
            dataSourcePath = new PropertyPath(propertyPath),
            bindingMode = BindingMode.ToTarget
        });
    }

    private static void BindBarValue(SegmentedBar bar, string propertyPath)
    {
        if (bar == null)
            return;

        bar.SetBinding("value", new DataBinding
        {
            dataSourcePath = new PropertyPath(propertyPath),
            bindingMode = BindingMode.ToTarget
        });
    }

    private static void BindBarSegment(SegmentedBar bar, string propertyPath)
    {
        if (bar == null)
            return;
        
        bar.SetBinding("segmentCount", new DataBinding
        {
            dataSourcePath = new PropertyPath(propertyPath),
            bindingMode = BindingMode.ToTarget
        });
    }

    private void BindBarButton(Button button, byte IsASide)
    {
        button.clicked += () =>
        {
            Events.OnUpgradeButtonClick?.Invoke(IsASide);
        };
    }

    // -----------------------------------------------
    // ECS INITIALIZATION
    // -----------------------------------------------

    private void TryInitializeECS()
    {
        foreach (var world in World.All)
        {
            if (!world.IsCreated)
                continue;

            if ((world.Flags & WorldFlags.GameClient)
                != WorldFlags.GameClient)
                continue;

            _world = world;
            _entityManager = world.EntityManager;

            _playerQuery = _entityManager.CreateEntityQuery(ComponentType.ReadOnly<PlayerTag>(), ComponentType.ReadOnly<ActorFaction>());

            _queryReady = true;
            _refreshRequested = true;

            break;
        }
    }

    // -----------------------------------------------
    // PLAYER DISCOVERY
    // -----------------------------------------------

    private void RefreshPlayers()
    {
        Entity newLeft = Entity.Null;
        Entity newRight = Entity.Null;
        Entity newLocal = Entity.Null;

        using var players = _playerQuery.ToEntityArray(Allocator.Temp);

        foreach (var entity in players)
        {
            Faction faction = (Faction)_entityManager.GetComponentData<ActorFaction>(entity).Value;

            switch (faction)
            {
                case Faction.PlayerA:
                    newLeft = entity;
                    break;

                case Faction.PlayerB:
                    newRight = entity;
                    break;

                default:
                    continue;
            }

            // Only the locally owned player has its
            // GhostOwnerIsLocal component enabled.
            if (_entityManager.HasComponent<GhostOwnerIsLocal>(entity) && _entityManager.IsComponentEnabled<GhostOwnerIsLocal>(entity))
            {
                newLocal = entity;
            }
        }

        SetSidePlayer(true, newLeft);
        SetSidePlayer(false, newRight);

        if (_player != newLocal)
        {
            _player = newLocal;
            _refreshRequested = true;

            // Prevent showing the old player's cards.
            _cardContainer?.Clear();
            
            RefreshEnemyPanelClass();
        }

        RefreshLocalUI();
    }
    
    private void RefreshEnemyPanelClass()
    {
        bool localIsLeft =
            _player != Entity.Null && _player == _leftEntity;

        bool localIsRight =
            _player != Entity.Null && _player == _rightEntity;

        // If local player is on the RIGHT, mark LEFT as enemy.
        _leftPanel?.EnableInClassList(
            PanelBaseClass, localIsRight);

        // If local player is on the LEFT, mark RIGHT as enemy.
        _rightPanel?.EnableInClassList(
            PanelBaseClass, localIsLeft);
    }

    private void SetSidePlayer(bool isLeft, Entity next)
    {
        Entity current = isLeft ? _leftEntity : _rightEntity;

        if (current == next)
            return;

        PlayerUISO data = isLeft ? leftData : rightData;

        // Clear the previous occupant's data.
        // On first assignment, data was already
        // cleared in Awake().
        if (current != Entity.Null)
            data.ResetData();

        if (isLeft)
            _leftEntity = next;
        else
            _rightEntity = next;

        RefreshPanelVisibility();
    }

    private void RefreshPanelVisibility()
    {
        if (_leftPanel != null)
        {
            _leftPanel.style.display =
                _leftEntity != Entity.Null
                    ? DisplayStyle.Flex
                    : DisplayStyle.None;
        }

        if (_rightPanel != null)
        {
            _rightPanel.style.display =
                _rightEntity != Entity.Null
                    ? DisplayStyle.Flex
                    : DisplayStyle.None;
        }
    }

    // -----------------------------------------------
    // LOCAL PLAYER CURRENCY
    // -----------------------------------------------

    private void RefreshLocalUI()
    {
        if (!_uiReady)
            return;
        
        
        PlayerUISO ownerData = GetData(_player);

        // Bind only when the local SO changes.
        if (ownerData != _boundCurrencyData)
        {
            _boundCurrencyData = ownerData;

            if (_currencyLabel != null)
            {
                if (ownerData == null)
                {
                    _currencyLabel.text = "hygcxdfsz";
                }
                else
                {
                    _currencyLabel.dataSource = ownerData;
                }
            }

            if (_player == _leftEntity)
            {
                _rightPanel.RegisterCallback<PointerEnterEvent>(_ =>
                {
                    UIInputState.PointerOverEnemy = true;
                }); 
                _rightPanel.RegisterCallback<PointerLeaveEvent>(_ =>
                {
                    UIInputState.PointerOverEnemy = false;
                });
                EnemyPanel = _rightPanel;
                _leftPanel.Add(_cardContainer);
                
            }else if (_player == _rightEntity)
            {
                _leftPanel.RegisterCallback<PointerEnterEvent>(_ =>
                {
                    UIInputState.PointerOverEnemy = true;
                }); 
                _leftPanel.RegisterCallback<PointerLeaveEvent>(_ =>
                {
                    UIInputState.PointerOverEnemy = false;
                });
                EnemyPanel = _leftPanel;
                _rightPanel.Add(_cardContainer);
            }
        }

        // Optional: existing local faction label.
        if (_factionLabel != null)
        {
            if (_player == _leftEntity &&
                _player != Entity.Null)
            {
                _factionLabel.text = Faction.PlayerA.ToString();
            }
            else if (_player == _rightEntity &&
                     _player != Entity.Null)
            {
                _factionLabel.text = Faction.PlayerB.ToString();
            }
            else
            {
                _factionLabel.text = "";
            }
        }
    }

    private PlayerUISO GetData(Entity entity)
    {
        if (entity == Entity.Null)
            return null;

        if (entity == _leftEntity)
            return leftData;

        if (entity == _rightEntity)
            return rightData;

        return null;
    }

    // -----------------------------------------------
    // ACCESS FROM ECS -> SO SYNC
    // -----------------------------------------------

    public bool TryGetData(
        World world,
        Entity entity,
        out PlayerUISO data)
    {
        data = null;

        if (!_queryReady || world != _world)
            return false;

        data = GetData(entity);

        return data != null;
    }

    // -----------------------------------------------
    // EXISTING BUILDING CARDS
    // -----------------------------------------------

    private void RebuildItems()
    {
        if (_cardContainer == null)
            return;

        if (!_queryReady ||
            _player == Entity.Null ||
            !_entityManager.Exists(_player))
            return;

        if (!_entityManager.HasBuffer<BuildCatalogEntry>(_player))
            return;

        if (cardAsset == null || Database.Instance == null)
            return;

        _cardContainer.Clear();

        var db = Database.Instance.Buildings_DB.Buildings;

        var playerSlots =
            _entityManager.GetBuffer<BuildCatalogEntry>(
                _player, true);

        for (int i = 0; i < playerSlots.Length; i++)
        {
            var entry = playerSlots[i];

            var item = cardAsset.CloneTree();
            var label = item.Q<Label>("itemName");

            if (label != null)
                label.text = db[i].Definition.Name;

            item.userData = entry.BuildingId;

            _cardContainer.Add(item);

            item.RegisterCallback<ClickEvent>(OnCardClicked);
        }
        
        _refreshRequested = false;
    }

    private void OnCardClicked(ClickEvent evt)
    {
        if (evt.currentTarget is VisualElement element &&
            element.userData is int id)
        {
            Events.OnButtonClick?.Invoke(id);
        }
    }

    public void RequestCatalogRefresh()
    {
        _refreshRequested = true;
    }

    // -----------------------------------------------
    // RESET / CLEANUP
    // -----------------------------------------------

    private void ResetECS()
    {
        if (_queryReady && _world != null && _world.IsCreated)
            _playerQuery.Dispose();

        _queryReady = false;
        _world = null;

        SetSidePlayer(true, Entity.Null);
        SetSidePlayer(false, Entity.Null);

        _player = Entity.Null;
        _refreshRequested = true;

        _cardContainer?.Clear();

        RefreshLocalUI();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;

        if (_panelRenderer != null)
            _panelRenderer.UnregisterUIReloadCallback(OnUiReload);
        
        ResetECS();

        // No SO destruction: they belong to the project.
    }


    public void AddClass(VisualElement element, string className)
    {
        if (element == null || element.ClassListContains(className))
            return;

        element.AddToClassList(className);
    }

    public void RemoveClass(VisualElement element, string className)
    {
        if (element == null || !element.ClassListContains(className))
            return;

        element.RemoveFromClassList(className);
    }

    private void AddMouseHover(VisualElement root)
    {
        root.RegisterCallback<PointerEnterEvent>(_ =>
        {
            UIInputState.PointerOverClickable = true;
        });

        root.RegisterCallback<PointerLeaveEvent>(_ =>
        {
            UIInputState.PointerOverClickable = false;
        });
    }
}


using System;
using System.Runtime.CompilerServices;
using Unity.Entities;
using Unity.Properties;
using UnityEngine;
using UnityEngine.UIElements;

[CreateAssetMenu(fileName = "SelectedEntityData", menuName = "GameUI/SelectedEntityData")]
public class SelectedEntityInfoCardSO : ScriptableObject, INotifyBindablePropertyChanged
{
    public event EventHandler<BindablePropertyChangedEventArgs> propertyChanged;
 
    void Notify([CallerMemberName]string property ="") => propertyChanged?.Invoke(this, new BindablePropertyChangedEventArgs(property));

    [SerializeField] private string _enttiyName;
    [SerializeField] private bool _show;
    [SerializeField] private Vector2 _position;
    [SerializeField] private string _damage;
    [SerializeField] private int _currentUpgradeCount;
    [SerializeField] private string _attackRange;
    
    //PathA
    [SerializeField] private int _pathAUpgradeCount;
    [SerializeField] private int _pathACurrentUpgradeCount;
    [SerializeField] private string _upgradeAName;
    [SerializeField] private string _upgradeACost;
    [SerializeField] private string _upgradeAAttributes;
    
    //PathB
    [SerializeField] private int _pathBUpgradeCount;
    [SerializeField] private int _pathBCurrentUpgradeCount;
    [SerializeField] private string _upgradeBName;
    [SerializeField] private string _upgradeBCost;
    [SerializeField] private string _upgradeBAttributes;
    
    public bool UiClose; 
    public bool ECSClose;
    public bool UIDirty;


    [CreateProperty]
    public string AttackRange
    {
        get => _attackRange;
        set
        {
            if (_attackRange == value)
                return;
            _attackRange = value;
            Notify();
        }
    }
    
    [CreateProperty]
    public int PathAUpgradeCount
    {
        get => _pathAUpgradeCount;
        set
        {
            if (_pathAUpgradeCount == value)
                return;
            _pathAUpgradeCount = value;
            Notify();
        }
    }

    [CreateProperty]
    public int PathACurrentUpgradeCount
    {
        get => _pathACurrentUpgradeCount;
        set
        {
            if (_pathACurrentUpgradeCount == value)
                return;
            _pathACurrentUpgradeCount = value;
            Notify();
        }
    }

    [CreateProperty]
    public int PathBCurrentUpgradeCount
    {
        get => _pathBCurrentUpgradeCount;
        set
        {
            if (_pathBCurrentUpgradeCount == value)
                return;
            _pathBCurrentUpgradeCount = value;
            Notify();
        }
    }

    [CreateProperty]
    public int PathBUpgradeCount
    {
        get => _pathBUpgradeCount;
        set
        {
            if (_pathBUpgradeCount == value)
                return;
            _pathBUpgradeCount = value;
            Notify();
        }
    }
    
    
    
    [CreateProperty]
    public string EntityName
    {
        get => _enttiyName;
        set
        {
            if (_enttiyName == value)
            {
                return;
            }

            _enttiyName = value;
            Notify();
        }
    }

    [CreateProperty]
    public bool Show
    {
        get => _show;
        set
        {
            if (_show == value)
            {
                return;
            }

            _show = value;
            Notify();
        } 
        
    }

    [CreateProperty]
    public Vector2 Position
    {
        get => _position;
        set
        {
            if (_position == value)
            {
                return;
            }
            _position = value;
            Notify();
        }
    }

    [CreateProperty]
    public string Damage
    {
        get => _damage;
        set
        {
            if (_damage == value)
            {
                return;
            }
            _damage = value;
            Notify();
        }
    }
    
    [CreateProperty]
    public string UpgradeAName
    {
        get => _upgradeAName;
        set
        {
            if (_upgradeAName == value)
            {
                return;
            }
            _upgradeAName = value;
            Notify();
        }
    }
    
    [CreateProperty]
    public string UpgradeBName
    {
        get => _upgradeBName;
        set
        {
            if (_upgradeBName == value)
            {
                return;
            }
            _upgradeBName = value;
            Notify();
        }
    }
    
    [CreateProperty]
    public string UpgradeACost
    {
        get => _upgradeACost;
        set
        {
            if (_upgradeACost == value)
            {
                return;
            }
            _upgradeACost = value;
            Notify();
        }
    }
    [CreateProperty]
    public string UpgradeBCost
    {
        get => _upgradeBCost;
        set
        {
            if (_upgradeBCost == value)
            {
                return;
            }
            _upgradeBCost = value;
            Notify();
        }
    }
    
    
    
    
    
    
    
    
    
    
    
    
    
    
    
    
    
    

    public void SetDamage(float value)
    {
        Damage = "Attack Damage : " + value.ToString("F2");
    }

    public void SetRange(float value)
    {
        AttackRange = "Attack Range : " + value.ToString("F2");
    }

    public void SetCostA(float value)
    {
        UpgradeACost = "Upgrade cost : " + value.ToString("F2");
    }
    public void SetCostB(float value)
    {
        UpgradeBCost = "Upgrade cost : " + value.ToString("F2");
    }

    public void SetAttackTime(float value)
    {
    }
    
    
    public void SetEntityName(string enttiyName)
    {
        EntityName =  enttiyName;
    }

    public void ResetData()
    {
        EntityName = "";
        Damage = "";
    }

    public void ResetA()
    {
        UpgradeAName = "";
        UpgradeACost = "";
    }

    public void ResetB()
    {
        UpgradeBName = "";
        UpgradeBCost = "";
    }
    
    
    
    
}
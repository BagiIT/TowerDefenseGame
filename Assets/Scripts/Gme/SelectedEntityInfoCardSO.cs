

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
    
    public bool UiClose; 
    public bool ECSClose;
    public bool UIDirty;
    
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
    public int CurrentUpgradeCount
    {
        get => _currentUpgradeCount;
        set
        {
            if (_currentUpgradeCount == value)
            {
                return;
            }
            _currentUpgradeCount = value;
            Notify();
        }
    }

    public void SetDamage(float value)
    {
        Damage = "Attack Damage : " + value.ToString("F2");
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
    
    
}
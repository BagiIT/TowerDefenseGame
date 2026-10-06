

using System;
using System.Runtime.CompilerServices;
using Unity.Properties;
using UnityEngine;
using UnityEngine.UIElements;

public class GameUIState : INotifyBindablePropertyChanged
{
    public static GameUIState Instance { get; private set; } = null!;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void RuntimeInitializeOnLoad() => Instance = new GameUIState();
    
    const string k_PlayerNameKey = "PlayerName";

    GameUIState()
    {
        m_PlayerName = PlayerPrefs.GetString(k_PlayerNameKey, Environment.UserName);
    }
    public event EventHandler<BindablePropertyChangedEventArgs> propertyChanged;
    
    void Notify([CallerMemberName]string property = "") => propertyChanged?.Invoke(this, new BindablePropertyChangedEventArgs(property));
    
    private string m_PlayerName;
    [CreateProperty]
    public string PlayerName
    {
        get => m_PlayerName;
        set
        {
            if (m_PlayerName == value)
            {
                return;
            }
            m_PlayerName = value;
            PlayerPrefs.SetString(k_PlayerNameKey, value);
        }
        
    }

    private string m_PlayerCurrency;
    [CreateProperty]
    public string PlayerCurency
    {
        get => m_PlayerCurrency;
        set
        {
            if (m_PlayerCurrency == value)
            {
                return;
            }
            m_PlayerCurrency = value;
            Notify();
        }
    }
    
    private string m_PlayerHealth;
    [CreateProperty]
    public string PlayerHealth
    {
        get => m_PlayerHealth;
        set
        {
            if (m_PlayerHealth == value)
            {
                return;
            }
            m_PlayerHealth = value;
            Notify();
        }
    }

}
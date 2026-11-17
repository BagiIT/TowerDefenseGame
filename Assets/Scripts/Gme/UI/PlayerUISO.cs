using System;
using System.Runtime.CompilerServices;
using Unity.Properties;
using UnityEngine;
using UnityEngine.UIElements;

[CreateAssetMenu(fileName = "PlayerUI", menuName = "GameUI/PlayerUI")]
public class PlayerUISO : ScriptableObject, INotifyBindablePropertyChanged
{
    public event EventHandler<BindablePropertyChangedEventArgs> propertyChanged;
    void Notify([CallerMemberName]string property = "") => propertyChanged?.Invoke(this, new BindablePropertyChangedEventArgs(property));
    
    const string k_PlayerNameKey = "PlayerName";
    
    
    
    [SerializeField]private string m_PlayerName;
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
            //PlayerPrefs.SetString(k_PlayerNameKey, value);
            Notify();
        }
        
    }

    [SerializeField]private string m_PlayerCurrency;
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
    
    [SerializeField]private string m_PlayerHealth;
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
            PlayerPrefs.SetString(k_PlayerNameKey, value);
            Notify();
        }
    }
    [SerializeField]private string m_PlayerFaction;
    [CreateProperty]
    public string PlayerFaction
    {
        get => m_PlayerFaction;
        set
        {
            if (m_PlayerFaction == value)
            {
                return;
            }
            m_PlayerFaction = value;
            Notify();
        }
    }

    public void SetHealth(float current, float max)
    {
        PlayerHealth = $"{current:0} / {max:0}";
        
    }

    public void ResetData()
    {
        PlayerName = "";
        PlayerHealth = "0";
        PlayerCurency = "0";
    }
}

/*
public class GameUIState
{
    /*
    public static GameUIState Instance { get; private set; } = null!;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void RuntimeInitializeOnLoad() => Instance = new GameUIState();
    
    

    GameUIState()
    {
        m_PlayerName = PlayerPrefs.GetString(k_PlayerNameKey, Environment.UserName);
    }
    public event EventHandler<BindablePropertyChangedEventArgs> propertyChanged;
    */
//}
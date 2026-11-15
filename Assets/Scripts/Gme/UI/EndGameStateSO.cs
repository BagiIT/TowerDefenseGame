using System;
using System.Runtime.CompilerServices;
using Unity.Properties;
using UnityEngine;
using UnityEngine.UIElements;

public enum MatchResaults
{
    None,
    Winner,
    Loser
}

[CreateAssetMenu(menuName = "UI/UI_MatchResaultsSO", fileName = "UI_EndGameStateSO")]
public class EndGameStateSO : ScriptableObject, INotifyBindablePropertyChanged
{
    public event EventHandler<BindablePropertyChangedEventArgs> propertyChanged;
    void Notify([CallerMemberName]string property ="") => propertyChanged?.Invoke(this, new BindablePropertyChangedEventArgs(property));

    [SerializeField] private bool _show;
    [SerializeField] private string _matchResault;
    [SerializeField] private int _timeUntilReturned;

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
    public string MatchResault
    {
        get => _matchResault;
        set
        {
            if (_matchResault == value)
            {
                return;
            }

            _matchResault = value;
            Notify();
        }
    }

    [CreateProperty]
    public int TimeUntilReturned
    {
        get => _timeUntilReturned;
        set
        {
            if (_timeUntilReturned == value)
            {
                return;
            }

            _timeUntilReturned = value;
            Notify();
        }
    }

    public void SetMatchState(MatchResaults state)
    {
        MatchResault = "<u> " + state.ToString() + "</u>";
    }
}

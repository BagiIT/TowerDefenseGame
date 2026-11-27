using System;
using Unity.Properties;
using UnityEngine;
using UnityEngine.UIElements;

[CreateAssetMenu(menuName = "UI/TargetingModeSO")]
public class SelectedTargetingSO : ScriptableObject, INotifyBindablePropertyChanged
{
    private int? _selectedUnitId;
    private UnitSelectionType _requestedTargetingMode;
    private UnitSelectionType _confirmedTargetingMode;
    private ChangeTargetingModeRpc? _pendingRequest;

    public event EventHandler<BindablePropertyChangedEventArgs> propertyChanged;

    [CreateProperty]
    public UnitSelectionType RequestedTargetingMode
    {
        get => _requestedTargetingMode;
        set
        {
            if (_selectedUnitId is not int unitId || value == _requestedTargetingMode)
                return;

            _pendingRequest = new ChangeTargetingModeRpc
            {
                UnitId = unitId,
                Mode = (byte)value,
            };

            SetDisplayedMode(value);
        }
    }

    [CreateProperty]
    public UnitSelectionType ConfirmedTargetingMode => _confirmedTargetingMode;

    public void SelectUnit(int unitId, UnitSelectionType confirmedMode)
    {
        _selectedUnitId = unitId;
        UpdateConfirmedMode(unitId, confirmedMode);
        SetDisplayedMode(confirmedMode);
    }

    public void ClearSelection()
    {
        _selectedUnitId = null;
    }

    public void UpdateConfirmedMode(int unitId, UnitSelectionType mode)
    {
        if (_selectedUnitId != unitId || _confirmedTargetingMode == mode)
            return;

        _confirmedTargetingMode = mode;
        Notify(nameof(ConfirmedTargetingMode));
    }

    public bool TryTakeTargetingModeRequest(out ChangeTargetingModeRpc request)
    {
        if (_pendingRequest is not { } pending)
        {
            request = default;
            return false;
        }

        request = pending;
        _pendingRequest = null;
        return true;
    }

    public void RestoreConfirmedMode()
    {
        SetDisplayedMode(_confirmedTargetingMode);
    }

    private void SetDisplayedMode(UnitSelectionType mode)
    {
        if (_requestedTargetingMode == mode)
            return;

        _requestedTargetingMode = mode;
        Notify(nameof(RequestedTargetingMode));
    }

    private void Notify(BindingId property)
    {
        propertyChanged?.Invoke(this, new BindablePropertyChangedEventArgs(property));
    }
}

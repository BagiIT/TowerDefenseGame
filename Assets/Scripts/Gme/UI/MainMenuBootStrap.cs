using UnityEngine;
using UnityEngine.UIElements;


[RequireComponent(typeof(PanelRenderer))]
public class MainMenuBootStrap : MonoBehaviour
{
    private PanelRenderer _panelRenderer;
    private int _uiVersion = -1;
    private void Awake()
    {
        _panelRenderer = GetComponent<PanelRenderer>();
        _panelRenderer.RegisterUIReloadCallback(OnUiReload);
    }

    private void OnUiReload(PanelRenderer panelRenderer, VisualElement rootElement, int version)
    {
        if (_uiVersion == version)
            return;

        _uiVersion = version;

        var btn = rootElement.Q<Button>("quitAppBtn");
        btn.clicked += () =>
        {
            Debug.Log("dmaskdmasmk");
            Application.Quit();
        };
    }
}

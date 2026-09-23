using System;
using Unity.Entities;

using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[UnityEngine.Scripting.Preserve]
public partial class GameBootstrap : Unity.Netcode.ClientServerBootstrap
{
    public override bool Initialize(string defaultWorldName)
    {
        if (!DetermineIfBootstrappingEnabled())
            return false;

        var activeScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        var isFrontend = activeScene.Contains("MainMenu");

        if (IsServerPlatform)
        {
            if (isFrontend)
            {
                Debug.LogWarning($"[FrontendBootstrap] Server build loaded the isFrontend scene ('{activeScene}'), but cannot run it, so defaulting to'!");
                activeScene = "Game";
                isFrontend = false;
            }
        }
        if (isFrontend)
        {
            AutoConnectPort = 0; // Disable the auto-connect in the frontend.
            CreateLocalWorld(defaultWorldName); // Don't create the Client & Server worlds,
            // as we do so conditionally (depending on what the user chooses
            // via the FrontendHUD UI).
        }         else
        {
            // This will enable auto connect. We only enable auto connect if we are not going through frontend.
            // The frontend will parse and validate the address before connecting manually.
            // Using this auto connect feature will deal with the client only connect address from PlayMode Tools
            AutoConnectPort = 7979;

            if (RequestedPlayType == PlayType.Client)
            {
                //return false;
                CreateClientWorld("ClientWorld");
            }else if (RequestedPlayType == PlayType.ClientAndServer)
            {
                CreateDefaultClientServerWorlds();
            }
            else if (RequestedPlayType == PlayType.Server)
            {
                CreateServerWorld("ServerWorld");
            }
            // Create the appropriate worlds, which we can then load sub-scenes directly into:
            

            // We're not in the frontend, so load directly into whatever gameplay scene is chosen by the above bootstrap flow.
            // We may need to change scene here, so do so:
            if (activeScene != "MainMenu")
            {
                SceneManager.LoadScene(activeScene, LoadSceneMode.Single);
            }
        }

        return true;
    }

    private static bool IsServerPlatform => Application.platform == RuntimePlatform.LinuxServer
                                            || Application.platform == RuntimePlatform.WindowsServer
                                            || Application.platform == RuntimePlatform.OSXServer;
}
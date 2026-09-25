using System;
using System.Net;
using System.Net.Sockets;
using Unity.Entities;
using Unity.Netcode;
using Unity.Networking.Transport;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;


[AutoStaticsCleanup]
public partial class ConnectionManager : MonoBehaviour
{
    /*
    [SerializeField] private string _ip = "127.0.0.1";
    [SerializeField] private ushort _port = 7979;

    private static NetcodeWorld ServerWorld= null;
    private static NetcodeWorld ClientWorld = null;
    
    public enum Role
    {
        ServerClient = 0,
        Server = 1,
        Client =2
    }


    private static Role _role = Role.ServerClient;
    private void Start()
    {
        if (Application.isEditor)
        {
            _role = Role.ServerClient;
        }else if (GameUtil.IsServerPlatform)
        {
            _role = Role.Server;
        }
        else
        {
            _role = Role.Client;
        }
        
        Connect();
    }

    private void Connect()
    {
        
    }*/
    
}
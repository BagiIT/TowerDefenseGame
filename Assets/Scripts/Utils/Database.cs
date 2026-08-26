using System;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;


public partial class Database : MonoBehaviour
{
    [SerializeField] private BuildingDatabase buildings_DB;
    public BuildingDatabase Buildings_DB => buildings_DB;
    public static Database Instance {get; private set;}

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
}
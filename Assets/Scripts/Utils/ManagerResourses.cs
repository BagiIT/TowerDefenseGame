using System;
using UnityEngine;
using UnityEngine.VFX;

public class ManagerResourses : MonoBehaviour
{
    public VisualEffect BulletGraph;
    public VisualEffect ExplosionsGraph;
    public VisualEffect ArcherGraph;

    private void Awake()
    {
        VFXReferences.BulletGraph = BulletGraph;
        VFXReferences.ExplosionsGraph = ExplosionsGraph;
    }
}

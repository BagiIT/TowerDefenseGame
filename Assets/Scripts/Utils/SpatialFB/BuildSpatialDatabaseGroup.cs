using Unity.Entities;

[UpdateAfter(typeof(BeginSimulationMainThreadGroup))]
public partial class BuildSpatialDatabaseGroup : ComponentSystemGroup
{
    
}

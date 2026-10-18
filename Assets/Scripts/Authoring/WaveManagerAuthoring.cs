using Unity.Entities;
using UnityEngine;

public class WaveManagerAuthoring : MonoBehaviour
{
    private class WaveManagerAuthoringBaker : Baker<WaveManagerAuthoring>
    {
        public override void Bake(WaveManagerAuthoring authoring)
        {
            var e = GetEntity(TransformUsageFlags.None);
            AddComponent(e, new WaveManager
            {
                CurrentWaveIndex = 0,
                WaveActive = 0,
                WaveResetTime = 2f,
                WaveScaleValue = 1
            });
            AddComponent(e, new ActiveWaveData
            {
                PlayerAWaveEnemyCount = 0,
                PlayerAEnemyLeft = 0,
                
                PlayerBWaveEnemyCount = 0,
                PlayerBEnemyLeft = 0,
                
                WaveSpawnFrequency = 0f
            });
        }
    }
}
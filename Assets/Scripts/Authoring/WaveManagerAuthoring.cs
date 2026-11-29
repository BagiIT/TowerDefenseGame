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
                WaveScaleValue = 2,
                BaseEnemyCount = 5,
                ExtraEnemiesPerWave = 1,

                SpeedIncreaseEveryWave = 3,
                BaseMinSpeed = 1f,
                BaseMaxSpeed = 1.4f,
                SpeedIncreasePerTier = 0.2f,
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
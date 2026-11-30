using Unity.Entities;
using UnityEngine;

// 적 스폰 설정과 적 프리팹 베이킹
public class EnemySpawnerAuthoring : MonoBehaviour
{
    public GameObject EnemyPrefab;
    [Tooltip("적 처치 시 떨어지는 경험치 보석 프리팹 (ExpGemAuthoring 포함)")]
    public GameObject ExpGemPrefab;
    [Tooltip("스폰 간격(초)")] public float SpawnInterval = 0.5f;
    [Tooltip("한 번에 스폰하는 기본 마릿수")] public int SpawnCountPerWave = 2;
    [Tooltip("이 시간(초)마다 웨이브당 마릿수 +1")] public float RampUpSeconds = 30f;
    public int MaxEnemies = 1000;
    [Tooltip("플레이어 기준 스폰 거리 (화면 밖)")] public float SpawnRadius = 12f;

    class Baker : Baker<EnemySpawnerAuthoring>
    {
        public override void Bake(EnemySpawnerAuthoring authoring)
        {
            if (authoring.EnemyPrefab == null) return;

            Entity entity = GetEntity(TransformUsageFlags.None);
            AddComponent(entity, new EnemySpawner
            {
                Prefab = GetEntity(authoring.EnemyPrefab, TransformUsageFlags.Dynamic),
                Interval = Mathf.Max(0.05f, authoring.SpawnInterval),
                CountPerWave = Mathf.Max(1, authoring.SpawnCountPerWave),
                RampUpSeconds = Mathf.Max(1f, authoring.RampUpSeconds),
                MaxEnemies = authoring.MaxEnemies,
                Radius = authoring.SpawnRadius,
            });

            if (authoring.ExpGemPrefab != null)
            {
                AddComponent(entity, new ExpDropConfig
                {
                    GemPrefab = GetEntity(authoring.ExpGemPrefab, TransformUsageFlags.Dynamic)
                });
            }
        }
    }
}

public struct EnemySpawner : IComponentData
{
    public Entity Prefab;
    public float Interval;
    public int CountPerWave;
    public float RampUpSeconds;
    public int MaxEnemies;
    public float Radius;

    public float Timer;
    public float Elapsed;
}

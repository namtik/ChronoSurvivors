using Unity.Mathematics;
using UnityEngine;

// 정해진 시간에 보스를 소환하고 보스 상태를 UI에 제공
public class BossDirector : MonoBehaviour
{
    private struct WaveSpec
    {
        public float Time;
        public float MaxHp;
        public float Scale;
        public float ContactDps;
        public float MoveSpeed;
        public int ExpValue;
    }

    private static readonly WaveSpec[] Waves =
    {
        new WaveSpec { Time = 300f, MaxHp = 1500f, Scale = 2.4f, ContactDps = 30f, MoveSpeed = 2.2f, ExpValue = 40 },
        new WaveSpec { Time = 600f, MaxHp = 4500f, Scale = 2.9f, ContactDps = 45f, MoveSpeed = 2.5f, ExpValue = 80 },
    };

    private const float SpawnDistance = 11f;
    private const float BossHitRadius = 1.4f;
    public const float WarningDuration = 3f;

    public static BossDirector Instance { get; private set; }

    public bool BossAlive { get; private set; }
    public float BossHp { get; private set; }
    public float BossMaxHp { get; private set; }
    public int BossWave { get; private set; }
    public float WarningLeft { get; private set; } // 출현 경고 표시 남은 시간

    private int _nextWave;

    // 다음 보스가 나오는 경과 시간(초). 남은 보스가 없으면 음수
    public float NextBossTime => _nextWave < Waves.Length ? Waves[_nextWave].Time : -1f;

    private void Awake() => Instance = this;

    public void ResetRun()
    {
        _nextWave = 0;
        BossAlive = false;
        WarningLeft = 0f;
    }

    private void Update()
    {
        if (WarningLeft > 0f) WarningLeft -= Time.deltaTime;
        if (!GameManager.IsPlaying) return;

        if (_nextWave < Waves.Length && GameManager.Instance.ElapsedTime >= Waves[_nextWave].Time)
            SpawnWave(_nextWave++);

        bool alive = EcsBridge.TryGetBoss(out float hp, out float maxHp, out int wave);
        if (BossAlive && !alive) OnBossDefeated();
        BossAlive = alive;
        if (alive)
        {
            BossHp = hp;
            BossMaxHp = maxHp;
            BossWave = wave;
        }
    }

    // 다음 차례의 보스를 지금 소환 (테스트용)
    public void SpawnNextNow()
    {
        if (_nextWave < Waves.Length) SpawnWave(_nextWave++);
    }

    private void SpawnWave(int index)
    {
        PlayerController player = PlayerController.Instance;
        if (player == null) return;

        WaveSpec w = Waves[index];
        float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
        Vector3 p = player.transform.position + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * SpawnDistance;
        if (!EcsBridge.SpawnBoss(index + 1, new float2(p.x, p.y), w.MaxHp, w.Scale, BossHitRadius, w.ContactDps, w.MoveSpeed, w.ExpValue)) return;

        WarningLeft = WarningDuration;
        GameFeel.Shake(0.35f, 0.6f);
        if (GameAssets.Instance != null) AudioManager.Play(GameAssets.Instance.TimeStop, 0.8f, 0.1f, 0f, 0.6f);
        Debug.Log($"[Boss] wave {index + 1} spawned hp={w.MaxHp}");
    }

    private void OnBossDefeated()
    {
        if (GameManager.Instance != null) GameManager.Instance.AddBossKill();
        GameFeel.Shake(0.5f, 0.5f);
        GameFeel.HitStop(0.15f);
        if (GameAssets.Instance != null) AudioManager.Play(GameAssets.Instance.LevelUp, 0.9f, 0.1f, 0f);
        Debug.Log($"[Boss] wave {BossWave} defeated");
    }
}

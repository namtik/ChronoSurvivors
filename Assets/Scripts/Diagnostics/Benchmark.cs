using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Unity.Mathematics;
using UnityEngine;

// 적 수에 따른 프레임 시간과 시스템별 비용을 측정해 CSV로 저장 (-benchmark)
public class Benchmark : MonoBehaviour
{
    private static readonly int[] EnemyCounts = { 250, 500, 1000, 2500, 5000, 10000, 20000 };
    private const float EnemyDensity = 1f; // 단위 면적당 적 수
    private const float WarmupSeconds = 1.5f;
    private const float MeasureSeconds = 4f;
    private const uint Seed = 1234u;

    private static readonly string[] Probes = { "combat", "grid", "move", "render", "target" };

    public static bool Requested => System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-benchmark") >= 0;

    private int _extraHitboxes;      // 매 프레임 추가하는 피해 0짜리 판정 수 (부하 시험용)
    private float _spawnRadius;
    private Unity.Mathematics.Random _random = new Unity.Mathematics.Random(Seed);

    private static string Arg(string name, string fallback)
    {
        string[] args = System.Environment.GetCommandLineArgs();
        int i = System.Array.IndexOf(args, name);
        return i >= 0 && i + 1 < args.Length ? args[i + 1] : fallback;
    }

    private IEnumerator Start()
    {
        bool grid = Arg("-collision", "grid") != "brute";
        bool culling = Arg("-culling", "on") != "off";
        bool separation = Arg("-separation", "on") != "off";
        _extraHitboxes = int.Parse(Arg("-extrahitboxes", "0"), CultureInfo.InvariantCulture);
        string mode = (grid ? "grid" : "brute") + (culling ? "" : "_nocull") + (separation ? "" : "_nosep") + (_extraHitboxes > 0 ? "_h" + _extraHitboxes : "");
        EcsSpriteRenderSystem.UseCulling = culling;
        string outPath = Arg("-benchout", $"benchmark_{mode}.csv");
        EnemyCombatSystem.UseSpatialGrid = grid;
        EnemySystem.UseSeparation = separation;

        yield return new WaitForSecondsRealtime(1f);
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = -1;

        GameManager gm = GameManager.Instance;
        gm.SelectCharacter(gm.Characters[0]);
        gm.StartGame();
        yield return null;

        if (Camera.main != null) Camera.main.aspect = 16f / 9f;
        PlayerController player = PlayerController.Instance;
        player.Invincible = true;
        EcsBridge.DisableSpawning();
        UpgradeManager.Instance.DebugApplyAllAvailable();

        var csv = new StringBuilder("mode,enemies,frames,avg_frame_ms,p95_frame_ms,fps,hitboxes,visible,combat_ms,grid_ms,move_ms,render_ms,target_ms\n");
        CultureInfo inv = CultureInfo.InvariantCulture;

        foreach (int count in EnemyCounts)
        {
            PerfProbe.Enabled = false;
            EcsBridge.DestroyEnemies();
            Vector3 p = player.transform.position;
            float radius = math.sqrt(count / (math.PI * EnemyDensity));
            _spawnRadius = radius;
            EcsBridge.SpawnStaticEnemies(count, new float2(p.x, p.y), radius, Seed);
            yield return new WaitForSecondsRealtime(WarmupSeconds);

            PerfProbe.Reset();
            PerfProbe.Enabled = true;
            var frames = new List<float>();
            float end = Time.realtimeSinceStartup + MeasureSeconds;
            while (Time.realtimeSinceStartup < end)
            {
                yield return null;
                frames.Add(Time.unscaledDeltaTime * 1000f);
            }
            PerfProbe.Enabled = false;

            int n = frames.Count;
            float sum = 0f;
            foreach (float f in frames) sum += f;
            frames.Sort();
            float avg = sum / n;
            float p95 = frames[Mathf.Min(n - 1, (int)(n * 0.95f))];

            csv.Append(string.Format(inv, "{0},{1},{2},{3:0.000},{4:0.000},{5:0.0},{6:0.0},{7:0}", mode, count, n, avg, p95, 1000f / avg, PerfProbe.Get("hitboxes") / n, PerfProbe.Get("visible") / n));
            foreach (string key in Probes) csv.Append(string.Format(inv, ",{0:0.0000}", PerfProbe.Get(key) / n));
            csv.Append('\n');

            Debug.Log(string.Format(inv, "[Bench] {0} enemies={1} avg={2:0.00}ms fps={3:0} combat={4:0.000}ms grid={5:0.000}ms render={6:0.000}ms move={7:0.000}ms",
                mode, count, avg, 1000f / avg, PerfProbe.Get("combat") / n, PerfProbe.Get("grid") / n, PerfProbe.Get("render") / n, PerfProbe.Get("move") / n));
        }

        File.WriteAllText(outPath, csv.ToString());
        Debug.Log("[Bench] saved " + Path.GetFullPath(outPath));
        Application.Quit(0);
    }

    private void Update()
    {
        if (_extraHitboxes <= 0 || _spawnRadius <= 0f || PlayerController.Instance == null) return;

        Vector3 c = PlayerController.Instance.transform.position;
        for (int i = 0; i < _extraHitboxes; i++)
        {
            float2 p = new float2(c.x, c.y) + _random.NextFloat2Direction() * _spawnRadius * math.sqrt(_random.NextFloat());
            EnemyCombatSystem.QueueExplosion(new Vector2(p.x, p.y), 0.5f, 0f);
        }
    }
}

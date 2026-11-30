using System.Collections;
using UnityEngine;

// 화면 없이 주요 흐름을 자동으로 확인하는 테스트
public class SmokeTest : MonoBehaviour
{
    private int _errors;

    public static bool Requested => System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-smoketest") >= 0;

    private void OnEnable() => Application.logMessageReceived += OnLog;
    private void OnDisable() => Application.logMessageReceived -= OnLog;

    private void OnLog(string condition, string stackTrace, LogType type)
    {
        if (type == LogType.Exception || type == LogType.Error) _errors++;
    }

    // 바닥 장식끼리 최소 간격보다 가까운 쌍이 있으면 오류
    private void CheckDecorSpacing()
    {
        const float minGap = 1.49f;
        var decor = new System.Collections.Generic.List<Bounds>();
        foreach (SpriteRenderer sr in FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
            if (sr.enabled && sr.name == "Decor" && sr.sprite != null) decor.Add(sr.bounds);

        int close = 0;
        for (int i = 0; i < decor.Count; i++)
        {
            for (int j = i + 1; j < decor.Count; j++)
            {
                Bounds a = decor[i], b = decor[j];
                float gapX = Mathf.Abs(a.center.x - b.center.x) - a.extents.x - b.extents.x;
                float gapY = Mathf.Abs(a.center.y - b.center.y) - a.extents.y - b.extents.y;
                if (Mathf.Max(gapX, gapY) < minGap) close++;
            }
        }
        Debug.Log($"[Smoke] decor count={decor.Count} too_close={close}");
        if (close > 0) _errors++;
    }

    // 업적 해금, 영구 강화 구매와 적용, 환불, 저장 파일 왕복 확인 (임시 저장 파일 사용)
    private IEnumerator MetaCheck(GameManager gm)
    {
        MetaProgress.ResetAll();
        CharacterData locked = null;
        foreach (CharacterData c in gm.Characters) if (!MetaProgress.IsUnlocked(c)) { locked = c; break; }
        gm.SelectCharacter(locked);
        bool blocked = locked != null && gm.SelectedCharacter != locked;

        MetaProgress.AddShards(500);
        MetaUpgradeDef hp = MetaProgress.Def(MetaStat.MaxHP), reroll = MetaProgress.Def(MetaStat.Reroll);
        bool bought = MetaProgress.Buy(hp) && MetaProgress.Buy(hp) && MetaProgress.Buy(reroll);
        int expectedShards = 500 - hp.CostFor(0) - hp.CostFor(1) - reroll.CostFor(0);

        gm.SelectCharacter(gm.Characters[0]);
        gm.StartGame();
        yield return null;
        float maxHp = PlayerController.Instance.MaxHP;
        float expectedHp = gm.Characters[0].MaxHP + 2f * hp.PerLevel;
        int rerolls = UpgradeManager.Instance.RerollsMax;
        MetaProgress.Load();
        bool applied = MetaProgress.Shards == expectedShards && Mathf.Abs(maxHp - expectedHp) < 0.01f && rerolls == UpgradeManager.RerollsPerRun + 1;
        int refund = MetaProgress.RefundAll();
        bool refunded = MetaProgress.Shards == 500 && MetaProgress.GetLevel(MetaStat.MaxHP) == 0;

        RunResult r = MetaProgress.RecordRun(gm.Characters[0], 310f, 50, 5, 1, false);
        MetaProgress.Load();
        int unlockedCount = 0;
        foreach (CharacterData c in gm.Characters) if (MetaProgress.IsUnlocked(c)) unlockedCount++;
        Debug.Log($"[Smoke] meta blocked={blocked} bought={bought} applied={applied} maxhp={maxHp:0}/{expectedHp:0} rerolls={rerolls} refund={refund} refunded={refunded} achievements={r.NewAchievements.Count} unlocked={unlockedCount}/{gm.Characters.Count}");
        if (!blocked || !bought || !applied || !refunded || r.NewAchievements.Count != MetaProgress.Achievements.Length || unlockedCount != gm.Characters.Count) _errors++;
        MetaProgress.RefundAll();
    }

    // 포탑이 쏜 탄이 날아가는 중에 시간 정지를 걸어 탄이 멈추는지 확인
    private IEnumerator TurretAndTimeStopCheck(GameManager gm)
    {
        gm.SelectCharacter(gm.Characters[0]);
        gm.StartGame();
        yield return new WaitForSecondsRealtime(0.5f);

        int firedBefore = TurretSystem.Fired;
        Vector3 pp = PlayerController.Instance.transform.position;
        EcsBridge.SpawnTurret(new Unity.Mathematics.float2(pp.x + 5f, pp.y));
        float wait = 0f;
        while (TurretSystem.Fired == firedBefore && wait < 3f) { wait += Time.unscaledDeltaTime; yield return null; }
        Debug.Log($"[Smoke] turret fired={TurretSystem.Fired - firedBefore}");
        if (TurretSystem.Fired == firedBefore) { _errors++; yield break; }

        yield return new WaitForSecondsRealtime(0.15f);
        TimeCoreSystem.Instance.ActivateAbility();
        Debug.Log("[Smoke] time stop with bullets");
        yield return new WaitForSecondsRealtime(0.2f);

        var before = new System.Collections.Generic.List<Unity.Mathematics.float2>();
        var after = new System.Collections.Generic.List<Unity.Mathematics.float2>();
        EcsBridge.GetBulletPositions(before);
        yield return new WaitForSecondsRealtime(1f);
        EcsBridge.GetBulletPositions(after);

        float moved = 0f;
        for (int i = 0; i < Mathf.Min(before.Count, after.Count); i++)
            moved = Mathf.Max(moved, Unity.Mathematics.math.distance(before[i], after[i]));
        Debug.Log($"[Smoke] bullets in flight={before.Count} moved during time stop={moved:0.000}");
        if (before.Count == 0 || after.Count != before.Count || moved > 0.01f) _errors++;

        yield return new WaitForSecondsRealtime(2.5f);
        EcsBridge.GetBulletPositions(after);
        Debug.Log($"[Smoke] after time stop bullets={after.Count}");
    }

    private IEnumerator Start()
    {
        yield return new WaitForSecondsRealtime(1f);
        GameManager gm = GameManager.Instance;
        CheckDecorSpacing();
        yield return MetaCheck(gm);

        foreach (CharacterData character in gm.Characters)
        {
            gm.SelectCharacter(character);
            gm.StartGame();
            Debug.Log($"[Smoke] start {character.name} ability={(character.TimeAbility != null ? character.TimeAbility.name : "none")}");
            yield return new WaitForSecondsRealtime(2f);

            TimeCoreSystem.Instance.ActivateAbility();
            yield return null;
            Debug.Log($"[Smoke] ability active={TimeCoreSystem.Instance.IsAbilityActive} scale={TimeCoreSystem.Instance.CurrentTimeScale}");
            yield return new WaitForSecondsRealtime(5f);
            Debug.Log($"[Smoke] after ability active={TimeCoreSystem.Instance.IsAbilityActive} scale={TimeCoreSystem.Instance.CurrentTimeScale}");

            int applied = UpgradeManager.Instance.DebugApplyAllAvailable();
            Weapon w = PlayerController.Instance.EquippedWeapon;
            Debug.Log($"[Smoke] upgrades applied={applied} pierce={w.Pierce} crit={w.CritChance:0.00} burst={w.BurstShots} " +
                      $"knock={w.Knockback:0.00} slow={w.SlowOnHit:0.0} explode={w.ExplodeEvery} power={TimeCoreSystem.Instance.AbilityPowerLevel}");

            BossDirector boss = BossDirector.Instance;
            boss.SpawnNextNow();
            yield return new WaitForSecondsRealtime(1f);
            float bossHpBefore = boss.BossHp;
            TimeCoreSystem.Instance.ActivateAbility();
            yield return new WaitForSecondsRealtime(6f);
            Debug.Log($"[Smoke] boss alive={boss.BossAlive} wave={boss.BossWave} hp={boss.BossHp:0}/{boss.BossMaxHp:0} kills={gm.BossKills}");
            if (boss.BossAlive && boss.BossHp >= bossHpBefore) { Debug.LogError("[Smoke] boss took no damage"); }
            if (!boss.BossAlive && gm.BossKills == 0) { Debug.LogError("[Smoke] boss missing"); }
            Debug.Log($"[Smoke] end {character.name} state={gm.CurrentState} kills={gm.Kills} hp={PlayerController.Instance.CurrentHP:0}");
            Debug.Log($"[Smoke] projectiles created={Projectile.CreatedCount} reused={Projectile.ReusedCount}");
            Debug.Log($"[Smoke] damage weapon={DamageStats.Get(DamageSource.Weapon):0} orbit={DamageStats.Get(DamageSource.OrbitBlades):0} explosion={DamageStats.Get(DamageSource.Explosion):0}");
            if (DamageStats.Get(DamageSource.Weapon) <= 0f) _errors++;
        }

        yield return TurretAndTimeStopCheck(gm);

        gm.StartGame();
        yield return new WaitForSecondsRealtime(1f);
        gm.DebugSetElapsed(GameManager.RunDuration - 0.5f);
        yield return new WaitForSecondsRealtime(1.5f);
        Debug.Log($"[Smoke] victory state={gm.CurrentState}");
        if (gm.CurrentState != GameState.Victory) _errors++;

        int shardsBefore = MetaProgress.Shards;
        MetaProgress.Load();
        CharacterRecord rec = MetaProgress.RecordOf(gm.SelectedCharacter);
        Debug.Log($"[Smoke] meta reload shards={MetaProgress.Shards} (before {shardsBefore}) runs={(rec != null ? rec.Runs : 0)} wins={(rec != null ? rec.Wins : 0)} path={MetaProgress.SavePath}");
        if (MetaProgress.Shards != shardsBefore || rec == null || rec.Wins < 1) _errors++;

        CheckDecorSpacing();
        bool pass = _errors == 0;
        Debug.Log(pass ? "[Smoke] PASS" : $"[Smoke] FAIL errors={_errors}");
        Application.Quit(pass ? 0 : 1);
    }
}

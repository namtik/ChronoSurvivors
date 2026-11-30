using System.Collections;
using UnityEngine;

// 되감기: 몇 초 전의 위치와 체력으로 돌아가는 능력
[CreateAssetMenu(fileName = "Rewind", menuName = "Chrono/Ability/Rewind")]
public class RewindAbility : TimeAbility
{
    public float InvulnerableTime = 1f;
    public float RewindAnimTime = 0.35f;

    [Header("Power upgrade (per level)")]
    public float ShockwaveDamagePerLevel = 40f;
    public float ShockwaveRadius = 2.6f;

    public override IEnumerator Run(TimeAbilityContext ctx)
    {
        PlayerController player = ctx.Player;
        GameAssets a = GameAssets.Instance;
        if (a != null) AudioManager.Play(a.TimeStop, 0.7f, 0.1f, 0f, 1.6f);

        Sprite ghost = player.CurrentSprite;
        var path = player.GetHistory(ctx.Duration);
        for (int i = 0; i < path.Count; i += 3)
        {
            float t = (float)i / Mathf.Max(1, path.Count - 1);
            VfxManager.Spawn(ghost, path[i].Position, new Color(0.45f, 0.9f, 1f, 0.55f * (1f - t * 0.6f)),
                1f, 1f, 0.6f + 0.4f * t, randomRotation: false);
        }

        player.SetInvulnerable(InvulnerableTime + RewindAnimTime);
        yield return ctx.Core.WaitAbilityTime(RewindAnimTime);

        PlayerController.Snapshot past = path.Count > 0 ? path[path.Count - 1] : player.CurrentSnapshot();
        player.RewindTo(past);

        if (a != null)
        {
            VfxManager.Spawn(a.TimeStopRing, player.transform.position, new Color(0.45f, 0.9f, 1f, 0.9f), 0.3f, 3f, 0.5f, -120f);
            AudioManager.Play(a.TimeResume, 0.7f, 0.1f, 0f, 0.8f);
        }

        if (ctx.PowerLevel > 0)
        {
            EnemyCombatSystem.QueueExplosion(player.transform.position, ShockwaveRadius, ShockwaveDamagePerLevel * ctx.PowerLevel, DamageSource.Shockwave);
            if (a != null)
                VfxManager.Spawn(a.LevelUpRing, player.transform.position, new Color(0.5f, 0.95f, 1f, 0.9f), 0.5f, ShockwaveRadius * 1.4f, 0.4f);
        }
    }
}
